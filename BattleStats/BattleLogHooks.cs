using System;
using System.Numerics;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Network;

namespace BattleStats;

/// <summary>
/// Hooks the two game functions the battle log is written from:
/// <list type="bullet">
/// <item><c>ActionEffectHandler.Receive</c>: every action/auto-attack result (damage, heal, miss, ...).</item>
/// <item><c>PacketDispatcher.HandleActorControlPacket</c>: DoT and HoT ticks.</item>
/// </list>
/// Reading these instead of the chat text works in every client language and whatever the chat filters are.
/// </summary>
public sealed unsafe class BattleLogHooks : IDisposable
{
    // ActionEffect effect types (the "Type" byte of each 8-byte effect).
    private const byte EffectDamage = 3;
    private const byte EffectHeal = 4;
    private const byte EffectBlockedDamage = 5;
    private const byte EffectParriedDamage = 6;

    // Param4 flags.
    private const byte FlagBigAmount = 0x40;   // Param3 holds the high 16 bits of the amount.
    private const byte FlagOnSource = 0x80;    // The effect applies to the caster, not the target (e.g. drain heals).

    // ActorControl category for DoT/HoT ticks; arg2 says which.
    private const uint ActorControlDotHot = 23;
    private const uint TickDot = 3;
    private const uint TickHot = 4;

    private readonly CombatTracker tracker;
    private readonly IPluginLog log;
    private readonly Hook<ActionEffectHandler.Delegates.Receive> receiveHook;
    private readonly Hook<PacketDispatcher.Delegates.HandleActorControlPacket> actorControlHook;

    public BattleLogHooks(IGameInteropProvider interop, CombatTracker tracker, IPluginLog log)
    {
        this.tracker = tracker;
        this.log = log;

        receiveHook = interop.HookFromAddress<ActionEffectHandler.Delegates.Receive>(
            ActionEffectHandler.MemberFunctionPointers.Receive, ReceiveDetour);
        actorControlHook = interop.HookFromAddress<PacketDispatcher.Delegates.HandleActorControlPacket>(
            PacketDispatcher.MemberFunctionPointers.HandleActorControlPacket, ActorControlDetour);

        receiveHook.Enable();
        actorControlHook.Enable();
    }

    private void ReceiveDetour(uint casterEntityId, Character* casterPtr, Vector3* targetPos,
                               ActionEffectHandler.Header* header, ActionEffectHandler.TargetEffects* effects,
                               GameObjectId* targetEntityIds)
    {
        try
        {
            for (var t = 0; t < header->NumTargets; t++)
            {
                var targetId = targetEntityIds[t].ObjectId;
                foreach (ref readonly var e in effects[t].Effects)
                {
                    if (e.Type is not (EffectDamage or EffectHeal or EffectBlockedDamage or EffectParriedDamage))
                        continue;

                    uint amount = e.Value;
                    if ((e.Param4 & FlagBigAmount) != 0)
                        amount += (uint)e.Param3 << 16;

                    if (e.Type == EffectHeal)
                    {
                        tracker.AddHealing(casterEntityId, amount);
                    }
                    else
                    {
                        var onSource = (e.Param4 & FlagOnSource) != 0;
                        tracker.AddDamage(casterEntityId, onSource ? casterEntityId : targetId, amount);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "Failed to read an action effect");
        }

        receiveHook.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);
    }

    private void ActorControlDetour(uint entityId, uint category, uint arg1, uint arg2, uint arg3, uint arg4,
                                    uint arg5, uint arg6, uint arg7, uint arg8, GameObjectId targetId, bool isRecorded)
    {
        try
        {
            // entityId = who the tick lands on, arg1 = status id, arg2 = DoT/HoT, arg3 = amount, arg4 = source.
            if (category == ActorControlDotHot && (arg2 == TickDot || arg2 == TickHot))
            {
                var source = arg4;
                if (tracker.ResolvePartyMember(source) == CombatTracker.InvalidId)
                    source = tracker.FindStatusSource(entityId, arg1);

                if (arg2 == TickDot)
                    tracker.AddDamage(source, entityId, arg3);
                else
                    tracker.AddHealing(source, arg3);
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "Failed to read a DoT/HoT tick");
        }

        actorControlHook.Original(entityId, category, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, targetId, isRecorded);
    }

    public void Dispose()
    {
        receiveHook.Dispose();
        actorControlHook.Dispose();
    }
}

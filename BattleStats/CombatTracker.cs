using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;

namespace BattleStats;

/// <summary>A party member as shown in the window.</summary>
public sealed record PartyMemberInfo(uint EntityId, string Name, string Job, byte Role)
{
    /// <summary>ClassJob role 4 is healer (CNJ, WHM, SCH, AST, SGE).</summary>
    public bool IsHealer => Role == 4;
}

public sealed class CombatantStats
{
    public ulong Damage;
    public ulong Healing;
    public ulong DamageTaken;
}

/// <summary>Snapshot handed to the window each frame.</summary>
public readonly record struct MemberView(PartyMemberInfo Member, CombatantStats Stats);

/// <summary>
/// Totals per party member for the current fight. Fed by <see cref="BattleLogHooks"/> with the same
/// action effects and DoT/HoT ticks the game prints to the battle log. A fight starts on the first damage
/// dealt or taken by the party (or when the party enters combat) and ends once nobody is in combat any more.
/// </summary>
public sealed class CombatTracker : IDisposable
{
    /// <summary>Entity id the game uses for "no object".</summary>
    public const uint InvalidId = 0xE0000000;

    /// <summary>Fight ends only after this long without combat, so a hit that lands just before the
    /// InCombat flag flips doesn't end the fight it just started.</summary>
    private static readonly TimeSpan EndGrace = TimeSpan.FromSeconds(3);

    private readonly IFramework framework;
    private readonly IPartyList partyList;
    private readonly IObjectTable objectTable;
    private readonly ICondition condition;
    private readonly IClientState clientState;
    private readonly Configuration config;

    private readonly Dictionary<uint, CombatantStats> stats = [];
    private readonly Dictionary<uint, PartyMemberInfo> knownMembers = [];
    private readonly Dictionary<uint, uint> petOwners = [];
    private List<PartyMemberInfo> party = [];
    private HashSet<uint> partyIds = [];

    private bool active;
    private DateTime segmentStart;
    private DateTime lastDamage;
    private TimeSpan priorDuration;

    public CombatTracker(IFramework framework, IPartyList partyList, IObjectTable objectTable, ICondition condition,
                         IClientState clientState, Configuration config)
    {
        this.framework = framework;
        this.partyList = partyList;
        this.objectTable = objectTable;
        this.condition = condition;
        this.clientState = clientState;
        this.config = config;

        framework.Update += OnUpdate;
        clientState.TerritoryChanged += OnTerritoryChanged;
    }

    public bool InCombat { get; private set; }
    public bool IsActive => active;

    /// <summary>Length of the fight so far (all fights since the last reset when auto-reset is off).</summary>
    public TimeSpan Duration
    {
        get
        {
            if (!active)
                return priorDuration;
            var now = DateTime.UtcNow;
            return priorDuration + (now - segmentStart);
        }
    }

    public bool HasData => stats.Count > 0;

    /// <summary>Current party in party-list order, then anyone who left the party but has numbers.</summary>
    public List<MemberView> GetView()
    {
        var view = new List<MemberView>(party.Count + 2);
        foreach (var m in party)
            view.Add(new MemberView(m, stats.GetValueOrDefault(m.EntityId) ?? new CombatantStats()));
        foreach (var (id, s) in stats)
        {
            if (!partyIds.Contains(id) && knownMembers.TryGetValue(id, out var m))
                view.Add(new MemberView(m, s));
        }
        return view;
    }

    public void Reset()
    {
        stats.Clear();
        petOwners.Clear();
        priorDuration = TimeSpan.Zero;
        if (active)
            segmentStart = DateTime.UtcNow;
    }

    // ---- input from the hooks -------------------------------------------------------------------

    /// <summary>Damage (incl. DoT ticks) from <paramref name="sourceId"/> to <paramref name="targetId"/>.</summary>
    public void AddDamage(uint sourceId, uint targetId, uint amount)
    {
        if (amount == 0)
            return;
        var source = ResolvePartyMember(sourceId);
        var targetInParty = partyIds.Contains(targetId);

        // Party members hitting each other (some mechanics) isn't damage done.
        var dealt = source != InvalidId && !targetInParty;
        if (!dealt && !targetInParty)
            return;

        StartIfNeeded();
        lastDamage = DateTime.UtcNow;
        if (dealt)
            Get(source).Damage += amount;
        if (targetInParty)
            Get(targetId).DamageTaken += amount;
    }

    /// <summary>Healing (incl. HoT ticks) cast by <paramref name="sourceId"/>.</summary>
    public void AddHealing(uint sourceId, uint amount)
    {
        // Heals outside a fight (topping up after a pull) don't start or count toward one.
        if (amount == 0 || !active)
            return;
        var source = ResolvePartyMember(sourceId);
        if (source != InvalidId)
            Get(source).Healing += amount;
    }

    /// <summary>
    /// The party member responsible for <paramref name="entityId"/>: the member itself, or the owner of a pet,
    /// fairy, turret, Living Shadow, etc. <see cref="InvalidId"/> if it isn't anyone in the party.
    /// </summary>
    public uint ResolvePartyMember(uint entityId)
    {
        if (entityId == 0 || entityId == InvalidId)
            return InvalidId;
        if (partyIds.Contains(entityId))
            return entityId;
        if (!petOwners.TryGetValue(entityId, out var owner))
        {
            owner = objectTable.SearchByEntityId(entityId)?.OwnerId ?? InvalidId;
            // Only remember hits: a pet can be spawned after we first see its id.
            if (owner != InvalidId && owner != 0)
                petOwners[entityId] = owner;
        }
        return partyIds.Contains(owner) ? owner : InvalidId;
    }

    /// <summary>Who applied status <paramref name="statusId"/> to <paramref name="targetId"/>, for DoT/HoT ticks
    /// the server sends without a source.</summary>
    public uint FindStatusSource(uint targetId, uint statusId)
    {
        if (statusId == 0 || objectTable.SearchByEntityId(targetId) is not IBattleChara target)
            return InvalidId;
        foreach (var s in target.StatusList)
        {
            if (s.StatusId == statusId && ResolvePartyMember(s.SourceId) != InvalidId)
                return s.SourceId;
        }
        return InvalidId;
    }

    // ---- fight lifecycle --------------------------------------------------------------------------

    private CombatantStats Get(uint id)
    {
        if (!stats.TryGetValue(id, out var s))
            stats[id] = s = new CombatantStats();
        return s;
    }

    private void StartIfNeeded()
    {
        if (active)
            return;
        if (config.ResetOnNewCombat)
        {
            stats.Clear();
            priorDuration = TimeSpan.Zero;
        }
        active = true;
        segmentStart = lastDamage = DateTime.UtcNow;
    }

    private void End()
    {
        if (!active)
            return;
        active = false;
        // Count the fight up to the last hit, not the moment the combat flag dropped.
        var end = lastDamage > segmentStart ? lastDamage : DateTime.UtcNow;
        priorDuration += end - segmentStart;
    }

    private void OnUpdate(IFramework _)
    {
        RefreshParty();

        InCombat = condition[ConditionFlag.InCombat] || party.Any(m =>
            objectTable.SearchByEntityId(m.EntityId) is ICharacter c && (c.StatusFlags & StatusFlags.InCombat) != 0);

        if (InCombat)
            StartIfNeeded();
        else if (active && DateTime.UtcNow - lastDamage > EndGrace)
            End();
    }

    private void OnTerritoryChanged(uint _)
    {
        End();
        petOwners.Clear();
    }

    private void RefreshParty()
    {
        var list = new List<PartyMemberInfo>(8);
        // Prefer the on-screen party list, which also has Trust / Duty Support NPCs.
        // Fall back to the player-only party list, then to just ourselves.
        if (!ReadHudParty(list))
        {
            foreach (var pm in partyList)
            {
                if (pm.EntityId != 0 && pm.EntityId != InvalidId)
                    list.Add(MakeInfo(pm.EntityId, pm.Name.TextValue, pm.ClassJob.ValueNullable));
            }
            if (list.Count == 0 && objectTable.LocalPlayer is { } me)
                list.Add(MakeInfo(me.EntityId, me.Name.TextValue, me.ClassJob.ValueNullable));
        }

        party = list;
        partyIds = list.Select(m => m.EntityId).ToHashSet();
        foreach (var m in list)
            knownMembers[m.EntityId] = m;
    }

    /// <summary>
    /// Members of the party list HUD, in the order shown on screen. Unlike <see cref="IPartyList"/> (players
    /// only) this includes Trust and Duty Support NPCs. False if the HUD has no members.
    /// </summary>
    private unsafe bool ReadHudParty(List<PartyMemberInfo> list)
    {
        var hud = AgentHUD.Instance();
        if (hud == null || hud->PartyMemberCount <= 0)
            return false;

        var members = hud->PartyMembers;
        var count = Math.Min((int)hud->PartyMemberCount, members.Length);
        for (var i = 0; i < count; i++)
        {
            var id = members[i].EntityId;
            if (id == 0 || id == InvalidId)
                continue;

            string? name = null;
            ClassJob? job = null;
            if (objectTable.SearchByEntityId(id) is ICharacter c)
            {
                name = c.Name.TextValue;
                job = c.ClassJob.ValueNullable;
            }
            else if (partyList.FirstOrDefault(p => p.EntityId == id) is { } pm)
            {
                // Out of range party member: no game object, but the party list still knows them.
                name = pm.Name.TextValue;
                job = pm.ClassJob.ValueNullable;
            }
            if (string.IsNullOrEmpty(name))
                name = members[i].Name.HasValue ? members[i].Name.ToString() : "?";

            list.Add(MakeInfo(id, name, job));
        }
        return list.Count > 0;
    }

    private PartyMemberInfo MakeInfo(uint id, string name, ClassJob? job)
    {
        var abbr = job?.Abbreviation.ExtractText() ?? "";
        var role = job?.Role ?? (byte)0;
        // Avoid allocating a new record every frame when nothing changed.
        if (knownMembers.TryGetValue(id, out var old) && old.Name == name && old.Job == abbr && old.Role == role)
            return old;
        return new PartyMemberInfo(id, name, abbr, role);
    }

    public void Dispose()
    {
        framework.Update -= OnUpdate;
        clientState.TerritoryChanged -= OnTerritoryChanged;
    }
}

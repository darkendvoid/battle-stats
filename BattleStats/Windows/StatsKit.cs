using System.Numerics;
using BattleStats.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using BattleStats.UI;

namespace BattleStats.Windows;

/// <summary>What the main window and the meter share: the fight's state, number formatting and role colours.</summary>
internal static class StatsKit
{
    /// <summary>In a fight is Running (green); otherwise Stopped (grey).</summary>
    public static RunState State(CombatTracker t) => t.IsActive ? RunState.Running : RunState.Stopped;

    public static string StateLabel(CombatTracker t) => t.IsActive ? "In a fight" : t.HasData ? "Last fight" : "Waiting for a fight";

    /// <summary>The fight time, then how many are in the party.</summary>
    public static string Status(CombatTracker t, int members)
        => members == 0 ? "No party." : $"{members} in the party";

    public static Vector4 RoleColor(byte role) => role switch
    {
        1 => ImGuiColors.TankBlue,
        4 => ImGuiColors.HealerGreen,
        2 or 3 => ImGuiColors.DPSRed,
        _ => Theme.Idle,
    };

    /// <summary>1234 → "1234", 12345 → "12.3k", 1234567 → "1.23M".</summary>
    public static string Format(double v) => v switch
    {
        >= 1_000_000_000 => $"{v / 1_000_000_000:0.00}B",
        >= 1_000_000 => $"{v / 1_000_000:0.00}M",
        >= 10_000 => $"{v / 1_000:0.0}k",
        _ => $"{v:0}",
    };

    /// <summary>The job tag in its role colour.</summary>
    public static void JobTag(PartyMemberInfo m)
    {
        ImGui.TextColored(RoleColor(m.Role), m.Job.Length > 0 ? m.Job : "?");
    }
}

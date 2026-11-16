using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Windowing;

namespace BattleStats.Windows;

/// <summary>The small box: one block per party member with their numbers underneath.</summary>
public sealed class StatsWindow : Window
{
    private readonly Plugin plugin;

    public StatsWindow(Plugin plugin) : base("Battle Stats###BattleStatsMain")
    {
        this.plugin = plugin;
        RespectCloseHotkey = false;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(180, 60), MaximumSize = new Vector2(600, 2000) };
    }

    public override bool DrawConditions() => !plugin.Configuration.HideOutOfCombat || plugin.Tracker.IsActive;

    public override void PreDraw()
    {
        var cfg = plugin.Configuration;
        var flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoCollapse
                    | ImGuiWindowFlags.NoFocusOnAppearing;
        if (cfg.LockWindow)
            flags |= ImGuiWindowFlags.NoMove;
        if (!cfg.ShowTitleBar)
            flags |= ImGuiWindowFlags.NoTitleBar;
        Flags = flags;
        BgAlpha = Math.Clamp(cfg.BackgroundOpacity, 0f, 1f);
    }

    public override void OnClose()
    {
        plugin.Configuration.ShowWindow = false;
        plugin.SaveConfig();
    }

    public override void OnOpen()
    {
        plugin.Configuration.ShowWindow = true;
        plugin.SaveConfig();
    }

    public override void Draw()
    {
        var tracker = plugin.Tracker;
        var duration = tracker.Duration;
        var seconds = Math.Max(duration.TotalSeconds, 1);

        // Header: fight timer, reset and settings.
        ImGui.TextColored(tracker.IsActive ? ImGuiColors.DalamudYellow : ImGuiColors.DalamudGrey,
                          $"{(int)duration.TotalMinutes:00}:{duration.Seconds:00}");
        ImGui.SameLine();
        if (ImGuiComponents.IconButton("##reset", FontAwesomeIcon.Undo))
            tracker.Reset();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Reset");
        ImGui.SameLine();
        if (ImGuiComponents.IconButton("##config", FontAwesomeIcon.Cog))
            plugin.ToggleConfig();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Settings");

        var members = tracker.GetView();
        if (members.Count == 0)
        {
            ImGui.TextDisabled("No party.");
            return;
        }

        // Fixed column positions so every member's numbers line up.
        var style = ImGui.GetStyle();
        var indent = style.IndentSpacing * 0.6f;
        var labelW = ImGui.CalcTextSize("Healed ").X;
        var valueW = ImGui.CalcTextSize("999.99M").X + style.ItemSpacing.X * 2;
        var col1 = indent;
        var col2 = col1 + labelW + valueW;
        var col3 = col2 + labelW + valueW;

        foreach (var (m, s) in members)
        {
            ImGui.Separator();
            ImGui.TextColored(RoleColor(m.Role), m.Job.Length > 0 ? m.Job : "?");
            ImGui.SameLine();
            ImGui.TextUnformatted(m.Name);

            // Row 1: rates.
            Stat(col1, labelW, "DPS", s.Damage / seconds, first: true);
            if (m.IsHealer)
                Stat(col2, labelW, "HPS", s.Healing / seconds);

            // Row 2: totals.
            Stat(col1, labelW, "Dmg", s.Damage, first: true);
            Stat(col2, labelW, "Healed", s.Healing);
            Stat(col3, labelW, "Taken", s.DamageTaken);
        }
    }

    private static void Stat(float x, float labelW, string label, double value, bool first = false)
    {
        if (first)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + x);
        else
            ImGui.SameLine(x + ImGui.GetStyle().WindowPadding.X);
        ImGui.TextDisabled(label);
        ImGui.SameLine(x + ImGui.GetStyle().WindowPadding.X + labelW);
        ImGui.TextUnformatted(Format(value));
    }

    private static Vector4 RoleColor(byte role) => role switch
    {
        1 => ImGuiColors.TankBlue,
        4 => ImGuiColors.HealerGreen,
        2 or 3 => ImGuiColors.DPSRed,
        _ => ImGuiColors.DalamudGrey,
    };

    /// <summary>1234 → "1.2k", 1234567 → "1.23M".</summary>
    public static string Format(double v) => v switch
    {
        >= 1_000_000_000 => $"{v / 1_000_000_000:0.00}B",
        >= 1_000_000 => $"{v / 1_000_000:0.00}M",
        >= 10_000 => $"{v / 1_000:0.0}k",
        _ => $"{v:0}",
    };
}

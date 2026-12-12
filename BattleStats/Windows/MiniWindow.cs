using System;
using System.Numerics;
using BattleStats.UI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace BattleStats.Windows;

/// <summary>
/// What the main window minimizes to: the meter. The fight's state and time, then each party member with their DPS
/// (and HPS for healers) and totals, and Reset. The title bar button brings the main window back; the close button
/// closes both. Its title bar, hiding outside fights and locking follow the Mini window settings. Its background is the
/// theme's, as in every other window; Dalamud's window menu (the title bar's menu button) changes its opacity.
/// Its size is fixed: always eight member rows, blank when the party is smaller.
/// </summary>
public sealed class MiniWindow : Window
{
    private const float Width = 300f;
    // Rows the meter always has, two lines each: a full party.
    private const int Rows = 8;
    private readonly Plugin plugin;

    public MiniWindow(Plugin plugin) : base("Battle Stats###BattleStatsMini")
    {
        this.plugin = plugin;
        // Esc is for the game and the window being typed in, not for a meter nobody has focused on purpose.
        RespectCloseHotkey = false;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(Width, 0), MaximumSize = new Vector2(Width, 2000) };
        TitleBarButtons.Add(new TitleBarButton
        {
            Icon = FontAwesomeIcon.WindowMaximize,
            IconOffset = new Vector2(1.5f, 1f),
            Click = _ => plugin.RestoreMainWindow(),
            ShowTooltip = () => ImGui.SetTooltip("Open the full window"),
        });
    }

    /// <summary>"Hide when not in a fight": still minimized, just not drawn until a fight starts.</summary>
    public override bool DrawConditions() => !plugin.Configuration.HideOutOfCombat || plugin.Tracker.IsActive;

    /// <summary>Closed with its own close button: nothing is minimized any more.</summary>
    public override void OnClose() => plugin.MiniWindowClosed();

    public override void PreDraw()
    {
        Theme.Push();
        var cfg = plugin.Configuration;
        var flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.AlwaysAutoResize
                    | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoFocusOnAppearing;
        if (cfg.LockWindow) flags |= ImGuiWindowFlags.NoMove;
        if (!cfg.ShowTitleBar) flags |= ImGuiWindowFlags.NoTitleBar;
        Flags = flags;
        // First appearance only: upper right. After that ImGui keeps wherever it was dragged.
        var display = ImGui.GetIO().DisplaySize;
        ImGui.SetNextWindowPos(new Vector2(display.X * 0.8f, display.Y * 0.15f), ImGuiCond.FirstUseEver, new Vector2(0.5f, 0f));
    }

    public override void PostDraw() => Theme.Pop();

    public override void Draw()
    {
        var t = plugin.Tracker;
        var color = Widgets.StateColor(StatsKit.State(t));

        // State on the left, fight time on the right (dimmed outside a fight).
        Widgets.StatusDot(color, pulse: t.IsActive);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(color, StatsKit.StateLabel(t));
        var time = Widgets.FormatElapsed(t.Duration);
        ImGui.SameLine(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(time).X);
        ImGui.AlignTextToFramePadding();
        if (t.IsActive) ImGui.TextUnformatted(time);
        else ImGui.TextDisabled(time);

        // Always a full party's rows, so the window keeps its size as people join, leave or the party changes.
        // Past that (people who left but have numbers), the last row says how many more the full window lists.
        var members = t.GetView();
        var seconds = Math.Max(t.Duration.TotalSeconds, 1);
        var shown = members.Count > Rows ? Rows - 1 : members.Count;
        for (var i = 0; i < Rows; i++)
        {
            ImGui.Spacing();
            if (i < shown) DrawMember(members[i].Member, members[i].Stats, seconds);
            else if (i == 0 && members.Count == 0) Widgets.FixedLinesText("No party.", 2);
            else if (i == shown && members.Count > Rows) Widgets.FixedLinesText($"{members.Count - shown} more in the full window.", 2);
            else Widgets.FixedLinesText("", 2);
        }

        ImGui.Spacing();
        using (ImRaii.Disabled(!t.HasData))
        {
            if (Widgets.IconLabelButton(FontAwesomeIcon.Undo, "Reset##miniReset", new Vector2(ImGui.GetContentRegionAvail().X, 32f * ImGuiHelpers.GlobalScale)))
                t.Reset();
        }
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(t.HasData ? "Clear the numbers." : "Nothing to clear yet.");
    }

    /// <summary>Job and name with DPS (and HPS) on the right; the totals dimmed underneath.</summary>
    private static void DrawMember(PartyMemberInfo m, CombatantStats s, double seconds)
    {
        var rates = $"DPS {StatsKit.Format(s.Damage / seconds)}";
        if (m.IsHealer) rates += $"   HPS {StatsKit.Format(s.Healing / seconds)}";
        var ratesW = ImGui.CalcTextSize(rates).X;
        var right = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;

        StatsKit.JobTag(m);
        ImGui.SameLine();
        var nameW = right - ratesW - ImGui.GetStyle().ItemSpacing.X - ImGui.GetCursorPosX();
        ImGui.TextUnformatted(Widgets.Ellipsize(m.Name, nameW));
        ImGui.SameLine(right - ratesW);
        ImGui.TextUnformatted(rates);

        ImGui.TextDisabled($"Dmg {StatsKit.Format(s.Damage)}   Healed {StatsKit.Format(s.Healing)}   Taken {StatsKit.Format(s.DamageTaken)}");
    }
}

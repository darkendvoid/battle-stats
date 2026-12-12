using BattleStats.UI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace BattleStats.Windows.Tabs;

/// <summary>Settings, in groups under section headers. Every option saves as it changes and has a (?) explaining it.</summary>
public sealed class SettingsTab : ITab
{
    private readonly Plugin plugin;

    public SettingsTab(Plugin plugin) => this.plugin = plugin;

    public string Title => "Settings";

    public void Draw()
    {
        var cfg = plugin.Configuration;

        Widgets.SectionHeader("Fights");
        Checkbox("Reset at the start of each fight", cfg.ResetOnNewCombat, v => cfg.ResetOnNewCombat = v,
            "Clears the numbers when the next fight starts. Off: they keep adding up across fights until you press Reset.");
        Checkbox("Reset when a duty starts", cfg.ResetOnDutyStart, v => cfg.ResetOnDutyStart = v,
            "Clears the numbers when the duty commences. Useful with fight reset off, so each dungeon or trial run is counted on its own.");

        ImGui.Spacing();
        ImGui.Spacing();
        Widgets.SectionHeader("Mini window");
        Checkbox("Hide when not in a fight", cfg.HideOutOfCombat, v => cfg.HideOutOfCombat = v,
            "The meter (what the main window's minimize button turns it into) only shows during a fight. It stays minimized meanwhile.");
        Checkbox("Lock position", cfg.LockWindow, v => cfg.LockWindow = v,
            "Stops the meter from being dragged.");
        Checkbox("Show title bar", cfg.ShowTitleBar, v => cfg.ShowTitleBar = v,
            "The meter's title bar, with its restore and close buttons. Without it, /bstats brings the full window back.");

        var opacity = cfg.BackgroundOpacity;
        ImGui.SetNextItemWidth(180f * ImGuiHelpers.GlobalScale);
        if (ImGui.SliderFloat("Background opacity", ref opacity, 0f, 1f, "%.2f"))
        {
            cfg.BackgroundOpacity = System.Math.Clamp(opacity, 0f, 1f);
            plugin.SaveConfigSoon();
        }
        Widgets.HelpMarker("How see-through the meter's background is, from 0 (clear) to 1 (solid).");
    }

    private void Checkbox(string label, bool value, System.Action<bool> set, string help)
    {
        var v = value;
        if (ImGui.Checkbox(label, ref v))
        {
            set(v);
            plugin.SaveConfig();
        }
        Widgets.HelpMarker(help);
    }
}

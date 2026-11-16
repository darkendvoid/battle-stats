using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace BattleStats.Windows;

public sealed class ConfigWindow : Window
{
    private readonly Plugin plugin;

    public ConfigWindow(Plugin plugin) : base("Battle Stats Settings###BattleStatsConfig")
    {
        this.plugin = plugin;
        Flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(300, 0), MaximumSize = new Vector2(600, 800) };
    }

    public override void Draw()
    {
        var cfg = plugin.Configuration;
        var changed = false;

        var reset = cfg.ResetOnNewCombat;
        if (ImGui.Checkbox("Reset at the start of each fight", ref reset))
        {
            cfg.ResetOnNewCombat = reset;
            changed = true;
        }
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Off: numbers keep adding up across fights until you press Reset.");

        var resetDuty = cfg.ResetOnDutyStart;
        if (ImGui.Checkbox("Reset when a duty starts", ref resetDuty))
        {
            cfg.ResetOnDutyStart = resetDuty;
            changed = true;
        }
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Clears the numbers when the duty commences. Useful with fight reset off,\nso each dungeon or trial run is counted on its own.");

        var hide = cfg.HideOutOfCombat;
        if (ImGui.Checkbox("Hide when not in a fight", ref hide))
        {
            cfg.HideOutOfCombat = hide;
            changed = true;
        }

        var lockWin = cfg.LockWindow;
        if (ImGui.Checkbox("Lock window position", ref lockWin))
        {
            cfg.LockWindow = lockWin;
            changed = true;
        }

        var title = cfg.ShowTitleBar;
        if (ImGui.Checkbox("Show title bar", ref title))
        {
            cfg.ShowTitleBar = title;
            changed = true;
        }

        var opacity = cfg.BackgroundOpacity;
        ImGui.SetNextItemWidth(180);
        if (ImGui.SliderFloat("Background opacity", ref opacity, 0f, 1f, "%.2f"))
        {
            cfg.BackgroundOpacity = opacity;
            changed = true;
        }

        if (changed)
            plugin.SaveConfig();

        ImGui.Separator();
        ImGui.TextDisabled("/bstats  toggle window   /bstats reset   /bstats config");
    }
}

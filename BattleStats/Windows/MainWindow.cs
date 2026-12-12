using System.Collections.Generic;
using System.Numerics;
using BattleStats.Core;
using BattleStats.UI;
using BattleStats.Windows.Tabs;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace BattleStats.Windows;

/// <summary>
/// The tabbed main window: a header with the fight's state, then Party, Settings and About, each drawn into a region
/// that fills the window and scrolls. Its title bar's minimize button swaps it for the meter (<see cref="MiniWindow"/>).
/// </summary>
public sealed class MainWindow : Window
{
    private readonly Plugin plugin;
    private readonly List<ITab> tabs;
    private readonly string tabBarId;
    private ITab? requestedTab;

    // Reopened on its own when the plugin loads: no keyboard focus as it appears, or the Esc meant for whatever you're
    // using (the plugin installer, after an update) would close this window instead. Update runs before the window is
    // begun, so the flag is cleared on the second frame's Update, after the first frame has used it.
    private bool restoredWithoutFocus;
    private bool seenFrame;


    public MainWindow(Plugin plugin) : base("Battle Stats###BattleStatsMain")
    {
        this.plugin = plugin;
        Size = new Vector2(860, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(340, 240), MaximumSize = new Vector2(4000, 4000) };
        // The tabs scroll on their own; minimizing goes to the meter instead of collapsing to the title bar.
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse;

        Settings = new SettingsTab(plugin);
        tabs = new List<ITab>
        {
            new PartyTab(plugin),
            Settings,
            new AboutTab(plugin),
        };
        // ImGui remembers a tab bar's order for the whole game session (across plugin reloads), so the ID includes
        // the order: changing it in code then gives a fresh tab bar instead of the old order.
        tabBarId = "##tabs" + string.Join("|", tabs.ConvertAll(t => t.Title));

        IsOpen = plugin.Configuration.MainWindowOpen && !plugin.Configuration.MainWindowMinimized;
        if (IsOpen)
        {
            Flags |= ImGuiWindowFlags.NoFocusOnAppearing;
            restoredWithoutFocus = true;
        }

        TitleBarButtons.Add(new TitleBarButton
        {
            Icon = FontAwesomeIcon.WindowMinimize,
            IconOffset = new Vector2(1.5f, 1f),
            Click = _ => plugin.MinimizeMainWindow(),
            ShowTooltip = () => ImGui.SetTooltip("Minimize to the meter"),
        });
    }

    public SettingsTab Settings { get; }

    /// <summary>Open the window on a given tab.</summary>
    public void OpenTab(ITab tab)
    {
        requestedTab = tab;
        IsOpen = true;
        BringToFront();
    }

    public override void Update()
    {
        if (!restoredWithoutFocus) return;
        if (!seenFrame)
        {
            seenFrame = true;
            return;
        }
        Flags &= ~ImGuiWindowFlags.NoFocusOnAppearing;
        restoredWithoutFocus = false;
    }

    public override void OnOpen() => Remember(true);

    public override void OnClose() => Remember(false);

    private void Remember(bool open)
    {
        if (plugin.Configuration.MainWindowOpen == open) return;
        plugin.Configuration.MainWindowOpen = open;
        plugin.SaveConfig();
    }

    public override void PreDraw()
    {
        Theme.Push();
        // Before 1.1 this window ID was the small stats window, so ImGui remembers its small size and place for it:
        // the first time it opens after the update it takes its own size, centred, once.
        if (plugin.Configuration.MainWindowLaidOut) return;
        plugin.Configuration.MainWindowLaidOut = true;
        plugin.SaveConfig();
        ImGui.SetNextWindowSize(new Vector2(860, 560) * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale, ImGuiCond.Always);
        ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2f, ImGuiCond.Always, new Vector2(0.5f, 0.5f));
    }

    public override void PostDraw() => Theme.Pop();

    public override void Draw()
    {
        DrawHeader();
        using var bar = ImRaii.TabBar(tabBarId, ImGuiTabBarFlags.FittingPolicyScroll);
        if (!bar) return;
        foreach (var tab in tabs)
        {
            var flags = requestedTab == tab ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
            using var item = ImRaii.TabItem(tab.Title, flags);
            if (!item) continue;
            ImGui.Spacing();
            Layout.ScrollRegion($"##body{tab.Title}", tab.Draw);
        }
        requestedTab = null;
    }

    /// <summary>The fight's state with its dot, then the fight time and party size, shortened with "..." to fit.</summary>
    private void DrawHeader()
    {
        var t = plugin.Tracker;
        var color = Widgets.StateColor(StatsKit.State(t));
        Widgets.StatusDot(color, pulse: t.IsActive);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(color, StatsKit.StateLabel(t));
        ImGui.SameLine();
        var text = $"· {Widgets.FormatElapsed(t.Duration)} · {StatsKit.Status(t, t.GetView().Count)}";
        ImGui.TextDisabled(Widgets.Ellipsize(text, ImGui.GetContentRegionAvail().X));
    }
}

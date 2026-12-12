using System;
using BattleStats.Windows;
using Dalamud.Game.Command;
using Dalamud.Game.DutyState;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace BattleStats;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/bstats";

    /// <summary>The tag on every chat line: the plugin's display name.</summary>
    public const string ChatTag = "Battle Stats";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider GameInterop { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    public Configuration Configuration { get; }
    public CombatTracker Tracker { get; }
    public string Version { get; }

    private readonly BattleLogHooks hooks;
    private readonly WindowSystem windowSystem = new("BattleStats");
    private readonly MainWindow mainWindow;
    private readonly MiniWindow miniWindow;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (Configuration.Migrate()) SaveConfig();
        Version = typeof(Plugin).Assembly.GetName().Version?.ToString(3) ?? "?";

        Tracker = new CombatTracker(Framework, PartyList, ObjectTable, Condition, ClientState, Configuration);
        hooks = new BattleLogHooks(GameInterop, Tracker, Log);

        // Back the way they were left: the main window open or closed, or minimized to the meter.
        mainWindow = new MainWindow(this);
        miniWindow = new MiniWindow(this) { IsOpen = Configuration.MainWindowMinimized };
        windowSystem.AddWindow(mainWindow);
        windowSystem.AddWindow(miniWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open or close Battle Stats. Subcommands: reset, config, help.",
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += OpenMainWindow;
        PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
        DutyState.DutyStarted += OnDutyStarted;
        Framework.Update += SaveWhenQuiet;
    }

    private void OnDutyStarted(IDutyStateEventArgs args)
    {
        if (Configuration.ResetOnDutyStart)
            Tracker.Reset();
    }

    // ---- Settings ----

    public void SaveConfig()
    {
        saveAt = null;
        PluginInterface.SavePluginConfig(Configuration);
    }

    /// <summary>Saves once the setting has stopped changing for a moment: for number boxes and sliders, which change many times a second.</summary>
    public void SaveConfigSoon() => saveAt = DateTime.UtcNow + SaveDelay;

    private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds(1);
    private DateTime? saveAt;

    private void SaveWhenQuiet(IFramework _)
    {
        if (saveAt is { } at && DateTime.UtcNow >= at) SaveConfig();
    }

    // ---- Windows: open, minimize, restore ----

    /// <summary>The installer's Open button: open the main window (bringing it back if minimized) and in front.</summary>
    public void OpenMainWindow()
    {
        if (Configuration.MainWindowMinimized) RestoreMainWindow();
        mainWindow.IsOpen = true;
        mainWindow.BringToFront();
    }

    /// <summary>/bstats on its own: open (or bring back from minimized) or close the main window.</summary>
    public void ToggleMainWindow()
    {
        if (Configuration.MainWindowMinimized) RestoreMainWindow();
        else mainWindow.Toggle();
    }

    /// <summary>The installer's Settings button and /bstats config: the main window on its Settings tab.</summary>
    public void OpenSettings()
    {
        if (Configuration.MainWindowMinimized) RestoreMainWindow();
        mainWindow.OpenTab(mainWindow.Settings);
    }

    /// <summary>The main window's minimize button: swap it for the meter.</summary>
    public void MinimizeMainWindow()
    {
        Configuration.MainWindowMinimized = true;
        SaveConfig();
        miniWindow.IsOpen = true;
        mainWindow.IsOpen = false;
    }

    /// <summary>The meter's restore button: back to the full window.</summary>
    public void RestoreMainWindow()
    {
        Configuration.MainWindowMinimized = false;
        SaveConfig();
        miniWindow.IsOpen = false;
        mainWindow.IsOpen = true;
        mainWindow.BringToFront();
    }

    /// <summary>The meter was closed with its own close button (or by the restore button).</summary>
    public void MiniWindowClosed()
    {
        if (!Configuration.MainWindowMinimized) return;
        Configuration.MainWindowMinimized = false;
        SaveConfig();
    }

    // ---- Commands ----

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "":
                ToggleMainWindow();
                break;
            case "reset":
                Tracker.Reset();
                ChatGui.Print("Stats reset.", ChatTag);
                break;
            case "config":
            case "settings":
                OpenSettings();
                break;
            case "help":
                ChatGui.Print($"{CommandName}: open or close the window. reset: clear the numbers. config: open the settings.", ChatTag);
                break;
            default:
                ChatGui.PrintError($"Unknown option \"{args.Trim()}\". Use {CommandName}, or {CommandName} reset | config | help.", ChatTag);
                break;
        }
    }

    public void Dispose()
    {
        DutyState.DutyStarted -= OnDutyStarted;
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= OpenMainWindow;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
        Framework.Update -= SaveWhenQuiet;
        // A change still waiting to be saved isn't lost on unload.
        if (saveAt != null) SaveConfig();
        CommandManager.RemoveHandler(CommandName);
        windowSystem.RemoveAllWindows();
        hooks.Dispose();
        Tracker.Dispose();
    }
}

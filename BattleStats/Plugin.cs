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

    private readonly BattleLogHooks hooks;
    private readonly WindowSystem windowSystem = new("BattleStats");
    private readonly StatsWindow statsWindow;
    private readonly ConfigWindow configWindow;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        Tracker = new CombatTracker(Framework, PartyList, ObjectTable, Condition, ClientState, Configuration);
        hooks = new BattleLogHooks(GameInterop, Tracker, Log);

        statsWindow = new StatsWindow(this) { IsOpen = Configuration.ShowWindow };
        configWindow = new ConfigWindow(this);
        windowSystem.AddWindow(statsWindow);
        windowSystem.AddWindow(configWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Toggle the Battle Stats window. \"/bstats reset\" clears the numbers, \"/bstats config\" opens settings.",
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += statsWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += configWindow.Toggle;
        DutyState.DutyStarted += OnDutyStarted;
    }

    private void OnDutyStarted(IDutyStateEventArgs args)
    {
        if (Configuration.ResetOnDutyStart)
            Tracker.Reset();
    }

    public void SaveConfig() => PluginInterface.SavePluginConfig(Configuration);

    public void ToggleConfig() => configWindow.Toggle();

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "reset":
                Tracker.Reset();
                ChatGui.Print("Stats reset.", "BattleStats");
                break;
            case "config":
            case "settings":
                configWindow.Toggle();
                break;
            default:
                statsWindow.Toggle();
                break;
        }
    }

    public void Dispose()
    {
        DutyState.DutyStarted -= OnDutyStarted;
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= statsWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi -= configWindow.Toggle;
        CommandManager.RemoveHandler(CommandName);
        windowSystem.RemoveAllWindows();
        hooks.Dispose();
        Tracker.Dispose();
    }
}

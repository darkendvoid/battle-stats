using System;
using Dalamud.Configuration;

namespace BattleStats;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    /// <summary>2: a tabbed main window that minimizes to the meter (see <see cref="Migrate"/>).</summary>
    public int Version { get; set; } = 2;

    /// <summary>Whether the main window was open when last seen, so it comes back that way when the plugin loads.</summary>
    public bool MainWindowOpen { get; set; }

    /// <summary>The main window was minimized to the meter (the mini window), so that comes back instead.</summary>
    public bool MainWindowMinimized { get; set; }

    /// <summary>
    /// False after an update from version 1, whose small stats window had the main window's ID: the main window then
    /// takes its own size and place the first time it opens, and sets this.
    /// </summary>
    public bool MainWindowLaidOut { get; set; } = true;

    /// <summary>Version 1 only, read once by <see cref="Migrate"/>: the stats window (now the mini window) was open.</summary>
    public bool ShowWindow { get; set; } = true;

    /// <summary>Clear the numbers when a new fight starts. Off = keep adding up across fights.</summary>
    public bool ResetOnNewCombat { get; set; } = true;

    /// <summary>Clear the numbers when a duty starts (the "duty commenced" moment).</summary>
    public bool ResetOnDutyStart { get; set; } = true;

    /// <summary>Stop the mini window being dragged.</summary>
    public bool LockWindow { get; set; }

    /// <summary>Show the mini window's title bar (with its restore and close buttons).</summary>
    public bool ShowTitleBar { get; set; } = true;

    /// <summary>Hide the mini window while nobody in the party is in a fight.</summary>
    public bool HideOutOfCombat { get; set; }

    /// <summary>The mini window's background opacity, 0 to 1.</summary>
    public float BackgroundOpacity { get; set; } = 0.75f;

    /// <summary>
    /// Brings an older configuration up to date; true when anything changed and it should be saved. Version 1 had only
    /// the small stats window, which is now the mini window: if it was open, the plugin now loads minimized.
    /// </summary>
    public bool Migrate()
    {
        if (Version >= 2) return false;
        MainWindowMinimized = ShowWindow;
        MainWindowOpen = false;
        MainWindowLaidOut = false;
        Version = 2;
        return true;
    }
}

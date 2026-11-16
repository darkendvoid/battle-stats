using System;
using Dalamud.Configuration;

namespace BattleStats;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Whether the stats window is open. Kept so it reopens after a restart.</summary>
    public bool ShowWindow { get; set; } = true;

    /// <summary>Clear the numbers when a new fight starts. Off = keep adding up across fights.</summary>
    public bool ResetOnNewCombat { get; set; } = true;

    /// <summary>Clear the numbers when a duty starts (the "duty commenced" moment).</summary>
    public bool ResetOnDutyStart { get; set; } = true;

    /// <summary>Stop the window being moved or resized.</summary>
    public bool LockWindow { get; set; }

    public bool ShowTitleBar { get; set; } = true;

    /// <summary>Hide the window while nobody in the party is in combat.</summary>
    public bool HideOutOfCombat { get; set; }

    /// <summary>Window background opacity, 0 to 1.</summary>
    public float BackgroundOpacity { get; set; } = 0.75f;
}

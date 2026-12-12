namespace BattleStats.Core;

/// <summary>Stopped, Running or Paused, as the shared widgets colour and label it. Battle Stats: in a fight is Running.</summary>
public enum RunState
{
    Stopped,
    Running,
    Paused,
}

/// <summary>Message levels, as the shared widgets colour them.</summary>
public enum LogLevel
{
    Info,
    Success,
    Warning,
    Error,
}

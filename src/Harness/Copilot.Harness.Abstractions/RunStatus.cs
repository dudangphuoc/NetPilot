namespace Copilot.Harness;

public enum RunStatus
{
    Running = 0,
    Suspended = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4,

    /// <summary>Server stopped while running (heartbeat lost); resumable from the last checkpoint.</summary>
    Interrupted = 5,
}

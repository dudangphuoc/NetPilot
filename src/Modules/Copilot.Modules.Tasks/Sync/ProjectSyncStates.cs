namespace Copilot.Modules.Tasks.Sync;

public static class ProjectSyncStates
{
    public const string Idle = "idle";
    public const string Queued = "queued";
    public const string Running = "running";
    public const string Succeeded = "succeeded";
    public const string Failed = "failed";

    public static string Of(bool running, bool queued, string? lastStatus) =>
        running || lastStatus == "running" ? Running
        : queued ? Queued
        : lastStatus switch { null => Idle, "failed" => Failed, _ => Succeeded };
}

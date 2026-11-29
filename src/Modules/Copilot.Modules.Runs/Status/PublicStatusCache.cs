namespace Copilot.Modules.Runs.Status;

public sealed class PublicStatusCache(TimeProvider time)
{
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(1);

    public DateTimeOffset StartedAt { get; } = time.GetUtcNow();

    public PublicStatus? Last { get; set; }
}

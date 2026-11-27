namespace Copilot.Modules.Runs.Status;

/// <summary>Last public status and when the process started; the anonymous endpoint reads the database at most once a
/// minute per node.</summary>
public sealed class PublicStatusCache(TimeProvider time)
{
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(1);

    public DateTimeOffset StartedAt { get; } = time.GetUtcNow();

    public PublicStatus? Last { get; set; }
}

using Copilot.Harness;

namespace Copilot.Modules.Runs.Live;

/// <summary>Placeholder pushed to followers when another node stored events: its seq is past any real one, so the
/// follower reads the log instead of yielding it.</summary>
internal sealed record RemoteNews(string RunId) : RunEvent(RunId, long.MaxValue, DateTimeOffset.MinValue);

using Copilot.Harness;

namespace Copilot.Modules.Runs.Live;

internal sealed record RemoteNews(string RunId) : RunEvent(RunId, long.MaxValue, DateTimeOffset.MinValue);

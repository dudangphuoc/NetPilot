using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed record ReleaseCollection(DateTimeOffset? From, DateTimeOffset To, string? PreviousVersion, string SuggestedVersion,
    List<TaskPullRequest> PullRequests, List<ReleaseTaskRow> Tasks, List<EntryRow> Decisions);

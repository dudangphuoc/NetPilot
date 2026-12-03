namespace Copilot.Modules.Tasks.GitHub.Linking;

public sealed record PrTimelineRef(Guid PrId, string Repo, int Number, string Url, string? Via = null, string? Method = null, string? Verdict = null,
    string? Source = null, string? Author = null);

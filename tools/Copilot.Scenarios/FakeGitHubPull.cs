namespace Copilot.Scenarios;

public sealed class FakeGitHubPull
{
    public required int Number { get; init; }
    public required string Title { get; set; }
    public string Body { get; set; } = "";
    public required string HeadRef { get; init; }
    public required string HeadSha { get; set; }
    public string State { get; set; } = "open";
    public bool Draft { get; set; }
    public bool? Mergeable { get; set; } = true;
    public string Author { get; init; } = "dev-gh";
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? MergedAt { get; set; }
    public string? MergedBy { get; set; }
    public string? MergeMethod { get; set; }
    public int Files { get; set; } = 1;
}

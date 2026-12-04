namespace Copilot.Modules.Tasks.Public;

public sealed record ProjectPublishRow(DateTimeOffset? PublishedAt, string? Slug, bool ShowComments);

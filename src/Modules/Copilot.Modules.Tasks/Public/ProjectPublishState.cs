namespace Copilot.Modules.Tasks.Public;

public sealed record ProjectPublishState(bool Enabled, string Slug, bool ShowComments, DateTimeOffset? PublishedAt)
{
    public static ProjectPublishState From(ProjectPublishRow? row) =>
        row is { PublishedAt: not null, Slug: { } slug } ? new(true, slug, row.ShowComments, row.PublishedAt) : new(false, "", row?.ShowComments ?? false, null);
}

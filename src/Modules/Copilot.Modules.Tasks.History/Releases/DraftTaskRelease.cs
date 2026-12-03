using System.Globalization;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.write")]
public sealed record DraftTaskReleaseCommand(Guid WorkspaceId, Guid? ProjectId, string? Version, string ManualNotes, string Instructions,
    DateTimeOffset? From, DateTimeOffset? To, string? Kind = null) : ICommand<ReleaseRow>;

public sealed class DraftTaskReleaseCommandHandler(IReadSession read, IWriteSession write, ICurrentUser user, ProjectAccess access, ReleaseCollector collector,
    ReleaseComposer composer, ReleaseDrafts drafts, ReleaseDocuments documents) : ICommandHandler<DraftTaskReleaseCommand, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(DraftTaskReleaseCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var kind = ReleaseDocumentKind.Require(c.Kind);
        var collected = await collector.CollectAsync(c.WorkspaceId, c.ProjectId, c.From, c.To, c.Version, ct);
        var version = ReleaseVersions.Require(string.IsNullOrWhiteSpace(c.Version) ? collected.SuggestedVersion : c.Version);
        var (notes, instructions) = (c.ManualNotes.Trim(), c.Instructions.Trim());
        if (instructions.Length > 4_000) throw new ValidationException(new Dictionary<string, string> { ["instructions"] = "At most 4 000 characters" });
        var userId = user.RequireUser();
        var sources = await collector.SourcesAsync(c.WorkspaceId, userId, collected, version, ct);
        var existing = await ExistingDraftAsync(c.WorkspaceId, c.ProjectId, version, ct);
        await read.ReleaseAsync(ct);
        await write.ReleaseAsync(ct);
        var markdown = await composer.ComposeAsync(kind, collected, sources, version, notes, instructions, new ProviderScope(c.WorkspaceId, userId), ct);
        var body = kind == ReleaseDocumentKind.Changes ? markdown : existing?.Body ?? "";
        var title = kind == ReleaseDocumentKind.Changes ? Title(markdown, version) : existing?.Title ?? $"Release {version}";
        var release = await drafts.SaveAsync(new ReleaseDraftInput(c.WorkspaceId, c.ProjectId, version, title, body, notes), collected, ct);
        await documents.SaveAsync(c.WorkspaceId, release.Id, kind, markdown, Source(collected, sources), ct);
        return release;
    }

    private async Task<ReleaseRow?> ExistingDraftAsync(Guid workspaceId, Guid? projectId, string version, CancellationToken ct) =>
        (await read.ListReleasesAsync(workspaceId, projectId, version, 50, ct)).FirstOrDefault(r => r.Status == "draft" && r.ProjectId == projectId);

    private static string Source(ReleaseCollection collected, ReleaseSources sources) => new JsonObject
    {
        ["pull_requests"] = collected.PullRequests.Count, ["tasks"] = collected.Tasks.Count, ["history_entries"] = collected.Decisions.Count,
        ["jira_links"] = sources.Jira.Count, ["knowledge_passages"] = sources.Knowledge.Count,
        ["range_from"] = collected.From?.ToString("O", CultureInfo.InvariantCulture), ["range_to"] = collected.To.ToString("O", CultureInfo.InvariantCulture),
    }.ToJsonString();

    private static string Title(string markdown, string version)
    {
        var heading = markdown.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("# ", StringComparison.Ordinal))?[2..].Trim();
        return heading is { Length: > 0 and <= 300 } ? heading : $"Release {version}";
    }
}

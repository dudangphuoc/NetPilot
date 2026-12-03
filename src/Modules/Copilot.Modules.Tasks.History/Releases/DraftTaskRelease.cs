using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.write")]
public sealed record DraftTaskReleaseCommand(Guid WorkspaceId, Guid? ProjectId, string? Version, string ManualNotes, string Instructions,
    DateTimeOffset? From, DateTimeOffset? To) : ICommand<ReleaseRow>;

public sealed class DraftTaskReleaseCommandHandler(IReadSession read, IWriteSession write, ICurrentUser user, ReleaseCollector collector,
    ReleaseComposer composer, ReleaseDrafts drafts, TaskPolicies policies) : ICommandHandler<DraftTaskReleaseCommand, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(DraftTaskReleaseCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.History, ct);
        var collected = await collector.CollectAsync(c.WorkspaceId, c.ProjectId, c.From, c.To, c.Version, ct);
        var version = ReleaseVersions.Require(string.IsNullOrWhiteSpace(c.Version) ? collected.SuggestedVersion : c.Version);
        var (notes, instructions) = (c.ManualNotes.Trim(), c.Instructions.Trim());
        if (instructions.Length > 4_000) throw new ValidationException(new Dictionary<string, string> { ["instructions"] = "At most 4 000 characters" });
        await read.ReleaseAsync(ct);
        await write.ReleaseAsync(ct);
        var markdown = await composer.ComposeAsync(collected, version, notes, instructions, new ProviderScope(c.WorkspaceId, user.RequireUser()), ct);
        return await drafts.SaveAsync(new ReleaseDraftInput(c.WorkspaceId, c.ProjectId, version, Title(markdown, version), markdown, notes), collected, ct);
    }

    private static string Title(string markdown, string version)
    {
        var heading = markdown.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("# ", StringComparison.Ordinal))?[2..].Trim();
        return heading is { Length: > 0 and <= 300 } ? heading : $"Release {version}";
    }
}

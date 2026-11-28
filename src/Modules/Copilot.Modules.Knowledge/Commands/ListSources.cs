using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>A page of sources of a scope (workspace | private | threads | all), newest first, with totals. Shared:
/// knowledge.manage; others' private / chat: run.read; Mine: the caller's own (any member).</summary>
[RequiresPermission("workspace.read")]
public sealed record ListSourcesQuery(Guid WorkspaceId, string Scope, string Query = "", DateTimeOffset? BeforeAt = null, Guid? BeforeId = null,
    int Limit = 50, bool Mine = false) : IQuery<SourcePage>;

/// <summary>Handles <see cref="ListSourcesQuery"/>.</summary>
public sealed class ListSourcesQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<ListSourcesQuery, SourcePage>
{
    private static readonly string[] Scopes = ["workspace", "private", "threads", "instance", "all"];

    public async ValueTask<SourcePage> Handle(ListSourcesQuery q, CancellationToken ct)
    {
        if (!Scopes.Contains(q.Scope)) throw new InvalidArgumentException("VALIDATION_FAILED", "scope: workspace | private | threads | instance | all");
        if (!q.Mine) await auth.RequireAsync(q.WorkspaceId, q.Scope is "workspace" or "instance" ? "knowledge.manage" : "run.read", ct);
        var limit = Math.Clamp(q.Limit, 1, 200);
        var rows = await db.ListSourcesAsync(q.WorkspaceId, q.Mine ? "private" : q.Scope, q.Mine ? user.RequireUser() : null, q.Query.Trim(), q.BeforeAt,
            q.BeforeId, limit + 1, ct);
        var counts = await db.SourceCountsAsync(q.WorkspaceId, ct) ?? new SourceCountsRow(0, 0, 0, 0, 0);
        return new SourcePage(rows.Count > limit ? rows.GetRange(0, limit) : rows, rows.Count > limit, counts);
    }
}

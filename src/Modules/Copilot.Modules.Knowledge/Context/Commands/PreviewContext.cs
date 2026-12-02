using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record PreviewContextQuery(Guid? WorkspaceId, string Question, IReadOnlyList<string> McpServers) : IQuery<ContextPreview>;

public sealed class PreviewContextQueryHandler(IRunContextSource source, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<PreviewContextQuery, ContextPreview>
{
    public async ValueTask<ContextPreview> Handle(PreviewContextQuery q, CancellationToken ct)
    {
        ContextRules.RequireQuery(q.Question, "question");
        await ContextAccess.RequireWorkspaceAsync(auth, q.WorkspaceId, ct);
        var tools = q.McpServers.Where(s => s.Length > 0).Distinct(StringComparer.Ordinal).Select(s => s + "__preview").ToList();
        var context = await source.GetAsync(new RunContextRequest(new ProviderScope(q.WorkspaceId, user.RequireUser()), q.Question, tools, []), ct);
        return new(context.Text, ContextTokens.Estimate(context.Text), context.Attached);
    }
}

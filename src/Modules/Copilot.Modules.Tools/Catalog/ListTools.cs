using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tools.Catalog;

/// <summary>Every tool an agent of this workspace can bind: built-in plus the workspace's MCP servers.</summary>
[RequiresPermission("workspace.read")]
public sealed record ListToolsQuery(Guid WorkspaceId) : IQuery<List<ToolInfo>>;

/// <summary>Handles <see cref="ListToolsQuery"/>.</summary>
public sealed class ListToolsQueryHandler(ToolCatalog catalog, ICurrentUser user) : IQueryHandler<ListToolsQuery, List<ToolInfo>>
{
    public async ValueTask<List<ToolInfo>> Handle(ListToolsQuery q, CancellationToken ct) =>
        [.. (await catalog.AvailableAsync(new ProviderScope(q.WorkspaceId, user.UserId), ct)).OrderBy(t => t.Name, StringComparer.Ordinal).Select(t =>
            new ToolInfo(t.Name, t.Description, t.JsonSchema.GetRawText(), ToolMetadata.IsSideEffect(t), t.Name.Contains("__", StringComparison.Ordinal) ? "mcp:" + t.Name[..t.Name.IndexOf("__", StringComparison.Ordinal)] : "builtin"))];
}

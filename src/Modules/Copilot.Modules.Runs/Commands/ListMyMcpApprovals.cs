using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>The caller's pending approvals from MCP sessions (MCP-03): Chatbox shows them as approval cards.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListMyMcpApprovalsQuery : IQuery<List<McpApprovalRow>>;

/// <summary>Handles <see cref="ListMyMcpApprovalsQuery"/>.</summary>
public sealed class ListMyMcpApprovalsQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListMyMcpApprovalsQuery, List<McpApprovalRow>>
{
    public async ValueTask<List<McpApprovalRow>> Handle(ListMyMcpApprovalsQuery q, CancellationToken ct) => await db.ListMyMcpApprovalsAsync(user.RequireUser(), ct);
}

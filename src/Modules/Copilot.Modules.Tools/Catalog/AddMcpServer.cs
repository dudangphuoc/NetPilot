using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tools.Mcp;
using Copilot.Modules.Tools.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tools.Catalog;

/// <summary>Connect an MCP server (Streamable HTTP) to a workspace; its tools become `name__tool`. The optional
/// Authorization value is sealed and only its hint is returned.</summary>
[RequiresPermission("tool.write")]
public sealed record AddMcpServerCommand(Guid WorkspaceId, string Name, string Url, string? Authorization) : ICommand<Guid>;

/// <summary>Handles <see cref="AddMcpServerCommand"/>.</summary>
public sealed class AddMcpServerCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, SecretBox box, McpUrlGuard guard)
    : ICommandHandler<AddMcpServerCommand, Guid>
{
    public async ValueTask<Guid> Handle(AddMcpServerCommand c, CancellationToken ct)
    {
        var urlProblem = guard.Problem(c.Url);
        IdentityRules.Require(
            ("name", ToolRules.IsServerName(c.Name), "a-z0-9 and '-', 1–24, starting with a letter or digit"),
            ("url", urlProblem is null, urlProblem ?? ""),
            ("authorization", c.Authorization is null or { Length: >= 1 and <= 4096 }, "1–4096 characters"));
        if (await db.McpServerNameTakenAsync(c.WorkspaceId, c.Name, ct)) throw new ConflictException("TOOL_MCP_NAME_TAKEN", $"An MCP server named '{c.Name}' exists");
        var id = Ids.New();
        var secret = c.Authorization is { } auth ? box.Seal(auth, id) : null;
        await db.InsertMcpServerAsync(id, c.WorkspaceId, c.Name, c.Url, secret, secret is null ? null : box.CurrentVersion,
            c.Authorization is { Length: >= 8 } a ? "…" + a[^4..] : null, user.UserId, clock.UtcNow, ct);
        return id;
    }
}

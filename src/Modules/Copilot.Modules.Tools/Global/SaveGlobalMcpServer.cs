using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tools.Catalog;
using Copilot.Modules.Tools.Mcp;
using Copilot.Modules.Tools.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tools.Global;

[Access(AccessKind.Authenticated)]
public sealed record SaveGlobalMcpServerCommand(Guid? Id, string Name, string Url, string? Authorization) : ICommand<Guid>
{
    public override string ToString() => $"SaveGlobalMcpServerCommand({Id}, {Name}, {Url}, sealed)";
}

public sealed class SaveGlobalMcpServerCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, SecretBox box, McpUrlGuard guard, GlobalMcpAccess access)
    : ICommandHandler<SaveGlobalMcpServerCommand, Guid>
{
    public async ValueTask<Guid> Handle(SaveGlobalMcpServerCommand c, CancellationToken ct)
    {
        await access.RequireAdminAsync(ct);
        var ws = await access.WorkspaceAsync(ct);
        var urlProblem = guard.Problem(c.Url);
        IdentityRules.Require(
            ("name", ToolRules.IsServerName(c.Name), "a-z0-9 and '-', 1–24, starting with a letter or digit"),
            ("url", urlProblem is null, urlProblem ?? ""),
            ("authorization", c.Authorization is null or { Length: >= 1 and <= 4096 }, "1–4096 characters"));
        var id = c.Id ?? Ids.New();
        if (await db.GlobalMcpNameTakenAsync(ws, c.Name, id, ct)) throw new ConflictException("TOOL_MCP_NAME_TAKEN", $"An MCP server named '{c.Name}' exists");
        var secret = c.Authorization is { } auth ? box.Seal(auth, id) : null;
        var hint = c.Authorization is { Length: >= 8 } a ? "…" + a[^4..] : null;
        var now = clock.UtcNow;
        if (c.Id is null)
            await db.InsertMcpServerAsync(id, ws, c.Name, c.Url, secret, secret is null ? null : box.CurrentVersion, hint, user.UserId, now, ct);
        else if (await db.GlobalMcpUpdateAsync(ws, id, c.Name, c.Url, secret, secret is null ? null : box.CurrentVersion, hint, now, ct) is null)
            throw new NotFoundException("TOOL_MCP_NOT_FOUND", "No such MCP server");
        return id;
    }
}

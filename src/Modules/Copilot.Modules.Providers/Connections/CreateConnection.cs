using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Add a provider connection for the instance, a workspace or the caller (BYOK); the key is sealed with
/// SecretBox and only its hint is ever returned.</summary>
[Access(AccessKind.Authenticated)]
public sealed record CreateConnectionCommand(OwnerKind Owner, Guid? WorkspaceId, string Name, ProviderProtocol Protocol, ProviderType Type, string Endpoint,
    string ApiKey, string DefaultModel) : ICommand<Guid>;

/// <summary>Handles <see cref="CreateConnectionCommand"/>.</summary>
public sealed class CreateConnectionCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, ConnectionAccess access, SecretBox box)
    : ICommandHandler<CreateConnectionCommand, Guid>
{
    public async ValueTask<Guid> Handle(CreateConnectionCommand c, CancellationToken ct)
    {
        ProviderRules.RequireConnection(c.Name, c.Protocol, c.Type, c.Endpoint, c.ApiKey, c.DefaultModel);
        await access.RequireCreateAsync(c.Owner, c.WorkspaceId, ct);
        var id = Ids.New();
        var workspace = c.Owner == OwnerKind.Workspace ? c.WorkspaceId : null;
        var owner = c.Owner == OwnerKind.User ? user.RequireUser() : (Guid?)null;
        await db.InsertConnectionAsync(id, c.Owner, workspace, owner, c.Name.Trim(), c.Protocol, c.Type, c.Endpoint.Trim(), box.Seal(c.ApiKey, id),
            box.CurrentVersion, ProviderRules.Hint(c.ApiKey), c.DefaultModel.Trim(), user.UserId, clock.UtcNow, ct);
        return id;
    }
}

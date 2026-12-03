using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.App;

public sealed class AppSecretStore(SecretBox box)
{
    public async Task<AppSecrets?> FindAsync(IReadSession db, Guid workspaceId, CancellationToken ct)
    {
        if (await db.GetWorkspaceAppAsync(workspaceId, ct) is not { } row) return null;
        var owner = GlobalIntegrations.OwnerId;
        return new AppSecrets(row.AppId, row.ClientId, box.Open(row.PrivateKey, row.KeyVersion, owner), box.Open(row.WebhookSecret, row.KeyVersion, owner),
            row.ClientSecret is { } c ? box.Open(c, row.KeyVersion, owner) : null, row.UpdatedAt);
    }

    public async Task<AppSecrets> RequireAsync(IReadSession db, Guid workspaceId, CancellationToken ct) =>
        await FindAsync(db, workspaceId, ct) is { Available: true } app ? app : throw new PreconditionException("TASKS_GITHUB_APP_NOT_CONFIGURED",
            "This project uses no GitHub App: a project admin picks a GitHub App connection in the project settings, GitHub");
}

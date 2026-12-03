using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.App;

public sealed class AppSecretStore(SecretBox box)
{
    public async Task<AppSecrets?> FindAsync(IReadSession db, Guid workspaceId, CancellationToken ct) =>
        await db.GetWorkspaceAppAsync(workspaceId, ct) is { } row
            ? new AppSecrets(row.AppId, row.ClientId, box.Open(row.PrivateKey, row.KeyVersion, workspaceId), box.Open(row.WebhookSecret, row.KeyVersion, workspaceId),
                row.ClientSecret is { } c ? box.Open(c, row.KeyVersion, workspaceId) : null, row.UpdatedAt)
            : null;

    public async Task<AppSecrets> RequireAsync(IReadSession db, Guid workspaceId, CancellationToken ct) =>
        await FindAsync(db, workspaceId, ct) is { Available: true } app ? app : throw new PreconditionException("TASKS_GITHUB_APP_NOT_CONFIGURED",
            "The GitHub App of this project is not configured: a project admin enters App ID, Client ID and private key in the project settings, GitHub");

    public Task SaveAsync(IWriteSession db, Guid workspaceId, AppSecrets secrets, Guid? updatedBy, DateTimeOffset now, CancellationToken ct) =>
        db.UpsertWorkspaceAppAsync(workspaceId, secrets.AppId, secrets.ClientId, box.Seal(secrets.PrivateKeyPem, workspaceId), box.Seal(secrets.WebhookSecret, workspaceId),
            secrets.ClientSecret is { } c ? box.Seal(c, workspaceId) : null, box.CurrentVersion, updatedBy, now, ct);
}

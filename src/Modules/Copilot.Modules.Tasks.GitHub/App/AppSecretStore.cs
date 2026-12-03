using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.App;

public sealed class AppSecretStore(SecretBox box)
{
    public async Task<AppSecrets?> FindAsync(IReadSession db, CancellationToken ct) =>
        await db.GetAppSettingsAsync(ct) is { } row
            ? new AppSecrets(box.Open(row.PrivateKey, row.KeyVersion, AppSecrets.Owner), box.Open(row.WebhookSecret, row.KeyVersion, AppSecrets.Owner),
                row.ClientSecret is { } c ? box.Open(c, row.KeyVersion, AppSecrets.Owner) : null)
            : null;

    public async Task<AppSecrets> RequireAsync(IReadSession db, CancellationToken ct) =>
        await FindAsync(db, ct) ?? throw new PreconditionException("TASKS_GITHUB_APP_NOT_CONFIGURED",
            "The GitHub App of this instance has no private key yet: an instance administrator enters it in Admin, page Task");

    public Task SaveAsync(IWriteSession db, AppSecrets secrets, Guid? updatedBy, DateTimeOffset now, CancellationToken ct) =>
        db.UpsertAppSettingsAsync(box.Seal(secrets.PrivateKeyPem, AppSecrets.Owner), box.Seal(secrets.WebhookSecret, AppSecrets.Owner),
            secrets.ClientSecret is { } c ? box.Seal(c, AppSecrets.Owner) : null, box.CurrentVersion, updatedBy, now, ct);
}

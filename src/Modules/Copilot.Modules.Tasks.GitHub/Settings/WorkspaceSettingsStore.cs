using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Settings;

public sealed class WorkspaceSettingsStore(SecretBox box)
{
    public async Task<WorkspaceGitHubSettings> GetAsync(IReadSession db, Guid workspaceId, CancellationToken ct)
    {
        if (await db.GetWorkspaceSettingsAsync(workspaceId, ct) is not { } row) return WorkspaceGitHubSettings.Default;
        return new(row.Mode, row.Token is { } t ? box.Open(t, row.KeyVersion, workspaceId) : null, row.TokenLogin,
            row.WebhookSecret is { } w ? box.Open(w, row.KeyVersion, workspaceId) : null, row.UpdatedAt);
    }

    public Task SaveAsync(IWriteSession db, Guid workspaceId, WorkspaceGitHubSettings s, Guid? updatedBy, DateTimeOffset now, CancellationToken ct) =>
        db.UpsertWorkspaceSettingsAsync(workspaceId, s.Mode, s.Token is { } t ? box.Seal(t, workspaceId) : null, s.TokenLogin,
            s.WebhookSecret is { } w ? box.Seal(w, workspaceId) : null, box.CurrentVersion, updatedBy, now, ct);
}

using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Settings;

public sealed class WorkspaceSettingsStore(SecretBox box)
{
    public async Task<WorkspaceGitHubSettings> GetAsync(IReadSession db, Guid workspaceId, CancellationToken ct)
    {
        if (await db.GetWorkspaceSettingsAsync(workspaceId, ct) is not { } row) return WorkspaceGitHubSettings.Default;
        var owner = GlobalIntegrations.OwnerId;
        return new(row.Mode, row.Token is { } t ? box.Open(t, row.KeyVersion, owner) : null, row.TokenLogin,
            row.WebhookSecret is { } w ? box.Open(w, row.KeyVersion, owner) : null, row.UpdatedAt);
    }
}

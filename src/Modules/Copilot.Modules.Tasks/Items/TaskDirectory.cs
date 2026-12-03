using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Items;

public sealed class TaskDirectory(IWriteSession db, IClock clock)
{
    public Task<ItemRow?> GetItemAsync(Guid workspaceId, Guid itemId, CancellationToken ct) => db.GetItemAsync(workspaceId, itemId, ct);

    public Task<string?> GetProjectKeyAsync(Guid workspaceId, Guid projectId, CancellationToken ct) => db.GetProjectKeyAsync(workspaceId, projectId, ct);

    public Task<Guid> EnsureProjectAsync(Guid workspaceId, string key, string name, CancellationToken ct)
    {
        var label = name.Trim() is { Length: > 0 } n ? n[..Math.Min(n.Length, 200)] : key;
        return db.EnsureProjectAsync(Ids.New(), workspaceId, key, label, clock.UtcNow, ct);
    }

    public Task<Guid> EnsureJiraPersonAsync(Guid workspaceId, string accountId, string displayName, string? email, CancellationToken ct)
    {
        var name = displayName.Trim() is { Length: > 0 } n ? n[..Math.Min(n.Length, 200)] : accountId[..Math.Min(accountId.Length, 200)];
        var mail = email?.Trim() is { Length: > 0 and <= 254 } m ? m : null;
        return db.EnsureJiraPersonAsync(Ids.New(), workspaceId, name, mail, accountId, clock.UtcNow, ct);
    }

    public Task<bool> KeyTakenAsync(Guid workspaceId, string key, Guid itemId, CancellationToken ct) => db.ItemKeyTakenAsync(workspaceId, key, itemId, ct);

    public Task<string?> JiraAccountOfAsync(Guid workspaceId, Guid personId, CancellationToken ct) => db.GetPersonJiraAccountAsync(workspaceId, personId, ct);
}

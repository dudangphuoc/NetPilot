using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Webhooks;

[Access(AccessKind.Internal)]
public sealed record ApplyGitHubDeliveryCommand(Guid DeliveryId, Guid Lease, string Event, string Payload, Guid? WorkspaceId = null,
    Guid? GlobalConnectionId = null) : ICommand<int>;

public sealed class ApplyGitHubDeliveryCommandHandler(IWriteSession db, IClock clock, DeliveryHandlers handlers)
    : ICommandHandler<ApplyGitHubDeliveryCommand, int>
{
    public async ValueTask<int> Handle(ApplyGitHubDeliveryCommand c, CancellationToken ct)
    {
        var applied = 0;
        if (DeliveryHandlers.Handles(c.Event) && (c.WorkspaceId is not null || c.GlobalConnectionId is not null))
        {
            using var doc = JsonDocument.Parse(c.Payload);
            var root = doc.RootElement;
            var repository = GitHubJson.Obj(root, "repository");
            var owner = GitHubJson.Str(GitHubJson.Obj(repository, "owner"), "login") ?? "";
            var name = GitHubJson.Str(repository, "name") ?? "";
            var targets = c.GlobalConnectionId is { } global
                ? await db.FindGlobalReposByNameAsync(global, owner, name, Installation(root), ct)
                : await db.FindWorkspaceReposByNameAsync(c.WorkspaceId!.Value, owner, name, ct);
            foreach (var target in targets)
            {
                await handlers.ApplyAsync(c.Event, root, target.WorkspaceId, target.Id, ct);
                applied++;
            }
        }
        await db.FinishDeliveryAsync(c.DeliveryId, c.Lease, applied == 0 ? "no enabled workspace bound this repo or event" : null, clock.UtcNow, ct);
        return applied;
    }

    private static long? Installation(JsonElement root) =>
        root.TryGetProperty("installation", out var i) && i.ValueKind == JsonValueKind.Object && i.TryGetProperty("id", out var id)
            && id.ValueKind == JsonValueKind.Number && id.TryGetInt64(out var value) ? value : null;
}

using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Webhooks;

[Access(AccessKind.Internal)]
public sealed record ApplyGitHubDeliveryCommand(Guid DeliveryId, Guid Lease, string Event, string Payload, Guid? WorkspaceId = null) : ICommand<int>;

public sealed class ApplyGitHubDeliveryCommandHandler(IWriteSession db, IClock clock, TaskPolicies policies, DeliveryHandlers handlers)
    : ICommandHandler<ApplyGitHubDeliveryCommand, int>
{
    public async ValueTask<int> Handle(ApplyGitHubDeliveryCommand c, CancellationToken ct)
    {
        var applied = 0;
        if (DeliveryHandlers.Handles(c.Event))
        {
            using var doc = JsonDocument.Parse(c.Payload);
            var root = doc.RootElement;
            var repository = GitHubJson.Obj(root, "repository");
            var installation = GitHubJson.Long(GitHubJson.Obj(root, "installation"), "id") ?? 0;
            var owner = GitHubJson.Str(GitHubJson.Obj(repository, "owner"), "login") ?? "";
            var name = GitHubJson.Str(repository, "name") ?? "";
            var targets = c.WorkspaceId is { } ws ? await db.FindWorkspaceReposByNameAsync(ws, owner, name, ct)
                : await db.FindReposByNameAsync(installation, owner, name, ct);
            foreach (var target in targets)
            {
                if (!await EnabledAsync(target.WorkspaceId, ct)) continue;
                await handlers.ApplyAsync(c.Event, root, target.WorkspaceId, target.Id, ct);
                applied++;
            }
        }
        await db.FinishDeliveryAsync(c.DeliveryId, c.Lease, applied == 0 ? "no enabled workspace bound this repo or event" : null, clock.UtcNow, ct);
        return applied;
    }

    private async Task<bool> EnabledAsync(Guid workspaceId, CancellationToken ct) =>
        (await policies.GetAsync(workspaceId, TaskFeatures.Core, ct)).Enabled && (await policies.GetAsync(workspaceId, TaskFeatures.GitHub, ct)).Enabled;
}

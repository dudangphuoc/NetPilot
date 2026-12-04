using System.Text;
using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Security;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.GitHub.Webhooks;

[Access(AccessKind.Anonymous)]
public sealed record ReceiveGitHubWebhookCommand(string Event, string DeliveryId, string? Signature, byte[] Body, Guid WorkspaceId, bool App) : ICommand<bool>
{
    public override string ToString() => $"ReceiveGitHubWebhookCommand({Event}, {DeliveryId}, {Body.Length} bytes, {WorkspaceId}, app={App})";
}

public sealed class ReceiveGitHubWebhookCommandHandler(IWriteSession db, IClock clock, AppSecretStore secrets, WorkspaceSettingsStore settings,
    ILogger<ReceiveGitHubWebhookCommandHandler> log)
    : ICommandHandler<ReceiveGitHubWebhookCommand, bool>
{
    public const int MaxBody = 25 * 1024 * 1024;

    public async ValueTask<bool> Handle(ReceiveGitHubWebhookCommand c, CancellationToken ct)
    {
        if (await SecretAsync(c, ct) is not { Length: > 0 } secret || !WebhookSignature.Matches(secret, c.Body, c.Signature))
            throw new UnauthenticatedException("TASKS_GITHUB_WEBHOOK_SIGNATURE", "X-Hub-Signature-256 does not match the webhook secret");
        if (c.Event.Length is 0 or > 64 || c.DeliveryId.Length is 0 or > 100 || c.Body.Length > MaxBody || !IsObject(c.Body))
            throw new InvalidArgumentException("TASKS_GITHUB_WEBHOOK_INVALID", "A GitHub webhook needs X-GitHub-Event, X-GitHub-Delivery and a JSON object body");
        log.LogWarning("deprecated webhook route for workspace {Workspace}: register /api/webhooks/github/global/<connection id> in GitHub", c.WorkspaceId);
        await db.InsertDeliveryAsync(Ids.New(), c.DeliveryId, c.Event, Encoding.UTF8.GetString(c.Body), clock.UtcNow, c.WorkspaceId, ct);
        return true;
    }

    private async Task<string?> SecretAsync(ReceiveGitHubWebhookCommand c, CancellationToken ct) => c.App
        ? (await secrets.FindAsync(db, c.WorkspaceId, ct))?.WebhookSecret
        : await settings.GetAsync(db, c.WorkspaceId, ct) is { UsesToken: true, WebhookSecret: { } own } ? own : null;

    private static bool IsObject(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException) { return false; }
    }
}

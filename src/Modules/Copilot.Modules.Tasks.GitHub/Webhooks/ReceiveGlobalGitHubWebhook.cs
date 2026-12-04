using System.Text;
using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Webhooks;

[Access(AccessKind.Anonymous)]
public sealed record ReceiveGlobalGitHubWebhookCommand(string Event, string DeliveryId, string? Signature, byte[] Body, Guid GlobalConnectionId) : ICommand<bool>
{
    public override string ToString() => $"ReceiveGlobalGitHubWebhookCommand({Event}, {DeliveryId}, {Body.Length} bytes, {GlobalConnectionId})";
}

public sealed class ReceiveGlobalGitHubWebhookCommandHandler(IWriteSession db, IClock clock, SecretBox box)
    : ICommandHandler<ReceiveGlobalGitHubWebhookCommand, bool>
{
    public async ValueTask<bool> Handle(ReceiveGlobalGitHubWebhookCommand c, CancellationToken ct)
    {
        var global = await db.GlobalGetAsync(c.GlobalConnectionId, ct);
        if (global is not { WebhookSecret: { } hook }
            || !WebhookSignature.Matches(box.Open(hook, global.KeyVersion, GlobalIntegrations.OwnerId), c.Body, c.Signature))
            throw new UnauthenticatedException("TASKS_GITHUB_WEBHOOK_SIGNATURE", "X-Hub-Signature-256 does not match the webhook secret");
        if (c.Event.Length is 0 or > 64 || c.DeliveryId.Length is 0 or > 100 || c.Body.Length > ReceiveGitHubWebhookCommandHandler.MaxBody || !IsObject(c.Body))
            throw new InvalidArgumentException("TASKS_GITHUB_WEBHOOK_INVALID", "A GitHub webhook needs X-GitHub-Event, X-GitHub-Delivery and a JSON object body");
        await db.InsertGlobalDeliveryAsync(Ids.New(), c.DeliveryId, c.Event, Encoding.UTF8.GetString(c.Body), clock.UtcNow, global.Id, ct);
        return true;
    }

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

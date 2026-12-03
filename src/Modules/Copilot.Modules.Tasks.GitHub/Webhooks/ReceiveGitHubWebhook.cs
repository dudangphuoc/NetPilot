using System.Text;
using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Webhooks;

[Access(AccessKind.Anonymous)]
public sealed record ReceiveGitHubWebhookCommand(string Event, string DeliveryId, string? Signature, byte[] Body) : ICommand<bool>
{
    public override string ToString() => $"ReceiveGitHubWebhookCommand({Event}, {DeliveryId}, {Body.Length} bytes)";
}

public sealed class ReceiveGitHubWebhookCommandHandler(IWriteSession db, IClock clock, AppSecretStore secrets)
    : ICommandHandler<ReceiveGitHubWebhookCommand, bool>
{
    public const int MaxBody = 25 * 1024 * 1024;

    public async ValueTask<bool> Handle(ReceiveGitHubWebhookCommand c, CancellationToken ct)
    {
        var app = await secrets.FindAsync(db, ct);
        if (app is null || !WebhookSignature.Matches(app.WebhookSecret, c.Body, c.Signature))
            throw new UnauthenticatedException("TASKS_GITHUB_WEBHOOK_SIGNATURE", "X-Hub-Signature-256 does not match the webhook secret");
        if (c.Event.Length is 0 or > 64 || c.DeliveryId.Length is 0 or > 100 || c.Body.Length > MaxBody || !IsObject(c.Body))
            throw new InvalidArgumentException("TASKS_GITHUB_WEBHOOK_INVALID", "A GitHub webhook needs X-GitHub-Event, X-GitHub-Delivery and a JSON object body");
        await db.InsertDeliveryAsync(Ids.New(), c.DeliveryId, c.Event, Encoding.UTF8.GetString(c.Body), clock.UtcNow, ct);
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

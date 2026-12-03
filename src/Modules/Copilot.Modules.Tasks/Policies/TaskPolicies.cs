using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Policies;

public sealed class TaskPolicies(IReadSession readDb, IWriteSession writeDb, IClock clock)
{
    public async Task RequireEnabledAsync(Guid workspaceId, string feature, CancellationToken ct)
    {
        var needed = feature == TaskFeatures.Core ? 1 : 2;
        if (await readDb.CountEnabledAsync(workspaceId, feature, ct) < needed)
            throw new ForbiddenException("TASKS_FEATURE_DISABLED", $"Feature {feature} is disabled in this workspace");
    }

    public async Task<Guid[]> ListEnabledWorkspacesAsync(string feature, CancellationToken ct)
    {
        HashSet<Guid> off = [.. (await readDb.ListSwitchedOffWorkspacesAsync(feature, ct)).Select(w => w.WorkspaceId)];
        return [.. (await readDb.ListLiveWorkspacesAsync(ct)).Select(w => w.WorkspaceId).Where(id => !off.Contains(id))];
    }

    public async Task<FeaturePolicyRow> GetAsync(Guid workspaceId, string feature, CancellationToken ct) =>
        (await readDb.ListPoliciesAsync(workspaceId, ct)).FirstOrDefault(p => p.Feature == feature) ?? new(feature, true, "{}", null, DateTimeOffset.MinValue);

    public async Task SetAsync(Guid workspaceId, string feature, bool enabled, string settings, Guid? updatedBy, CancellationToken ct)
    {
        if (!TaskFeatures.All.Contains(feature))
            throw new ValidationException(new Dictionary<string, string> { ["feature"] = $"One of {string.Join(", ", TaskFeatures.All)}" });
        await writeDb.UpsertPolicyAsync(workspaceId, feature, enabled, NormalizeSettings(settings), updatedBy, clock.UtcNow, ct);
    }

    private static string NormalizeSettings(string settings)
    {
        if (string.IsNullOrWhiteSpace(settings)) return "{}";
        if (settings.Length > 16_384) throw new ValidationException(new Dictionary<string, string> { ["settings"] = "At most 16 384 characters" });
        try
        {
            using var doc = JsonDocument.Parse(settings);
            return doc.RootElement.ValueKind == JsonValueKind.Object ? settings
                : throw new ValidationException(new Dictionary<string, string> { ["settings"] = "Must be a JSON object" });
        }
        catch (JsonException)
        {
            throw new ValidationException(new Dictionary<string, string> { ["settings"] = "Must be valid JSON" });
        }
    }
}

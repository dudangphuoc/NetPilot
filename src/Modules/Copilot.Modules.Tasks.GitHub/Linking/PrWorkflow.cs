using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Linking;

public sealed class PrWorkflow(IWriteSession db, ITaskWorkflowTrigger trigger)
{
    public const string PrLinked = "pr_linked";
    public const string PrMerged = "pr_merged";
    public const string ReviewApproved = "review_approved";
    public const string ChangesRequested = "changes_requested";

    public static string? ForVerdict(string verdict) => verdict switch
    {
        "approve" => ReviewApproved,
        "changes" => ChangesRequested,
        _ => null,
    };

    public async Task FireAsync(Guid workspaceId, IEnumerable<Guid> itemIds, string name, CancellationToken ct)
    {
        foreach (var itemId in itemIds.Distinct()) await trigger.FireAsync(workspaceId, itemId, name, ct);
    }

    public async Task FireAsync(Guid workspaceId, Guid prId, string? name, CancellationToken ct)
    {
        if (name is null) return;
        var links = await db.LinkedItemsAsync(workspaceId, [prId], ct);
        await FireAsync(workspaceId, links.Select(l => l.ItemId), name, ct);
    }
}

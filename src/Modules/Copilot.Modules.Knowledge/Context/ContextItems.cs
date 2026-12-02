using System.Security.Cryptography;
using System.Text;
using Copilot.Data;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Context;

public sealed class ContextItems(ContextSettingsCache settings, IClock clock)
{
    public async Task<ContextItemSave> SaveAsync(IWriteSession db, ContextItemInput input, CancellationToken ct)
    {
        ContextRules.RequireItem(input.Path, input.Kind, input.Title, input.Summary, input.Content);
        if (await db.ContextLockPackAsync(input.PackId, ct) is null) throw ContextRules.NotFound();
        var existing = await ExistingAsync(db, input, ct);
        var values = await settings.GetAsync(ct);
        var next = Draft(input, existing, values.SummaryTokens);
        if (existing is null) return new(DocumentOutcome.Added, await InsertAsync(db, input, next, ct));
        if (Same(existing, next)) return new(DocumentOutcome.Unchanged, await KeepAsync(db, input, existing, next, ct));
        return new(DocumentOutcome.Updated, await UpdateAsync(db, input, existing, next, values.KeepVersions, ct));
    }

    public async Task<bool> DeleteAsync(IWriteSession db, Guid packId, Guid itemId, CancellationToken ct)
    {
        if (await db.ContextLockPackAsync(packId, ct) is null) return false;
        if (await db.ContextDeleteItemAsync(itemId, packId, clock.UtcNow, ct) == 0) return false;
        await db.ContextDeleteChunksAsync(itemId, ct);
        await db.ContextBumpPackAsync(packId, clock.UtcNow, ct);
        return true;
    }

    public static string Sha256(string content) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private static async Task<ContextItemRow?> ExistingAsync(IWriteSession db, ContextItemInput input, CancellationToken ct)
    {
        if (input.ItemId is { } id)
        {
            var item = await db.ContextGetItemAsync(id, ct);
            if (item is null || item.PackId != input.PackId) throw ContextRules.NotFound();
            if (item.Path != input.Path && await db.ContextItemByPathAsync(input.PackId, input.Path, ct) is not null) throw ContextRules.PathTaken();
            return item;
        }
        var byPath = await db.ContextItemByPathAsync(input.PackId, input.Path, ct);
        if (byPath is null || (input.ConnectorId is { } connector && byPath.ConnectorId == connector)) return byPath;
        throw ContextRules.PathTaken();
    }

    private static ContextItemDraft Draft(ContextItemInput input, ContextItemRow? existing, int summaryTokens)
    {
        var sha = Sha256(input.Content);
        var digest = ContextSummary.Build(input.Path, input.Content, summaryTokens);
        var (kind, kindManual) = input.Kind switch
        {
            null when existing is { KindManual: true } => (existing.Kind, true),
            null or "" => (digest.Kind, false),
            var given => (given, given != digest.Kind),
        };
        var title = string.IsNullOrEmpty(input.Title) ? digest.Title : input.Title;
        var auto = existing is { SummaryManual: false } && existing.SummarySourceSha256 == sha ? existing.Summary : digest.Summary;
        var (summary, summaryManual, source) = input.Summary switch
        {
            null when existing is { SummaryManual: true } => (existing.Summary, true, existing.SummarySourceSha256),
            null or "" => (auto, false, sha),
            var given when given == auto => (auto, false, sha),
            var given => (given, true, existing?.SummarySourceSha256 ?? ""),
        };
        return new(input.Path, kind, kindManual, title, summary, summaryManual, source, input.Content, sha);
    }

    private static bool Same(ContextItemRow existing, ContextItemDraft next) =>
        existing.Path == next.Path && existing.Kind == next.Kind && existing.Title == next.Title && existing.Summary == next.Summary
        && existing.ContentSha256 == next.ContentSha256;

    private static async Task<ContextItemRow> KeepAsync(IWriteSession db, ContextItemInput input, ContextItemRow existing, ContextItemDraft next,
        CancellationToken ct)
    {
        if (existing.KindManual != next.KindManual || existing.SummaryManual != next.SummaryManual)
        {
            await db.ContextSetFlagsAsync(existing.Id, next.KindManual, next.SummaryManual, next.SummarySource, ct);
            existing = existing with { KindManual = next.KindManual, SummaryManual = next.SummaryManual, SummarySourceSha256 = next.SummarySource };
        }
        if (input.ExternalVersion is not { } version || version == existing.ExternalVersion) return existing;
        await db.ContextSetExternalVersionAsync(existing.Id, version, ct);
        return existing with { ExternalVersion = version };
    }

    private async Task<ContextItemRow> InsertAsync(IWriteSession db, ContextItemInput input, ContextItemDraft next, CancellationToken ct)
    {
        if (await db.ContextCountItemsAsync(input.PackId, ct) >= ContextRules.MaxItemsPerPack)
            throw ContextRules.Limit($"a pack holds at most {ContextRules.MaxItemsPerPack} items");
        var id = Ids.New();
        var now = clock.UtcNow;
        await db.ContextInsertItemAsync(id, input.PackId, next.Path, next.Kind, next.KindManual, next.Title, next.Summary, next.SummaryManual, next.SummarySource,
            next.Content, next.ContentSha256, input.ExternalVersion ?? "", input.ConnectorId, now, ct);
        await db.ContextInsertVersionAsync(id, 1, next.Kind, next.Title, next.Summary, next.Content, next.ContentSha256, input.ActorId, now, ct);
        await db.ContextBumpPackAsync(input.PackId, now, ct);
        return await db.ContextGetItemAsync(id, ct) ?? throw ContextRules.NotFound();
    }

    private async Task<ContextItemRow> UpdateAsync(IWriteSession db, ContextItemInput input, ContextItemRow existing, ContextItemDraft next, int keep,
        CancellationToken ct)
    {
        var now = clock.UtcNow;
        var version = existing.Version + 1;
        var requeue = existing.Title != next.Title || existing.Summary != next.Summary || existing.ContentSha256 != next.ContentSha256;
        await db.ContextUpdateItemAsync(existing.Id, next.Path, next.Kind, next.KindManual, next.Title, next.Summary, next.SummaryManual, next.SummarySource,
            next.Content, next.ContentSha256, version, input.ExternalVersion ?? existing.ExternalVersion, input.ConnectorId ?? existing.ConnectorId, requeue, now, ct);
        await db.ContextInsertVersionAsync(existing.Id, version, next.Kind, next.Title, next.Summary, next.Content, next.ContentSha256, input.ActorId, now, ct);
        await db.ContextTrimVersionsAsync(existing.Id, Math.Max(1, keep), ct);
        await db.ContextBumpPackAsync(input.PackId, now, ct);
        return await db.ContextGetItemAsync(existing.Id, ct) ?? throw ContextRules.NotFound();
    }
}

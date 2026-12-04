using Copilot.Modules.Files.Storage;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraAttachmentFetch(JiraTransactions tx, FileStore files)
{
    public async Task<JiraIssue> CompleteAsync(JiraClient client, JiraConnectionRow connection, JiraIssue issue, CancellationToken ct)
    {
        if (issue.Attachments.Count == 0) return issue;
        var ws = connection.WorkspaceId;
        var known = (await tx.ReadAsync(async db => await db.JiraLinkedItemAsync(ws, connection.Id, issue.Id, ct) is { } item
                ? await db.JiraAttachmentFilesAsync(ws, item, ct)
                : []))
            .ToDictionary(r => r.ExternalId, StringComparer.Ordinal);
        HashSet<string> inline = issue.DescriptionAdf is { } adf
            ? [.. JiraAdf.Media(adf).Select(m => m.Alt ?? "").Where(a => a.Length > 0)]
            : [];
        var budget = TaskAttachments.MaxPerItem - known.Values.Count(k => k.Live);
        Guid? owner = null;
        List<JiraAttachment> resolved = [with(capacity: issue.Attachments.Count)];
        foreach (var a in issue.Attachments.Select(a => a with { Name = SafeName(a.Name), Inline = inline.Contains(a.Name) }))
        {
            if (known.TryGetValue(a.Id, out var row))
            {
                resolved.Add(row.Live ? a with { FileId = row.FileId } : a);
                continue;
            }
            if (a.Size > TaskAttachments.MaxBytes || budget <= 0 || (owner ??= await OwnerAsync(connection, ct)) is not { } user
                || await client.AttachmentAsync(a.Id, TaskAttachments.MaxBytes, ct) is not { } bytes)
            {
                resolved.Add(a);
                continue;
            }
            var stored = await files.SaveAsync(user, connection.WorkspaceId, a.Name, a.MediaType, bytes, "upload", ct);
            budget--;
            resolved.Add(a with { FileId = stored.Id, Size = stored.SizeBytes, MediaType = stored.MediaType });
        }
        return issue with { Attachments = resolved, Fields = Described(issue, resolved) };
    }

    private Task<Guid?> OwnerAsync(JiraConnectionRow connection, CancellationToken ct) =>
        tx.ReadAsync(async db => await db.JiraConnectionCreatorAsync(connection.WorkspaceId, connection.Id, ct)
            ?? await db.JiraProjectCreatorAsync(connection.WorkspaceId, ct));

    private static IReadOnlyDictionary<string, string?> Described(JiraIssue issue, List<JiraAttachment> attachments)
    {
        if (issue.DescriptionAdf is not { } adf) return issue.Fields;
        var byName = attachments.Where(a => a.FileId is not null).GroupBy(a => a.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().FileId!.Value, StringComparer.Ordinal);
        if (byName.Count == 0) return issue.Fields;
        var fields = new Dictionary<string, string?>(issue.Fields, StringComparer.Ordinal)
        {
            [JiraField.Description] = JiraValues.Description(JiraAdf.ToMarkdown(adf,
                (_, alt) => alt is not null && byName.TryGetValue(SafeName(alt), out var file) ? $"/files/{file}" : null)),
        };
        return fields;
    }

    private static string SafeName(string name)
    {
        var safe = name.Replace('/', '_').Replace('\\', '_').Replace('\0', '_').Trim();
        return safe.Length == 0 ? "attachment" : safe.Length > 255 ? safe[..255] : safe;
    }
}

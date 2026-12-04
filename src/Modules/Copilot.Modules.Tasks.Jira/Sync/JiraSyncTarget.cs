using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Journal;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraSyncTarget(IWriteSession db) : ITaskSyncTarget
{
    public async ValueTask EnqueueAsync(TaskItemChange change, string source, CancellationToken ct)
    {
        if (source == TaskSources.Jira) return;
        string[] fields = [.. change.Fields.Select(f => JiraField.OfItemField(f.Field)).OfType<string>().Distinct(StringComparer.Ordinal)];
        if (fields.Length == 0 && !change.Created && change.Fields.All(f => f.Field != "project_id")) return;
        await db.EnqueueOutboxAsync(Ids.New(), change.WorkspaceId, change.ItemId, change.ProjectId, fields, change.At, ct);
    }

    public async ValueTask JournalAsync(TaskJournalChange change, string source, CancellationToken ct)
    {
        if (source == TaskSources.Jira) return;
        if (change.Kind is TaskJournal.CommentUpdate or TaskJournal.CommentDelete)
            await db.CommentOutboxAsync(Ids.New(), change.WorkspaceId, change.ItemId, change.Kind, change.EntryId, change.At, ct);
        else
            await db.EnqueueOutboxAsync(Ids.New(), change.WorkspaceId, change.ItemId, change.ProjectId, [], change.At, ct);
    }
}

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed class ProjectKnowledgeSteps(IServiceScopeFactory scopes, IClock clock, ILogger<ProjectKnowledgeSteps> log)
{
    public const string ConnectorName = "tasks-project";
    private const int ItemsPerRound = 50;
    private const int ReleasesPerRound = 30;
    private static readonly TimeSpan MissingPause = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan BusyPause = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<Guid, ProjectKnowledgeMark> marks = new();
    private readonly ConcurrentDictionary<Guid, Guid> connectors = new();
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> paused = new();

    public async Task<bool> RunNextAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var projects = await ReadAsync(async db =>
        {
            Guid[] ids = [.. (await db.ProjectKnowledgeWorkspacesAsync(ct)).Select(w => w.WorkspaceId)];
            return ids.Length == 0 ? new List<ProjectKnowledgeProjectRow>() : await db.ProjectKnowledgeProjectsAsync(ids, ct);
        });
        var progressed = false;
        foreach (var project in projects)
            if (!paused.TryGetValue(project.Id, out var until) || until <= now)
                progressed |= await PushProjectAsync(project, ct);
        return progressed;
    }

    private async Task<bool> PushProjectAsync(ProjectKnowledgeProjectRow project, CancellationToken ct)
    {
        try
        {
            if (await ConnectorAsync(project, ct) is not { } connector)
            {
                Pause(project.Id, MissingPause);
                return false;
            }
            var readme = await PushReadmeAsync(project, connector, ct);
            var items = await PushItemsAsync(project, connector, ct);
            var releases = await PushReleasesAsync(project, connector, ct);
            return readme || items || releases;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "tasks project knowledge: pushing project {Project} of workspace {Workspace} into Knowledge failed", project.Id, project.WorkspaceId);
            connectors.TryRemove(project.WorkspaceId, out _);
            Pause(project.Id, e is ConflictException ? BusyPause : MissingPause);
            return false;
        }
    }

    private async Task<bool> PushReadmeAsync(ProjectKnowledgeProjectRow project, Guid connector, CancellationToken ct)
    {
        if (project.UpdatedAt <= Mark(project.Id).Readme) return false;
        if (project.Readme.Trim().Length == 0 && project.ShortDescription.Trim().Length == 0)
            await DeleteAsync(project.WorkspaceId, connector, ProjectKnowledgeDocument.ReadmeId, ct);
        else
            await UpsertAsync(project.WorkspaceId, connector, ProjectKnowledgeDocument.ReadmeId, $"{project.Key}-readme.md", ProjectKnowledgeDocument.Readme(project), ct);
        marks[project.Id] = Mark(project.Id) with { Readme = project.UpdatedAt };
        return true;
    }

    private async Task<bool> PushItemsAsync(ProjectKnowledgeProjectRow project, Guid connector, CancellationToken ct)
    {
        var mark = Mark(project.Id);
        var (items, comments) = await ReadAsync(async db =>
        {
            var items = await db.ProjectKnowledgeItemsAsync(project.WorkspaceId, project.Id, mark.ItemAt, mark.ItemId, ItemsPerRound, ct);
            Guid[] live = [.. items.Where(i => !i.Deleted).Select(i => i.Id)];
            var comments = live.Length == 0 ? new List<ProjectKnowledgeCommentRow>() : await db.ProjectKnowledgeCommentsAsync(project.WorkspaceId, live, ct);
            return (items, comments.ToLookup(c => c.ItemId));
        });
        foreach (var item in items)
        {
            var id = ProjectKnowledgeDocument.ItemId(item.Id);
            if (item.Deleted) await DeleteAsync(project.WorkspaceId, connector, id, ct);
            else await UpsertAsync(project.WorkspaceId, connector, id, $"{item.Key}.md", ProjectKnowledgeDocument.Item(project.Key, item, comments[item.Id]), ct);
            marks[project.Id] = Mark(project.Id) with { ItemAt = item.Stamp, ItemId = item.Id };
        }
        return items.Count > 0;
    }

    private async Task<bool> PushReleasesAsync(ProjectKnowledgeProjectRow project, Guid connector, CancellationToken ct)
    {
        var mark = Mark(project.Id);
        var documents = await ReadAsync(db => db.ProjectKnowledgeReleasesAsync(project.WorkspaceId, project.Id, mark.ReleaseAt, mark.ReleaseId, ReleasesPerRound, ct));
        foreach (var d in documents)
        {
            await UpsertAsync(project.WorkspaceId, connector, ProjectKnowledgeDocument.ReleaseId(d.ReleaseId, d.Kind), ProjectKnowledgeDocument.ReleaseFileName(d.Version, d.Kind),
                ProjectKnowledgeDocument.Release(project.Key, d), ct);
            marks[project.Id] = Mark(project.Id) with { ReleaseAt = d.PublishedAt ?? DateTimeOffset.UnixEpoch, ReleaseId = d.Id };
        }
        return documents.Count > 0;
    }

    private async Task<Guid?> ConnectorAsync(ProjectKnowledgeProjectRow project, CancellationToken ct)
    {
        if (connectors.TryGetValue(project.WorkspaceId, out var cached)) return cached;
        var existing = (await SendAsync(null, m => m.Query(new ListConnectorsQuery(project.WorkspaceId), ct)))
            .FirstOrDefault(c => c is { Kind: ConnectorKinds.Push, Scope: ConnectorScopes.Workspace }
                && string.Equals(c.Name.Trim(), ConnectorName, StringComparison.OrdinalIgnoreCase));
        if (existing is { Enabled: false }) return null;
        var id = existing?.Id ?? (await SendAsync(project.CreatedBy, m => m.Send(new SaveConnectorCommand(project.WorkspaceId,
            new ConnectorDraft(null, ConnectorName, ConnectorKinds.Push, ConnectorScopes.Workspace, new Dictionary<string, string>(), "", "", "UTC", true, false, 0)), ct))).Id;
        connectors[project.WorkspaceId] = id;
        return id;
    }

    private async Task UpsertAsync(Guid workspaceId, Guid connector, string externalId, string fileName, string text, CancellationToken ct)
    {
        var content = Encoding.UTF8.GetBytes(text);
        var version = Convert.ToHexStringLower(SHA256.HashData(content));
        await SendAsync(null, m => m.Send(new UpsertDocumentCommand(workspaceId, connector, externalId, version, fileName, "text/markdown", content), ct));
    }

    private Task<bool> DeleteAsync(Guid workspaceId, Guid connector, string externalId, CancellationToken ct) =>
        SendAsync(null, m => m.Send(new DeleteDocumentCommand(workspaceId, connector, externalId), ct));

    private ProjectKnowledgeMark Mark(Guid projectId) => marks.GetValueOrDefault(projectId, ProjectKnowledgeMark.Start);

    private void Pause(Guid projectId, TimeSpan span) => paused[projectId] = clock.UtcNow + span;

    private async Task<T> SendAsync<T>(Guid? asUser, Func<IMediator, ValueTask<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        var user = scope.ServiceProvider.GetRequiredService<CurrentUser>();
        if (asUser is { } id) user.SignIn(id, false, null);
        user.AsSystem();
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }
}

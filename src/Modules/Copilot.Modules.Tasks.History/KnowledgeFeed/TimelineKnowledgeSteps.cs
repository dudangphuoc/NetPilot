using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed class TimelineKnowledgeSteps(IServiceScopeFactory scopes, IClock clock, ILogger<TimelineKnowledgeSteps> log)
{
    public const string ConnectorName = "tasks-history";
    public const int MaxEntries = 50_000;
    private const int GroupsPerRound = 20;
    private static readonly TimeSpan MissingPause = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan BusyPause = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<Guid, DateTimeOffset> paused = new();

    public async Task<bool> RunNextAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var enabled = await EnabledWorkspacesAsync(ct);
        Guid[] ids = [.. enabled.Where(id => !paused.TryGetValue(id, out var until) || until <= now)];
        if (ids.Length == 0) return false;
        var groups = await ReadAsync(db => db.ListKnowledgePendingAsync(ids, GroupsPerRound, ct));
        foreach (var workspace in groups.GroupBy(g => g.WorkspaceId))
            await PushWorkspaceAsync(workspace.Key, [.. workspace], ct);
        return groups.Count > 0;
    }

    private async Task PushWorkspaceAsync(Guid workspaceId, List<KnowledgePendingRow> groups, CancellationToken ct)
    {
        try
        {
            if (await FindConnectorAsync(workspaceId, ct) is not { } connectorId)
            {
                log.LogWarning("tasks history: workspace {Workspace} has no enabled workspace push connector named {Name}; the timeline is not pushed into Knowledge",
                    workspaceId, ConnectorName);
                Pause(workspaceId, MissingPause);
                return;
            }
            foreach (var group in groups) await PushMonthAsync(workspaceId, connectorId, group, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "tasks history: pushing the timeline of workspace {Workspace} into Knowledge failed", workspaceId);
            Pause(workspaceId, e is ConflictException ? BusyPause : MissingPause);
        }
    }

    private async Task<Guid?> FindConnectorAsync(Guid workspaceId, CancellationToken ct)
    {
        var connectors = await SendAsync(m => m.Query(new ListConnectorsQuery(workspaceId), ct));
        return connectors.FirstOrDefault(c => c is { Kind: ConnectorKinds.Push, Scope: ConnectorScopes.Workspace, Enabled: true }
            && string.Equals(c.Name.Trim(), ConnectorName, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    private async Task PushMonthAsync(Guid workspaceId, Guid connectorId, KnowledgePendingRow group, CancellationToken ct)
    {
        var from = group.Month.ToUniversalTime();
        var (rows, scope, people) = await ReadAsync(async db =>
        {
            var rows = await db.ListKnowledgeMonthAsync(workspaceId, group.ProjectId, from, from.AddMonths(1), MaxEntries, ct);
            var scope = group.ProjectId is { } p ? await db.GetHistoryProjectKeyAsync(workspaceId, p, ct) ?? p.ToString("N") : TimelineDocument.WorkspaceScope;
            Guid[] authors = [.. rows.Select(r => r.AuthorPersonId).OfType<Guid>().Distinct()];
            var people = await db.ListHistoryPeopleAsync(workspaceId, authors, ct);
            return (rows, scope, people.ToDictionary(x => x.Id, x => x.DisplayName));
        });
        if (rows.Count == 0) return;
        var content = Encoding.UTF8.GetBytes(TimelineDocument.Render(scope, from, rows, people));
        var version = Convert.ToHexStringLower(SHA256.HashData(content));
        await SendAsync(m => m.Send(new UpsertDocumentCommand(workspaceId, connectorId, TimelineDocument.ExternalId(scope, from), version,
            TimelineDocument.FileName(scope, from), "text/markdown", content), ct));
        await WriteAsync(db => db.MarkKnowledgePushedAsync(workspaceId, [.. rows.Select(r => r.Id)], [.. rows.Select(r => r.Revision)], ct));
    }

    private void Pause(Guid workspaceId, TimeSpan span) => paused[workspaceId] = clock.UtcNow + span;

    private async Task<T> SendAsync<T>(Func<IMediator, ValueTask<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().AsSystem();
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private async Task<Guid[]> EnabledWorkspacesAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TaskPolicies>().ListEnabledWorkspacesAsync(TaskFeatures.History, ct);
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }

    private async Task WriteAsync(Func<IWriteSession, Task> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        await body(scope.ServiceProvider.GetRequiredService<IWriteSession>());
    }
}

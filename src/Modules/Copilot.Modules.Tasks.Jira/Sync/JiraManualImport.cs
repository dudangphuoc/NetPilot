using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraManualImport(JiraTransactions tx, JiraClientFactory clients, JiraRunner runner, IClock clock, ILogger<JiraManualImport> log)
{
    private const int PageSize = 50;

    public async Task<JiraSyncRunRow> ImportAsync(JiraConnectionRow connection, string jql, CancellationToken ct)
    {
        if (connection.SyncScope == JiraSyncScopes.Selected)
            throw new PreconditionException("TASKS_JIRA_SCOPE_SELECTED",
                "This project syncs only the Jira issues pulled by key; switch it to sync the whole Jira project before importing");
        var (ws, runId) = (connection.WorkspaceId, Ids.New());
        await Write(db => db.StartImportRunAsync(runId, ws, connection.Id, clock.UtcNow, CancellationToken.None));
        var tally = new JiraTally();
        string? fatal = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(clients.Options.RunTimeout);
        try
        {
            await PagesAsync(connection, jql, tally, deadline.Token);
        }
        catch (Exception e)
        {
            fatal = ct.IsCancellationRequested ? "TASKS_JIRA_INTERRUPTED: the caller went away"
                : deadline.IsCancellationRequested ? "TASKS_JIRA_LIMIT: the import took too long; run it again for the rest" : JiraTally.Describe(e);
            log.LogWarning(e, "jira manual import of connection {Connection} run {Run} failed", connection.Id, runId);
        }
        var status = fatal is null ? tally.Status : "failed";
        await Write(db => db.FinishImportRunAsync(ws, runId, status, tally.Created, tally.Updated, tally.Unchanged, tally.Failed, tally.Error(fatal), clock.UtcNow,
            CancellationToken.None));
        return await tx.ReadAsync(db => db.GetRunAsync(ws, runId, CancellationToken.None))
            ?? throw new NotFoundException("TASKS_JIRA_RUN_NOT_FOUND", "The run disappeared");
    }

    private async Task PagesAsync(JiraConnectionRow connection, string jql, JiraTally tally, CancellationToken ct)
    {
        var client = clients.Open(connection);
        var fields = JiraField.RequestedWith(connection.StoryPointField);
        var (count, token) = (0, (string?)null);
        do
        {
            var page = await client.SearchAsync(JiraQuery.Since(jql, null, TimeZoneInfo.Utc), token, fields, PageSize, ct);
            foreach (var raw in page.Issues)
            {
                await runner.ApplyAsync(client, connection, raw, false, tally, ct);
                if (++count < clients.Options.MaxIssuesPerRun) continue;
                tally.Note = $"TASKS_JIRA_LIMIT: read {count} issues; narrow the JQL or run it again for the rest";
                return;
            }
            token = page.NextPageToken;
        }
        while (token is not null);
    }

    private Task Write(Func<IWriteSession, Task> body) =>
        tx.WriteAsync(async sp => { await body(sp.GetRequiredService<IWriteSession>()); return 0; }, CancellationToken.None);
}

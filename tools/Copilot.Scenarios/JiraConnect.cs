using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Scenarios;

public static class JiraConnect
{
    public const string DefaultWebhookSecret = "scenario-jira-global-secret-0123456789";

    public static async Task<Guid> SaveAsync(RunsFixture f, Guid projectAdmin, JiraConnectionSetup c)
    {
        var global = await SaveGlobalAsync(f, projectAdmin, c);
        return await f.As(projectAdmin, m => m.Send(new SetProjectJiraCommand(c.ProjectId, global, c.JiraProjectKey, c.Jql, c.StoryPointField, c.IssueType,
            c.Cron, c.Timezone, c.Enabled, JiraSyncScopes.All)).AsTask());
    }

    public static async Task<Guid> SaveGlobalAsync(RunsFixture f, Guid admin, JiraConnectionSetup c)
    {
        var name = $"{c.Name} {c.ProjectId.ToString("N")[^8..]}";
        var current = (await f.As(f.Gina, m => m.Query(new GetProjectJiraQuery(c.ProjectId)).AsTask(), instanceAdmin: true)).GlobalConnectionId
            ?? (await f.As(f.Gina, m => m.Query(new ListGlobalJiraConnectionsQuery()).AsTask(), instanceAdmin: true)).FirstOrDefault(g => g.Name == name)?.Id;
        return await f.As(admin, m => m.Send(new SaveGlobalJiraConnectionCommand(current, name, c.BaseUrl, c.AuthEmail, c.ApiToken,
            c.WebhookSecret ?? (current is null ? DefaultWebhookSecret : null))).AsTask(), instanceAdmin: true);
    }

    public static async Task<string> TestAsync(RunsFixture f, Guid projectId)
    {
        var global = (await f.As(f.Gina, m => m.Query(new GetProjectJiraQuery(projectId)).AsTask(), instanceAdmin: true)).GlobalConnectionId
            ?? throw new InvalidOperationException("project has no Jira connection");
        return await f.As(f.Gina, m => m.Query(new TestGlobalJiraConnectionQuery(global)).AsTask(), instanceAdmin: true);
    }

    public static async Task CleanupAsync(RunsFixture f, Guid projectId, Guid workspace)
    {
        var global = (await f.As(f.Gina, m => m.Query(new GetProjectJiraQuery(projectId)).AsTask(), instanceAdmin: true)).GlobalConnectionId;
        await IntegrationsCleanup.JiraAsync(f.Connection, [workspace], global is { } g ? [g] : []);
    }
}

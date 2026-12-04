using System.Text;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Modules.Tasks.Items;
using Copilot.Security;
using Npgsql;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksGitHubPollScenarios
{
    private const string Token = FakeGitHub.PatPrefix + "paula";
    private const string Sha80 = "80ce000000000000000000000000000000000080";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var s = new TasksGitHubModeState();
        yield return new("tasks_github_poll_connection_without_webhook_secret_saves", () => SaveWithoutSecret(f, s));
        yield return new("tasks_github_poll_picks_up_new_pr_and_links_it", () => PollLinks(f, s));
    }

    private static async Task<string?> SaveWithoutSecret(RunsFixture f, TasksGitHubModeState s)
    {
        await SeedWorkspaceAsync(f, s.Workspace);
        var badPoll = await Throws<ValidationException>(() => GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token(Token, "") with { PollMinutes = 61 }));
        var shortHook = await Throws<ValidationException>(() => GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token(Token, "short")));
        s.Global = await GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token(Token, "") with { PollMinutes = 5 });
        var view = await GitHubConnect.ViewAsync(f, f.Gina, s.Global, instanceAdmin: true);
        var body = Encoding.UTF8.GetBytes("{}");
        var hook = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveGlobalGitHubWebhookCommand("pull_request", "poll-1",
            WebhookSignature.Sign("", body), body, s.Global)).AsTask()));
        return Expect(badPoll?.Metadata.ContainsKey("poll_minutes") == true, "poll every 61 minutes accepted")
            ?? Expect(shortHook?.Metadata.ContainsKey("webhook_secret") == true, "a 5-character webhook secret accepted")
            ?? Expect(view is { Kind: "token", TokenLogin: "paula", WebhookSecretSaved: false, PollMinutes: 5 }, $"saved without secret: {view}")
            ?? Expect(hook is not null, "a webhook reached a connection without a secret");
    }

    private static async Task<string?> PollLinks(RunsFixture f, TasksGitHubModeState s)
    {
        var repo = await f.As(f.Gina, m => m.Send(new SaveTaskGitHubRepoCommand(s.Workspace, 0, FakeGitHub.Owner, FakeGitHub.Repo)).AsTask());
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, "Polling", "", null, null, null, null, null, null, null, null, []))
            .AsTask());
        var member = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SyncGlobalGitHubConnectionCommand(s.Global)).AsTask()));
        await PollNowAsync(f, s.Global);
        f.GitHub.AddPull(80, $"{item.Key}: found by polling", "feat/poll", Sha80);
        var due = await PollNowAsync(f, s.Global);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(s.Workspace, item.Id)).AsTask());
        while (!prs.Any(p => p.Number == 80) && watch.Elapsed < TimeSpan.FromSeconds(90))
        {
            await PollNowAsync(f, s.Global);
            prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(s.Workspace, item.Id)).AsTask());
        }
        await PollNowAsync(f, s.Global);
        var before = f.GitHub.NotModified;
        while (f.GitHub.NotModified == before && watch.Elapsed < TimeSpan.FromSeconds(180)) await PollNowAsync(f, s.Global);
        var view = await GitHubConnect.ViewAsync(f, f.Gina, s.Global, instanceAdmin: true);
        var now = f.Get<IClock>().UtcNow;
        return Expect(member?.Reason == "TASKS_INTEGRATIONS_ADMIN", $"member synced the connection: {member?.Reason ?? "allowed"}")
            ?? Expect(due == 1 && repo.Id != Guid.Empty, $"sync now made {due} repos due")
            ?? Expect(prs.Any(p => p is { Number: 80, LinkedBy: "auto", State: "open" }), $"polled PRs: {string.Join(";", prs.Select(p => $"#{p.Number} {p.LinkedBy}"))}")
            ?? Expect(f.GitHub.NotModified > before, "unchanged pulls were fetched again without If-None-Match")
            ?? Expect(view.LastSyncedAt is { } last && last <= now && view.NextSyncAt is { } next && next > now.AddMinutes(4),
                $"last {view.LastSyncedAt:O}, next {view.NextSyncAt:O}");
    }

    private static async Task<int> PollNowAsync(RunsFixture f, Guid global)
    {
        var steps = f.Get<GitHubWorkerSteps>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            var due = await f.As(f.Gina, m => m.Send(new SyncGlobalGitHubConnectionCommand(global)).AsTask(), instanceAdmin: true);
            var synced = false;
            while (await steps.SyncNextRepoAsync(CancellationToken.None)) synced = true;
            if (synced || watch.Elapsed > TimeSpan.FromSeconds(90)) return due;
            await Task.Delay(500);
        }
    }

    private static async Task SeedWorkspaceAsync(RunsFixture f, Guid workspace)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'runs-ws-github-poll', 'Poll', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @gina, 'admin', now()), (@ws, @frank, 'member', now());
            """, conn);
        foreach (var (name, id) in new[] { ("ws", workspace), ("gina", f.Gina), ("frank", f.Frank) }) cmd.Parameters.AddWithValue(name, id);
        await cmd.ExecuteNonQueryAsync();
    }
}

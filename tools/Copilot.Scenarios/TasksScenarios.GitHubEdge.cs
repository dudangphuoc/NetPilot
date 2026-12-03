using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Merge;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksGitHubEdgeScenarios
{
    private const string OtherSha = "5eed000000000000000000000000000000000060";
    private const string FailSha = "5eed000000000000000000000000000000000061";
    private const string RaceSha = "5eed000000000000000000000000000000000062";
    private const string ChecksSha = "5eed000000000000000000000000000000000063";

    public static IEnumerable<Scenario> All(RunsFixture f, TasksGitHubState s)
    {
        yield return new("tasks_github_edge_other_login_merge_not_site", () => OtherLogin(f, s));
        yield return new("tasks_github_edge_merge_5xx_keeps_intent", () => Unconfirmed(f, s));
        yield return new("tasks_github_edge_webhook_first_keeps_merge_sha", () => WebhookFirst(f, s));
        yield return new("tasks_github_edge_checks_at_taken_before_read", () => ChecksBeforeRead(f, s));
    }

    private static async Task<string?> OtherLogin(RunsFixture f, TasksGitHubState s)
    {
        var pr = await OpenPullAsync(f, 60, $"{s.ItemKey}: other login", OtherSha);
        await f.InScope(f.Gina, async sp =>
        {
            var now = sp.GetRequiredService<IClock>().UtcNow;
            return await sp.GetRequiredService<IWriteSession>().InsertMergeIntentAsync(Guid.CreateVersion7(), f.Workspace, pr, "squash", OtherSha, f.Gina, "gina-gh",
                now, now - MergeTaskPrCommandHandler.IntentLifetime, CancellationToken.None);
        });
        f.GitHub.MergeOnGitHub(60, "bob-gh");
        await DeliverPullAsync(f, 60, "closed", "d-other-login-closed");
        var done = await PrAsync(f, 60);
        return Expect(done is { State: "merged", MergeVia: "github", MergeMethod: null, MergedByLogin: "bob-gh" },
            $"merge by another login over a site intent: {done.State} {done.MergeVia} {done.MergeMethod} {done.MergedByLogin}");
    }

    private static async Task<string?> Unconfirmed(RunsFixture f, TasksGitHubState s)
    {
        var pr = await OpenPullAsync(f, 61, $"{s.ItemKey}: 5xx", FailSha);
        f.GitHub.MergeFailures = 1;
        var failed = await Throws<UnavailableException>(() => MergeAsync(f, pr, FailSha));
        var again = await Throws<ConflictException>(() => MergeAsync(f, pr, FailSha));
        var pending = await ScalarAsync(f, $"SELECT pending::text FROM tasks_github.merges WHERE pr_id = '{pr}'");
        return Expect(failed?.Reason == "TASKS_GITHUB_MERGE_UNCONFIRMED", $"5xx merge: {failed?.Reason ?? "merged"}")
            ?? Expect(again?.Reason == "TASKS_GITHUB_MERGE_RUNNING", $"retry right after a 5xx: {again?.Reason ?? "merged"}")
            ?? Expect(pending == "true", $"intent after a 5xx: {pending ?? "dropped"}");
    }

    private static async Task<string?> WebhookFirst(RunsFixture f, TasksGitHubState s)
    {
        var pr = await OpenPullAsync(f, 62, $"{s.ItemKey}: webhook first", RaceSha);
        using var hold = new ManualResetEventSlim();
        f.GitHub.MergeHold = hold;
        var merging = MergeAsync(f, pr, RaceSha);
        for (var i = 0; i < 300 && f.GitHub.Pulls[62].State != "closed"; i++) await Task.Delay(20);
        f.GitHub.MergeHold = null;
        await DeliverPullAsync(f, 62, "closed", "d-webhook-first-closed");
        hold.Set();
        var merged = await merging;
        var done = await PrAsync(f, 62);
        var sha = await ScalarAsync(f, $"SELECT merge_sha FROM tasks_github.merges WHERE pr_id = '{pr}'");
        return Expect(done is { State: "merged", MergeVia: "site", MergeMethod: "squash", MergedByLogin: "gina-gh" },
                $"webhook before the merge reply: {done.State} {done.MergeVia} {done.MergeMethod} {done.MergedByLogin}")
            ?? Expect(merged.MergeSha == "merge-62" && sha == "merge-62", $"merge sha: reply {merged.MergeSha}, stored {sha ?? "NULL"}");
    }

    private static async Task<string?> ChecksBeforeRead(RunsFixture f, TasksGitHubState s)
    {
        var pr = await OpenPullAsync(f, 63, $"{s.ItemKey}: checks during sync", ChecksSha);
        using var release = new ManualResetEventSlim();
        (f.GitHub.ChecksHoldSha, f.GitHub.ChecksHold) = (ChecksSha, release);
        var sync = f.InScope(f.Gina, sp => sp.GetRequiredService<RepoSync>().SyncAsync(f.Workspace, s.RepoId, CancellationToken.None));
        f.GitHub.ChecksAsked.Wait(TimeSpan.FromSeconds(30));
        await Task.Delay(20);
        var during = f.Get<IClock>().UtcNow;
        await Task.Delay(20);
        (f.GitHub.ChecksHoldSha, f.GitHub.ChecksHold) = (null, null);
        release.Set();
        await sync;
        var read = (await PrAsync(f, 63)).Checks;
        await SuiteAsync(f, "d-suite-during-sync", ChecksSha, "failure", during.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture));
        var after = (await PrAsync(f, 63)).Checks;
        return Expect(read == "success", $"checks read by the sync: {read}")
            ?? Expect(after == "failure", $"check_suite finished while the sync was reading was dropped as stale: {after} (pr {pr})");
    }

    private static Task<TaskPrMerged> MergeAsync(RunsFixture f, Guid pr, string sha) =>
        f.As(f.Gina, m => m.Send(new MergeTaskPrCommand(f.Workspace, pr, "squash", sha)).AsTask(), instanceAdmin: true);

    private static async Task<TaskPrRow> PrAsync(RunsFixture f, int number) =>
        (await f.As(f.Frank, m => m.Query(new ListWorkspaceTaskPrsQuery(f.Workspace, "", 500)).AsTask())).Single(p => p.Number == number);

    private static async Task<Guid> OpenPullAsync(RunsFixture f, int number, string title, string sha)
    {
        f.GitHub.AddPull(number, title, $"feat/edge-{number}", sha);
        await DeliverPullAsync(f, number, "opened", $"d-edge-open-{number}");
        return (await PrAsync(f, number)).Id;
    }

    private static async Task DeliverPullAsync(RunsFixture f, int number, string action, string delivery)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = action;
        payload["pull_request"] = f.GitHub.PullJson(number);
        await DeliverAsync(f, "pull_request", delivery, payload);
    }

    private static async Task SuiteAsync(RunsFixture f, string delivery, string sha, string conclusion, string updatedAt)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = "completed";
        payload["check_suite"] = new JsonObject { ["head_sha"] = sha, ["status"] = "completed", ["conclusion"] = conclusion, ["updated_at"] = updatedAt };
        await DeliverAsync(f, "check_suite", delivery, payload);
    }

    private static async Task DeliverAsync(RunsFixture f, string @event, string delivery, JsonObject payload)
    {
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        await Deliver(f, @event, delivery, WebhookSignature.Sign(WebhookSecret, body), body);
        while (await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None)) { }
    }

    private static async Task<string?> ScalarAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        return await cmd.ExecuteScalarAsync() as string;
    }
}

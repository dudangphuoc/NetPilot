using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Merge;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksGitHubFixScenarios
{
    private const string ReplaySha = "5eed000000000000000000000000000000000050";
    private const string IntentSha = "5eed000000000000000000000000000000000051";

    public static IEnumerable<Scenario> All(RunsFixture f, TasksGitHubState s)
    {
        yield return new("tasks_github_fix_installations_listed_repo_outside_refused", () => Installations(f));
        yield return new("tasks_github_fix_check_suite_replay_ignored", () => ChecksReplay(f, s));
        yield return new("tasks_github_fix_merge_intent_blocks_and_webhook_keeps_site", () => MergeIntent(f, s));
        yield return new("tasks_github_fix_pr_get_untrusted_files_truncated", () => PrGet(f, s));
        yield return new("tasks_github_fix_login_poll_other_user_not_found", () => LoginPoll(f));
    }

    private static async Task<string?> Installations(RunsFixture f)
    {
        var list = await f.As(f.Gina, m => m.Query(new ListTaskGitHubInstallationsQuery(f.Workspace)).AsTask());
        var member = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskGitHubInstallationsQuery(f.Workspace)).AsTask()));
        var outside = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Send(new SaveTaskGitHubRepoCommand(f.Workspace, FakeGitHub.Installation,
            FakeGitHub.PublicOwner, FakeGitHub.PublicRepo)).AsTask()));
        var repos = await f.As(f.Gina, m => m.Query(new ListTaskGitHubReposQuery(f.Workspace)).AsTask());
        return Expect(list is [{ Id: FakeGitHub.Installation, Account: FakeGitHub.Owner }], $"installations: {string.Join(";", list.Select(i => $"{i.Id} {i.Account}"))}")
            ?? Expect(member?.Reason == "IAM_PERMISSION_DENIED", $"member listed installations: {member?.Reason ?? "allowed"}")
            ?? Expect(outside?.Reason == "TASKS_GITHUB_REPO_NOT_IN_INSTALLATION", $"public repo outside the installation: {outside?.Reason ?? "bound"}")
            ?? Expect(repos.All(r => r.Owner == FakeGitHub.Owner), $"repos: {string.Join(";", repos.Select(r => $"{r.Owner}/{r.Name}"))}");
    }

    private static async Task<string?> ChecksReplay(RunsFixture f, TasksGitHubState s)
    {
        await OpenPullAsync(f, 50, $"{s.ItemKey}: replay guard", ReplaySha);
        await SuiteAsync(f, "d-suite-new", ReplaySha, "failure", "2026-12-03T10:00:02Z");
        await SuiteAsync(f, "d-suite-replayed-old", ReplaySha, "success", "2026-12-03T10:00:01Z");
        var afterReplay = await ChecksAsync(f, s, 50);
        await SuiteAsync(f, "d-suite-newer", ReplaySha, "success", "2026-12-03T10:00:03Z");
        var afterNewer = await ChecksAsync(f, s, 50);
        return Expect(afterReplay == "failure", $"older check_suite replayed over a newer one: {afterReplay}")
            ?? Expect(afterNewer == "success", $"newer check_suite ignored: {afterNewer}");
    }

    private static async Task<string?> MergeIntent(RunsFixture f, TasksGitHubState s)
    {
        var pr = await OpenPullAsync(f, 51, $"{s.ItemKey}: intent", IntentSha);
        await f.InScope(f.Gina, async sp =>
        {
            var now = sp.GetRequiredService<IClock>().UtcNow;
            return await sp.GetRequiredService<IWriteSession>().InsertMergeIntentAsync(Guid.CreateVersion7(), f.Workspace, pr, "squash", IntentSha, f.Gina, "gina-gh",
                now, now - MergeTaskPrCommandHandler.IntentLifetime, CancellationToken.None);
        });
        var running = await Throws<ConflictException>(() => f.As(f.Gina, m => m.Send(new MergeTaskPrCommand(f.Workspace, pr, "merge", IntentSha)).AsTask(),
            instanceAdmin: true));
        var pending = (await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, s.ItemId)).AsTask())).Single(p => p.Number == 51);
        f.GitHub.MergeOnGitHub(51, "gina-gh");
        await DeliverPullAsync(f, 51, "closed", "d-intent-closed");
        var done = (await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, s.ItemId)).AsTask())).Single(p => p.Number == 51);
        return Expect(running?.Reason == "TASKS_GITHUB_MERGE_RUNNING", $"second merge while one runs: {running?.Reason ?? "merged"}")
            ?? Expect(pending is { State: "open", MergeVia: null }, $"pending intent visible: {pending.State} {pending.MergeVia}")
            ?? Expect(done is { State: "merged", MergeVia: "site", MergeMethod: "squash", MergedByLogin: "gina-gh" },
                $"webhook after an unfinished site merge: {done.State} {done.MergeVia} {done.MergeMethod} {done.MergedByLogin}");
    }

    private static async Task<string?> PrGet(RunsFixture f, TasksGitHubState s)
    {
        var runId = Guid.CreateVersion7().ToString();
        await f.Get<IRunStore>().SaveAsync(new RunCheckpoint
        {
            RunId = runId, ThreadId = "mcp:" + runId, Agent = "mcp:claude-code", UserId = f.Frank.ToString(), WorkspaceId = f.Workspace.ToString(),
            Status = RunStatus.Completed, Seq = 1,
        }, CancellationToken.None);
        f.GitHub.Pulls[1].Files = 650;
        var tool = f.Get<IEnumerable<AITool>>().OfType<AIFunction>().Single(t => t.Name == "pr_get");
        var json = await Call(tool, new ProviderScope(f.Workspace, f.Frank, runId), ("prId", s.PrId.ToString()));
        f.GitHub.Pulls[1].Files = 1;
        var root = json.StartsWith('{') ? JsonNode.Parse(json) : null;
        var untrusted = root?["untrusted"];
        return Expect(untrusted?["trust"]?.GetValue<string>() == "untrusted" && root?["body"] is null && root?["diff"] is null, $"pr_get not labelled: {json}")
            ?? Expect(untrusted?["content"]?["diff"]?.GetValue<string>().Contains("diff --git", StringComparison.Ordinal) == true, "diff missing under untrusted.content")
            ?? Expect(root?["files_truncated"]?.GetValue<bool>() == true && untrusted?["content"]?["files"]?.AsArray().Count == 500,
                $"files: truncated {root?["files_truncated"]}, count {untrusted?["content"]?["files"]?.AsArray().Count}");
    }

    private static async Task<string?> LoginPoll(RunsFixture f)
    {
        var started = await f.As(f.Gina, m => m.Send(new StartTaskGitHubLoginCommand(f.Workspace)).AsTask());
        var other = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new PollTaskGitHubLoginCommand(started.LoginId)).AsTask()));
        var own = await f.As(f.Gina, m => m.Send(new PollTaskGitHubLoginCommand(started.LoginId)).AsTask());
        return Expect(other?.Reason == "TASKS_GITHUB_LOGIN_NOT_FOUND", $"another user polled the sign-in: {other?.Reason ?? "allowed"}")
            ?? Expect(own.Status == TaskGitHubLoginPolled.Pending, $"owner poll: {own.Status}");
    }

    private static async Task<Guid> OpenPullAsync(RunsFixture f, int number, string title, string sha)
    {
        f.GitHub.AddPull(number, title, $"feat/fix-{number}", sha);
        await DeliverPullAsync(f, number, "opened", $"d-open-{number}");
        var prs = await f.As(f.Frank, m => m.Query(new ListWorkspaceTaskPrsQuery(f.Workspace, "", 500)).AsTask());
        return prs.Single(p => p.Number == number).Id;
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

    private static async Task<string> ChecksAsync(RunsFixture f, TasksGitHubState s, int number) =>
        (await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, s.ItemId)).AsTask())).Single(p => p.Number == number).Checks;
}

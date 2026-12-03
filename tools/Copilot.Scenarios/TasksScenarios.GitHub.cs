using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Merge;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Reviews;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Modules.Tasks.Items;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static class TasksGitHubScenarios
{
    internal const string WebhookSecret = "scenario-webhook-secret-0123456789";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var state = new TasksGitHubState();
        yield return new("tasks_github_setup_links_pr_by_task_key", () => Setup(f, state));
        yield return new("tasks_github_review_tool_saved_as_site_with_client", () => ReviewTool(f, state));
        yield return new("tasks_github_webhook_review_saved_bad_signature_401", () => WebhookReview(f, state));
        yield return new("tasks_github_refreshed_token_kept_when_merge_fails", () => RefreshKept(f, state));
        yield return new("tasks_github_merge_squash_and_guards", () => MergeFlow(f, state));
        yield return new("tasks_github_merge_on_github_recorded", () => MergedOnGitHub(f, state));
        foreach (var fix in TasksGitHubFixScenarios.All(f, state)) yield return fix;
        foreach (var edge in TasksGitHubEdgeScenarios.All(f, state)) yield return edge;
        foreach (var mode in TasksGitHubModeScenarios.All(f)) yield return mode;
        foreach (var p11 in TasksP11W7Scenarios.All(f)) yield return p11;
    }

    private static async Task<string?> Setup(RunsFixture f, TasksGitHubState s)
    {
        var pem = f.GitHub.AppKey.ExportRSAPrivateKeyPem();
        var memberApp = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SaveTaskGitHubProjectAppCommand(f.Workspace, FakeGitHub.AppId,
            FakeGitHub.ClientId, pem, WebhookSecret, null)).AsTask()));
        await f.As(f.Gina, m => m.Send(new SaveTaskGitHubProjectAppCommand(f.Workspace, FakeGitHub.AppId, FakeGitHub.ClientId, pem, WebhookSecret, null)).AsTask());
        var login = await ConnectAsync(f, f.Gina, "gina-gh");
        var memberRepo = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SaveTaskGitHubRepoCommand(f.Workspace, FakeGitHub.Installation,
            FakeGitHub.Owner, FakeGitHub.Repo)).AsTask()));
        var repo = await f.As(f.Gina, m => m.Send(new SaveTaskGitHubRepoCommand(f.Workspace, FakeGitHub.Installation, " acme ", "web")).AsTask());
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Sửa đăng nhập", "", null, null, null, null, null, null, null, null, []))
            .AsTask());
        (s.ItemId, s.ItemKey, s.RepoId, s.HeadSha) = (item.Id, item.Key, repo.Id, "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678");
        f.GitHub.AddPull(1, $"{item.Key}: fix login", "feature/login", s.HeadSha);
        f.GitHub.AddPull(2, "Bump deps", "deps/bump", "ffffffffffffffffffffffffffffffffffffffff");
        var synced = await f.Get<GitHubWorkerSteps>().SyncNextRepoAsync(CancellationToken.None);
        var prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, item.Id)).AsTask());
        var repos = await f.As(f.Frank, m => m.Query(new ListTaskGitHubReposQuery(f.Workspace)).AsTask());
        var status = await f.As(f.Gina, m => m.Query(new GetTaskGitHubProjectAppQuery(f.Workspace)).AsTask());
        s.PrId = prs.FirstOrDefault()?.Id ?? Guid.Empty;
        return Expect(memberApp?.Reason == "IAM_PERMISSION_DENIED", $"member saved the app: {memberApp?.Reason ?? "allowed"}")
            ?? Expect(login == "gina-gh" && status is { Configured: true, PrivateKeySaved: true, WebhookSecretSaved: true, UserLogin: "gina-gh" }, $"login {login}, status {status}")
            ?? Expect(memberRepo?.Reason == "IAM_PERMISSION_DENIED", $"member saved a repo: {memberRepo?.Reason ?? "allowed"}")
            ?? Expect(repo.AllowedMethods.SequenceEqual(["merge", "squash"]) && repo.Owner == "acme", $"repo {repo.Owner}/{repo.Name} {string.Join(",", repo.AllowedMethods)}")
            ?? Expect(synced && prs is [{ Number: 1, LinkedBy: "auto", Checks: "success", Mergeable: true, State: "open" }],
                $"linked: {string.Join(";", prs.Select(p => $"#{p.Number} {p.LinkedBy} {p.Checks} {p.Mergeable}"))}")
            ?? Expect(repos is [{ LastStatus: "succeeded" }], $"repos: {string.Join(";", repos.Select(r => $"{r.LastStatus} {r.LastError}"))}");
    }

    private static async Task<string?> ReviewTool(RunsFixture f, TasksGitHubState s)
    {
        var runId = Guid.CreateVersion7().ToString();
        await f.Get<IRunStore>().SaveAsync(new RunCheckpoint
        {
            RunId = runId, ThreadId = "mcp:" + runId, Agent = "mcp:claude-code", UserId = f.Frank.ToString(), WorkspaceId = f.Workspace.ToString(),
            Status = RunStatus.Completed, Seq = 1,
        }, CancellationToken.None);
        var tools = f.Get<IEnumerable<AITool>>().OfType<AIFunction>().Where(t => t.Name.StartsWith("pr_", StringComparison.Ordinal)).ToDictionary(t => t.Name);
        var scope = new ProviderScope(f.Workspace, f.Frank, runId);
        var list = await Call(tools["pr_list"], scope, ("task", s.ItemKey));
        var get = await Call(tools["pr_get"], scope, ("prId", s.PrId.ToString()));
        var findings = JsonDocument.Parse("""[{"file":"src/a.cs","line":1,"severity":"high","message":"Thiếu kiểm null"}]""").RootElement;
        var submit = await Call(tools["pr_review_submit"], scope, ("prId", s.PrId.ToString()), ("verdict", "changes"), ("markdown", "Cần sửa"),
            ("findings", findings));
        var reviews = await f.As(f.Frank, m => m.Query(new ListTaskPrReviewsQuery(f.Workspace, s.PrId)).AsTask());
        return Expect(tools.Count == 3 && ToolMetadata.IsSideEffect(tools["pr_review_submit"]) && !ToolMetadata.IsSideEffect(tools["pr_get"]),
                $"tools: {string.Join(",", tools.Keys)}")
            ?? Expect(list.Contains(s.PrId.ToString(), StringComparison.Ordinal), $"pr_list: {list}")
            ?? Expect(get.Contains("diff --git", StringComparison.Ordinal) && get.Contains("src/a.cs", StringComparison.Ordinal), $"pr_get: {get}")
            ?? Expect(submit.Contains("claude-code", StringComparison.Ordinal), $"pr_review_submit: {submit}")
            ?? Expect(reviews is [{ Source: "site", Author: "claude-code", Verdict: "changes" } r] && r.AuthorUserId == f.Frank
                && r.Findings.Contains("src/a.cs", StringComparison.Ordinal), $"reviews: {string.Join(";", reviews.Select(r => $"{r.Source} {r.Author} {r.Verdict}"))}");
    }

    private static async Task<string?> WebhookReview(RunsFixture f, TasksGitHubState s)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = "submitted";
        payload["pull_request"] = f.GitHub.PullJson(1);
        payload["review"] = new JsonObject
        {
            ["id"] = 9001, ["user"] = new JsonObject { ["login"] = "octo" }, ["state"] = "approved", ["body"] = "LGTM", ["commit_id"] = s.HeadSha,
            ["submitted_at"] = "2026-12-03T09:00:00Z",
        };
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        var forged = await Throws<UnauthenticatedException>(() => Deliver(f, "pull_request_review", "d-forged", "sha256=" + new string('0', 64), body));
        await Deliver(f, "pull_request_review", "d-review-1", WebhookSignature.Sign(WebhookSecret, body), body);
        await Deliver(f, "pull_request_review", "d-review-1", WebhookSignature.Sign(WebhookSecret, body), body);
        var steps = f.Get<GitHubWorkerSteps>();
        var first = await steps.ApplyNextDeliveryAsync(CancellationToken.None);
        var second = await steps.ApplyNextDeliveryAsync(CancellationToken.None);
        var reviews = await f.As(f.Frank, m => m.Query(new ListTaskPrReviewsQuery(f.Workspace, s.PrId)).AsTask());
        var github = reviews.Where(r => r.Source == "github").ToList();
        return Expect(forged?.Reason == "TASKS_GITHUB_WEBHOOK_SIGNATURE", $"forged webhook: {forged?.Reason ?? "accepted"}")
            ?? Expect(first && !second, $"deliveries applied: {first}, then {second}")
            ?? Expect(github is [{ Author: "octo", Verdict: "approve", GithubReviewId: 9001 }], $"github reviews: {string.Join(";", github.Select(r => $"{r.Author} {r.Verdict}"))}");
    }

    private static async Task<string?> MergeFlow(RunsFixture f, TasksGitHubState s)
    {
        Task<TaskPrMerged> Merge(string method, string sha, bool owner) =>
            f.As(f.Gina, m => m.Send(new MergeTaskPrCommand(f.Workspace, s.PrId, method, sha)).AsTask(), instanceAdmin: owner);
        var admin = await Throws<ForbiddenException>(() => Merge("squash", s.HeadSha, false));
        var rebase = await Throws<ValidationException>(() => Merge("rebase", s.HeadSha, true));
        var stale = await Throws<ConflictException>(() => Merge("squash", "0000000aaaaaaa", true));
        var merged = await Merge("squash", s.HeadSha, true);
        var prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, s.ItemId)).AsTask());
        var fake = f.GitHub.Pulls[1];
        return Expect(admin?.Reason == "IAM_PERMISSION_DENIED", $"admin without tasks.merge: {admin?.Reason ?? "merged"}")
            ?? Expect(rebase?.Metadata.ContainsKey("method") == true, "rebase accepted on a repo that forbids it")
            ?? Expect(stale?.Reason == "TASKS_GITHUB_HEAD_CHANGED", $"stale sha: {stale?.Reason ?? "merged"}")
            ?? Expect(merged is { Method: "squash", MergedBy: "gina-gh", MergeSha: "merge-1" } && fake is { MergeMethod: "squash", MergedBy: "gina-gh" },
                $"merge: {merged}; GitHub saw {fake.MergeMethod} by {fake.MergedBy}")
            ?? Expect(prs is [{ State: "merged", MergeVia: "site", MergeMethod: "squash", MergedByLogin: "gina-gh" }],
                $"stored: {string.Join(";", prs.Select(p => $"{p.State} {p.MergeVia} {p.MergeMethod} {p.MergedByLogin}"))}");
    }

    private static async Task<string?> RefreshKept(RunsFixture f, TasksGitHubState s)
    {
        var pem = f.GitHub.AppKey.ExportRSAPrivateKeyPem();
        await f.As(f.Gina, m => m.Send(new SaveTaskGitHubProjectAppCommand(f.Workspace, FakeGitHub.AppId, FakeGitHub.ClientId, pem, WebhookSecret,
            FakeGitHub.ClientSecret)).AsTask());
        await f.InScope(f.Gina, async sp =>
        {
            var now = sp.GetRequiredService<IClock>().UtcNow;
            var expired = new GitHubUserTokens("ghu_gina-gh", "ghr_gina-gh", now.AddHours(-1), now.AddDays(30));
            await sp.GetRequiredService<UserTokens>().SaveAsync(sp.GetRequiredService<IWriteSession>(), f.Workspace, f.Gina, "gina-gh", expired, CancellationToken.None);
            return true;
        });
        f.GitHub.Pulls[1].Draft = true;
        var draft = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new MergeTaskPrCommand(f.Workspace, s.PrId, "squash", s.HeadSha)).AsTask(),
            instanceAdmin: true));
        f.GitHub.Pulls[1].Draft = false;
        var stored = await f.InScope(f.Gina, async sp =>
        {
            var row = await sp.GetRequiredService<IReadSession>().GetUserTokenAsync(f.Workspace, f.Gina, CancellationToken.None);
            return row is null ? null : GitHubUserTokens.Parse(sp.GetRequiredService<SecretBox>().Open(row.Tokens, row.KeyVersion, f.Gina));
        });
        return Expect(draft?.Reason == "TASKS_GITHUB_PR_DRAFT", $"draft merge: {draft?.Reason ?? "allowed"}")
            ?? Expect(f.GitHub.Refreshes == 1 && stored is { RefreshToken: "ghr_gina-gh_r1" } && stored.ExpiresAt > f.Get<IClock>().UtcNow,
                $"refreshes {f.GitHub.Refreshes}, stored {stored?.RefreshToken} expires {stored?.ExpiresAt:O}");
    }

    private static async Task<string?> MergedOnGitHub(RunsFixture f, TasksGitHubState s)
    {
        f.GitHub.AddPull(3, "Part 2", $"feat/{s.ItemKey.ToLowerInvariant()}-part-2", "c0ffee0000000000000000000000000000000003");
        f.GitHub.MergeOnGitHub(3, "octo");
        var payload = f.GitHub.Envelope();
        payload["action"] = "closed";
        payload["pull_request"] = f.GitHub.PullJson(3);
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        await Deliver(f, "pull_request", "d-merge-3", WebhookSignature.Sign(WebhookSecret, body), body);
        var applied = await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None);
        var prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, s.ItemId)).AsTask());
        var merged = await f.InScope(f.Frank, sp => sp.GetRequiredService<ITaskPrSource>()
            .ListMergedAsync(f.Workspace, DateTimeOffset.UnixEpoch, DateTimeOffset.MaxValue, CancellationToken.None).AsTask());
        return Expect(applied && prs.SingleOrDefault(p => p.Number == 3) is { State: "merged", MergeVia: "github", MergedByLogin: "octo", LinkedBy: "auto" },
                $"PR 3: {string.Join(";", prs.Select(p => $"#{p.Number} {p.State} {p.MergeVia} {p.MergedByLogin}"))}")
            ?? Expect(merged.Count == 2 && merged.Any(p => p is { Number: 1, ChangesRequestedRounds: 1, ReviewRounds: 2 }),
                $"merged PR source: {string.Join(";", merged.Select(p => $"#{p.Number} r{p.ReviewRounds} c{p.ChangesRequestedRounds}"))}");
    }

    public static async Task<(string Repo, int Number)> MergeOnFakeGitHubAsync(RunsFixture f, Guid itemId)
    {
        const int number = 40;
        const string sha = "5eed000000000000000000000000000000000040";
        var item = await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(f.Workspace, itemId)).AsTask());
        f.GitHub.AddPull(number, $"{item.Key}: cross feature", "feat/cross", sha);
        var payload = f.GitHub.Envelope();
        payload["action"] = "opened";
        payload["pull_request"] = f.GitHub.PullJson(number);
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        await Deliver(f, "pull_request", "d-cross-opened", WebhookSignature.Sign(WebhookSecret, body), body);
        await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None);
        var prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(f.Workspace, itemId)).AsTask());
        var pr = prs.Single(p => p.Number == number);
        await f.As(f.Gina, m => m.Send(new MergeTaskPrCommand(f.Workspace, pr.Id, "squash", sha)).AsTask(), instanceAdmin: true);
        return ($"{FakeGitHub.Owner}/{FakeGitHub.Repo}", number);
    }

    internal static async Task<string> ConnectAsync(RunsFixture f, Guid user, string login, Guid? workspace = null)
    {
        var started = await f.As(user, m => m.Send(new StartTaskGitHubLoginCommand(workspace ?? f.Workspace)).AsTask());
        var pending = await f.As(user, m => m.Send(new PollTaskGitHubLoginCommand(started.LoginId)).AsTask());
        if (pending.Status != TaskGitHubLoginPolled.Pending) return "not pending: " + pending.Status;
        f.GitHub.Authorize(started.UserCode, login);
        var done = await f.As(user, m => m.Send(new PollTaskGitHubLoginCommand(started.LoginId)).AsTask());
        return done.Status == TaskGitHubLoginPolled.Connected ? done.Login : "status " + done.Status;
    }

    internal static Task<bool> Deliver(RunsFixture f, string @event, string delivery, string signature, byte[] body, Guid? workspace = null) =>
        f.Anonymous(m => m.Send(new ReceiveGitHubWebhookCommand(@event, delivery, signature, body, workspace ?? f.Workspace, true)).AsTask());

    internal static async Task<string> Call(AIFunction tool, ProviderScope scope, params (string Key, object? Value)[] args)
    {
        var (json, isError) = await ToolInvoker.InvokeAsync(tool, args.ToDictionary(a => a.Key, a => a.Value), scope, 30, CancellationToken.None);
        return isError ? "ERROR " + json : json;
    }

    internal static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    internal static string? Expect(bool condition, string message) => condition ? null : message;
}

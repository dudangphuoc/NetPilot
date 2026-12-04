using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Merge;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Reviews;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Modules.Tasks.Items;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksGitHubModeScenarios
{
    private const string Secret = "w10-token-webhook-secret-0123456789";
    private const string Token = FakeGitHub.PatPrefix + "tina";
    private const string ReadOnly = FakeGitHub.ReadOnlyPat + "rita";
    private const string Sha70 = "70ce000000000000000000000000000000000070";
    private const string Sha71 = "70ce000000000000000000000000000000000071";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var s = new TasksGitHubModeState();
        yield return new("tasks_github_w10_project_app_ids_saved", () => ProjectApp(f));
        yield return new("tasks_github_w10_token_settings_admin_only_secret_hidden", () => TokenSettings(f, s));
        yield return new("tasks_github_w10_token_repo_and_connection_test", () => TokenRepo(f, s));
        yield return new("tasks_github_w10_token_mode_reads_reviews_merges_as_owner", () => TokenMerge(f, s));
        yield return new("tasks_github_w10_token_webhook_scoped_to_workspace", () => TokenWebhook(f, s));
    }

    private static async Task<string?> ProjectApp(RunsFixture f)
    {
        var blank = GitHubConnect.App(f, "") with { PrivateKeyPem = "" };
        var member = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(blank).AsTask()));
        var badId = await Throws<ValidationException>(() => GitHubConnect.BindAsync(f, f.Workspace, blank with { AppId = "app-x" }));
        var id = await GitHubConnect.BindAsync(f, f.Workspace, blank);
        var status = await GitHubConnect.ViewAsync(f, f.Gina, id, instanceAdmin: true);
        var memberRead = await GitHubConnect.ViewAsync(f, f.Frank, id);
        var test = await f.As(f.Gina, m => m.Query(new TestGlobalGitHubConnectionQuery(id)).AsTask(), instanceAdmin: true);
        var memberTest = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new TestGlobalGitHubConnectionQuery(id)).AsTask()));
        var login = await ConnectAsync(f, f.Erin, "erin-gh");
        var shown = status.ToString() + memberRead;
        return Expect(member?.Reason == "TASKS_INTEGRATIONS_ADMIN" && memberTest?.Reason == "TASKS_INTEGRATIONS_ADMIN",
                $"member saved or tested the App: {member?.Reason ?? "allowed"}, {memberTest?.Reason ?? "allowed"}")
            ?? Expect(memberRead is { AppId: "", ClientId: "", ClientSecretSaved: false }, $"member sees App ids: {memberRead}")
            ?? Expect(badId?.Metadata.ContainsKey("app_id") == true, "a non-numeric App ID was accepted")
            ?? Expect(status is { Kind: "app", AppId: FakeGitHub.AppId, ClientId: FakeGitHub.ClientId, ClientSecretSaved: true },
                $"status after saving ids with blank secrets: {status}")
            ?? Expect(!shown.Contains(WebhookSecret, StringComparison.Ordinal) && !shown.Contains(FakeGitHub.ClientSecret, StringComparison.Ordinal)
                && !shown.Contains("PRIVATE KEY", StringComparison.Ordinal), $"status leaks a secret: {shown}")
            ?? Expect(test is { Ok: true, Kind: "app", Account: FakeGitHub.AppSlug }, $"App test: {test.Ok} {test.Account} {string.Join(";", test.Problems)}")
            ?? Expect(login == "erin-gh", $"device flow with the Client ID of the bound App: {login}");
    }

    private static async Task<string?> TokenSettings(RunsFixture f, TasksGitHubModeState s)
    {
        await SeedWorkspaceAsync(f, s.Workspace);
        var before = await f.InScope(f.Frank, sp => sp.GetRequiredService<WorkspaceSettingsStore>().GetAsync(sp.GetRequiredService<Copilot.Data.IReadSession>(),
            s.Workspace, CancellationToken.None));
        var member = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(GitHubConnect.Token(Token, Secret)).AsTask()));
        var shape = await Throws<ValidationException>(() => GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token("not-a-token", Secret)));
        var missing = await Throws<ValidationException>(() => GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token("", "")));
        s.Global = await GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token(ReadOnly, Secret));
        var saved = await GitHubConnect.ViewAsync(f, f.Gina, s.Global, instanceAdmin: true);
        var read = await GitHubConnect.ViewAsync(f, f.Frank, s.Global);
        var stored = await StoredSecretsAsync(f, s.Global);
        return Expect(before.Mode == "app" && before.Token is null, $"default settings: {before}")
            ?? Expect(member?.Reason == "TASKS_INTEGRATIONS_ADMIN", $"member saved the token: {member?.Reason ?? "allowed"}")
            ?? Expect(shape?.Metadata.ContainsKey("token") == true, "a token without ghp_/github_pat_ was accepted")
            ?? Expect(missing?.Metadata.ContainsKey("token") == true && !missing.Metadata.ContainsKey("webhook_secret"), "no token accepted, or webhook secret required")
            ?? Expect(saved is { Kind: "token", TokenLogin: "rita" }, $"saved: {saved}")
            ?? Expect(read is { Kind: "token", TokenLogin: "" } && !read.ToString().Contains(ReadOnly, StringComparison.Ordinal)
                && !read.ToString().Contains(Secret, StringComparison.Ordinal), $"read back: {read}")
            ?? Expect(!stored.Contains(ReadOnly, StringComparison.Ordinal) && !stored.Contains(Secret, StringComparison.Ordinal) && stored.Length > 0,
                "token or webhook secret stored in clear text");
    }

    private static async Task<string?> TokenRepo(RunsFixture f, TasksGitHubModeState s)
    {
        var repo = await f.As(f.Gina, m => m.Send(new SaveTaskGitHubRepoCommand(s.Workspace, 0, FakeGitHub.Owner, FakeGitHub.Repo)).AsTask());
        s.RepoId = repo.Id;
        var hidden = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Send(new SaveTaskGitHubRepoCommand(s.Workspace, 0, FakeGitHub.Owner, "secret")).AsTask()));
        var installations = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Query(new ListTaskGitHubInstallationsQuery(s.Workspace)).AsTask()));
        var readOnly = await f.As(f.Gina, m => m.Query(new TestGlobalGitHubConnectionQuery(s.Global)).AsTask(), instanceAdmin: true);
        await GitHubConnect.BindAsync(f, s.Workspace, GitHubConnect.Token(Token, ""));
        var swapped = await GitHubConnect.ViewAsync(f, f.Gina, s.Global, instanceAdmin: true);
        var test = await f.As(f.Gina, m => m.Query(new TestGlobalGitHubConnectionQuery(s.Global)).AsTask(), instanceAdmin: true);
        return Expect(repo is { InstallationId: null, Owner: FakeGitHub.Owner } && repo.AllowedMethods.SequenceEqual(["merge", "squash"]), $"repo: {repo}")
            ?? Expect(hidden?.Reason == "TASKS_GITHUB_TOKEN_CANNOT_READ_REPO", $"repo the token cannot read: {hidden?.Reason ?? "bound"}")
            ?? Expect(installations?.Reason == "TASKS_GITHUB_TOKEN_MODE", $"installations in token mode: {installations?.Reason ?? "listed"}")
            ?? Expect(readOnly is { Ok: false, Account: "rita", Problems: [var p] } && p.Contains("not write", StringComparison.Ordinal),
                $"read-only token test: {readOnly.Ok} {string.Join(";", readOnly.Problems)}")
            ?? Expect(swapped is { TokenLogin: "tina" }, $"token swapped, secret kept: {swapped}")
            ?? Expect(test is { Ok: true, Kind: "token", Account: "tina", Problems: [] }, $"token test: {test.Ok} {test.Account} {string.Join(";", test.Problems)}");
    }

    private static async Task<string?> TokenMerge(RunsFixture f, TasksGitHubModeState s)
    {
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, "Chế độ token", "", null, null, null, null, null, null, null, null, []))
            .AsTask());
        (s.ItemId, s.ItemKey) = (item.Id, item.Key);
        f.GitHub.AddPull(70, $"{item.Key}: token mode", "feat/token", Sha70);
        await f.InScope(f.Gina, sp => sp.GetRequiredService<RepoSync>().SyncAsync(s.Workspace, s.RepoId, CancellationToken.None));
        var prs = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(s.Workspace, item.Id)).AsTask());
        var prId = prs.FirstOrDefault()?.Id ?? Guid.Empty;
        var review = await f.As(f.Frank, m => m.Send(new SubmitTaskPrReviewCommand(s.Workspace, prId, "approve", "Ổn", "[]", true, "web")).AsTask());
        var detail = await f.As(f.Frank, m => m.Query(new GetTaskPrDetailQuery(s.Workspace, prId)).AsTask());
        var merged = await f.As(f.Gina, m => m.Send(new MergeTaskPrCommand(s.Workspace, prId, "squash", Sha70)).AsTask(), instanceAdmin: true);
        var record = await MergeRecordAsync(f, s.Workspace, prId);
        var posted = f.GitHub.Reviews.LastOrDefault();
        return Expect(prs is [{ Number: 70, LinkedBy: "auto", Checks: "success" }], $"token sync: {string.Join(";", prs.Select(p => $"#{p.Number} {p.LinkedBy} {p.Checks}"))}")
            ?? Expect(review.GithubReviewId is not null && posted?["user"]?["login"]?.GetValue<string>() == "tina",
                $"review posted as {posted?["user"]?["login"]} (member without GitHub sign-in)")
            ?? Expect(detail.Diff.Contains("diff --git", StringComparison.Ordinal), "PR detail not read with the token")
            ?? Expect(merged is { MergedBy: "tina", MergeSha: "merge-70" } && f.GitHub.Pulls[70].MergedBy == "tina", $"merge: {merged}")
            ?? Expect(record == (f.Gina, "tina", "site"), $"merge record: {record}");
    }

    private static async Task<string?> TokenWebhook(RunsFixture f, TasksGitHubModeState s)
    {
        f.GitHub.AddPull(71, $"{s.ItemKey}: via webhook", "feat/hook", Sha71);
        var payload = f.GitHub.Envelope();
        payload["action"] = "opened";
        payload["pull_request"] = f.GitHub.PullJson(71);
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        Task<bool> Send(string delivery, string secret, Guid ws, bool app = false) =>
            f.Anonymous(m => m.Send(new ReceiveGitHubWebhookCommand("pull_request", delivery, WebhookSignature.Sign(secret, body), body, ws, app)).AsTask());
        var appSecret = await Throws<UnauthenticatedException>(() => Send("w10-app-secret", WebhookSecret, s.Workspace));
        var noWorkspace = await Throws<UnauthenticatedException>(() => Send("w10-no-app", Secret, s.Workspace, true));
        var appWorkspace = await Throws<UnauthenticatedException>(() => Send("w10-app-ws", Secret, f.Workspace));
        await Send("w10-token-71", Secret, s.Workspace);
        while (await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None)) { }
        var mine = await f.As(f.Frank, m => m.Query(new ListTaskPrsQuery(s.Workspace, s.ItemId)).AsTask());
        var other = await f.As(f.Frank, m => m.Query(new ListWorkspaceTaskPrsQuery(f.Workspace, "", 500)).AsTask());
        return Expect(appSecret is not null && noWorkspace is not null && appWorkspace is not null,
                $"wrong secret accepted: app {appSecret is null}, App route without an App {noWorkspace is null}, app-mode workspace {appWorkspace is null}")
            ?? Expect(mine.Any(p => p is { Number: 71, LinkedBy: "auto", State: "open" }), $"token workspace: {string.Join(";", mine.Select(p => $"#{p.Number}"))}")
            ?? Expect(other.All(p => p.Number != 71), "a token-mode webhook reached the App workspace");
    }

    private static async Task SeedWorkspaceAsync(RunsFixture f, Guid workspace)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'runs-ws-github-token', 'Token', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @gina, 'admin', now()), (@ws, @frank, 'member', now());
            """, conn);
        foreach (var (name, id) in new[] { ("ws", workspace), ("gina", f.Gina), ("frank", f.Frank) }) cmd.Parameters.AddWithValue(name, id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<string> StoredSecretsAsync(RunsFixture f, Guid global)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT token, webhook_secret FROM tasks_github.global_connections WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", global);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return "";
        return Encoding.Latin1.GetString((byte[])reader[0]) + Encoding.Latin1.GetString((byte[])reader[1]);
    }

    private static async Task<(Guid?, string, string)> MergeRecordAsync(RunsFixture f, Guid workspace, Guid prId)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT merged_by_user, merged_by_login, via FROM tasks_github.merges WHERE workspace_id = @ws AND pr_id = @pr AND NOT pending", conn);
        cmd.Parameters.AddWithValue("ws", workspace);
        cmd.Parameters.AddWithValue("pr", prId);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? (reader.IsDBNull(0) ? null : reader.GetGuid(0), reader.GetString(1), reader.GetString(2)) : (null, "", "");
    }
}

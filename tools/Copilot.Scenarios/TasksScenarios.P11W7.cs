using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Workflows;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksP11W7Scenarios
{
    private const string SecretA = "p11w7-project-a-secret-0123456789";
    private const string SecretB = "p11w7-project-b-secret-0123456789";
    private const int Number = 9101;
    private const string Sha = "9101000000000000000000000000000000009101";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w7_webhook_signed_for_other_project_401", () => CrossProject(f));
        yield return new("tasks_p11w7_app_secrets_hidden_admin_only", () => SecretsHidden(f));
        yield return new("tasks_p11w7_pr_triggers_set_status", () => PrTriggers(f));
    }

    private static async Task<string?> CrossProject(RunsFixture f)
    {
        var (a, b) = (await CreateAsync(f), await CreateAsync(f));
        try
        {
            var globalA = await SaveAppAsync(f, a, SecretA);
            var globalB = await SaveAppAsync(f, b, SecretB);
            var body = Encoding.UTF8.GetBytes(f.GitHub.Envelope().ToJsonString());
            var crossed = await Throws<UnauthenticatedException>(() => DeliverGlobal(f, "ping", Delivery(), WebhookSignature.Sign(SecretA, body), body, globalB));
            var tokenRoute = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveGitHubWebhookCommand("ping", Delivery(),
                WebhookSignature.Sign(SecretA, body), body, a.WorkspaceId, false)).AsTask()));
            var own = await DeliverGlobal(f, "ping", Delivery(), WebhookSignature.Sign(SecretA, body), body, globalA);
            await DrainAsync(f);
            return Expect(crossed?.Reason == "TASKS_GITHUB_WEBHOOK_SIGNATURE", $"secret of A on the URL of B: {crossed?.Reason ?? "accepted"}")
                ?? Expect(tokenRoute is not null, "the App secret was accepted on the token route")
                ?? Expect(own, "the webhook of A was refused on its own URL");
        }
        finally { await DeleteAsync(f, a, b); }
    }

    private static async Task<string?> SecretsHidden(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(p.Id, "erin@copilot.local", "write")).AsTask());
            var global = await SaveAppAsync(f, p, SecretA, FakeGitHub.ClientSecret);
            var read = await f.As(f.Frank, m => m.Query(new GetProjectGitHubQuery(p.Id)).AsTask());
            var listed = await GitHubConnect.ViewAsync(f, f.Erin, global);
            var writer = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new SetProjectGitHubCommand(p.Id, global)).AsTask()));
            var shown = $"{read} {listed}";
            var pem = f.GitHub.AppKey.ExportRSAPrivateKeyPem();
            return Expect(read is { Kind: "app" } && read.GlobalConnectionId == global, $"read back: {read}")
                ?? Expect(listed is { AppId: "", ClientId: "", ClientSecretSaved: false }, $"a project member sees App ids: {listed}")
                ?? Expect(!shown.Contains(SecretA, StringComparison.Ordinal) && !shown.Contains(FakeGitHub.ClientSecret, StringComparison.Ordinal)
                    && !shown.Contains("PRIVATE KEY", StringComparison.Ordinal) && !shown.Contains(pem[40..80], StringComparison.Ordinal), $"response leaks a secret: {shown}")
                ?? Expect(writer?.Reason == "TASKS_PROJECT_ROLE", $"a write member bound the project: {writer?.Reason ?? "allowed"}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> PrTriggers(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var global = await SaveAppAsync(f, p, SecretA);
            var login = await ConnectAsync(f, f.Frank, "frank-p11w7", p.WorkspaceId);
            await f.As(f.Frank, m => m.Send(new SaveTaskGitHubRepoCommand(p.WorkspaceId, FakeGitHub.Installation, FakeGitHub.Owner, FakeGitHub.Repo)).AsTask());
            await ApprovedSetsReadyAsync(f, p);
            var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, "PR theo project", "", p.Id, null, null, null, null, null, null, null, []))
                .AsTask());
            f.GitHub.AddPull(Number, $"{item.Key}: p11w7", "feat/p11w7", Sha);
            await PullAsync(f, global, "opened");
            var linked = await StatusAsync(f, p, item.Id);
            await ReviewAsync(f, global);
            var approved = await StatusAsync(f, p, item.Id);
            f.GitHub.MergeOnGitHub(Number, "octo");
            await PullAsync(f, global, "closed");
            var merged = await StatusAsync(f, p, item.Id);
            return Expect(login == "frank-p11w7", $"sign-in with the project App: {login}")
                ?? Expect(item.Status == "Backlog", $"added: {item.Status}")
                ?? Expect(linked == "In review", $"pr_linked: {linked}")
                ?? Expect(approved == "Ready", $"review_approved: {approved}")
                ?? Expect(merged == "Done", $"pr_merged: {merged}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task ApprovedSetsReadyAsync(RunsFixture f, ProjectDetailRow p)
    {
        var fields = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
        var status = fields.Single(x => x.Field.Kind == FieldKinds.Status);
        var ready = status.Options.Single(o => o.Name == "Ready").Id;
        await f.As(f.Frank, m => m.Send(new SaveProjectWorkflowCommand(p.Id, "review_approved", status.Field.Id, ready, true)).AsTask());
    }

    private static async Task PullAsync(RunsFixture f, Guid global, string action)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = action;
        payload["pull_request"] = f.GitHub.PullJson(Number);
        await SendAsync(f, global, "pull_request", payload);
    }

    private static async Task ReviewAsync(RunsFixture f, Guid global)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = "submitted";
        payload["pull_request"] = f.GitHub.PullJson(Number);
        payload["review"] = new JsonObject
        {
            ["id"] = 910101, ["user"] = new JsonObject { ["login"] = "octo" }, ["state"] = "approved", ["body"] = "LGTM", ["commit_id"] = Sha,
            ["submitted_at"] = "2026-12-10T09:00:00Z",
        };
        await SendAsync(f, global, "pull_request_review", payload);
    }

    private static async Task SendAsync(RunsFixture f, Guid global, string @event, JsonObject payload)
    {
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        await DeliverGlobal(f, @event, Delivery(), WebhookSignature.Sign(SecretA, body), body, global);
        await DrainAsync(f);
    }

    private static async Task<string> StatusAsync(RunsFixture f, ProjectDetailRow p, Guid itemId) =>
        (await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(p.WorkspaceId, itemId)).AsTask())).Status;

    private static async Task DrainAsync(RunsFixture f)
    {
        while (await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None)) { }
    }

    private static Task<Guid> SaveAppAsync(RunsFixture f, ProjectDetailRow p, string secret, string? clientSecret = null) =>
        GitHubConnect.BindProjectAsync(f, f.Frank, p.Id, p.WorkspaceId, GitHubConnect.App(f, secret, clientSecret));

    private static Task<bool> DeliverGlobal(RunsFixture f, string @event, string delivery, string signature, byte[] body, Guid global) =>
        f.Anonymous(m => m.Send(new ReceiveGlobalGitHubWebhookCommand(@event, delivery, signature, body, global)).AsTask());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("G" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án GitHub", "", "kanban"))
            .AsTask());

    private static async Task DeleteAsync(RunsFixture f, params ProjectDetailRow[] projects)
    {
        foreach (var p in projects)
        {
            await GitHubConnect.CleanupAsync(f, f.Frank, p.Id, p.WorkspaceId);
            await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        }
    }

    private static string Delivery() => "p11w7-" + Guid.CreateVersion7().ToString("N");
}

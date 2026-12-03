using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.GitHub.App;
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
            await SaveAppAsync(f, a, SecretA);
            await SaveAppAsync(f, b, SecretB);
            var body = Encoding.UTF8.GetBytes(f.GitHub.Envelope().ToJsonString());
            var crossed = await Throws<UnauthenticatedException>(() => Deliver(f, "ping", Delivery(), WebhookSignature.Sign(SecretA, body), body, b.WorkspaceId));
            var tokenRoute = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveGitHubWebhookCommand("ping", Delivery(),
                WebhookSignature.Sign(SecretA, body), body, a.WorkspaceId, false)).AsTask()));
            var own = await Deliver(f, "ping", Delivery(), WebhookSignature.Sign(SecretA, body), body, a.WorkspaceId);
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
            var saved = await SaveAppAsync(f, p, SecretA, FakeGitHub.ClientSecret);
            var read = await f.As(f.Frank, m => m.Query(new GetTaskGitHubProjectAppQuery(p.WorkspaceId)).AsTask());
            var writer = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Query(new GetTaskGitHubProjectAppQuery(p.WorkspaceId)).AsTask()));
            var shown = $"{saved} {read}";
            var pem = f.GitHub.AppKey.ExportRSAPrivateKeyPem();
            return Expect(read is { Configured: true, PrivateKeySaved: true, WebhookSecretSaved: true, ClientSecretSaved: true, AppId: FakeGitHub.AppId }
                    && read.WebhookPath == $"/api/webhooks/github/app/{p.WorkspaceId}", $"read back: {read}")
                ?? Expect(!shown.Contains(SecretA, StringComparison.Ordinal) && !shown.Contains(FakeGitHub.ClientSecret, StringComparison.Ordinal)
                    && !shown.Contains("PRIVATE KEY", StringComparison.Ordinal) && !shown.Contains(pem[40..80], StringComparison.Ordinal), $"response leaks a secret: {shown}")
                ?? Expect(writer is not null, "a write member read the App settings");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> PrTriggers(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            await SaveAppAsync(f, p, SecretA);
            var login = await ConnectAsync(f, f.Frank, "frank-p11w7", p.WorkspaceId);
            await f.As(f.Frank, m => m.Send(new SaveTaskGitHubRepoCommand(p.WorkspaceId, FakeGitHub.Installation, FakeGitHub.Owner, FakeGitHub.Repo)).AsTask());
            await ApprovedSetsReadyAsync(f, p);
            var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, "PR theo project", "", p.Id, null, null, null, null, null, null, null, []))
                .AsTask());
            f.GitHub.AddPull(Number, $"{item.Key}: p11w7", "feat/p11w7", Sha);
            await PullAsync(f, p, "opened");
            var linked = await StatusAsync(f, p, item.Id);
            await ReviewAsync(f, p);
            var approved = await StatusAsync(f, p, item.Id);
            f.GitHub.MergeOnGitHub(Number, "octo");
            await PullAsync(f, p, "closed");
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

    private static async Task PullAsync(RunsFixture f, ProjectDetailRow p, string action)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = action;
        payload["pull_request"] = f.GitHub.PullJson(Number);
        await SendAsync(f, p, "pull_request", payload);
    }

    private static async Task ReviewAsync(RunsFixture f, ProjectDetailRow p)
    {
        var payload = f.GitHub.Envelope();
        payload["action"] = "submitted";
        payload["pull_request"] = f.GitHub.PullJson(Number);
        payload["review"] = new JsonObject
        {
            ["id"] = 910101, ["user"] = new JsonObject { ["login"] = "octo" }, ["state"] = "approved", ["body"] = "LGTM", ["commit_id"] = Sha,
            ["submitted_at"] = "2026-12-10T09:00:00Z",
        };
        await SendAsync(f, p, "pull_request_review", payload);
    }

    private static async Task SendAsync(RunsFixture f, ProjectDetailRow p, string @event, JsonObject payload)
    {
        var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
        await Deliver(f, @event, Delivery(), WebhookSignature.Sign(SecretA, body), body, p.WorkspaceId);
        await DrainAsync(f);
    }

    private static async Task<string> StatusAsync(RunsFixture f, ProjectDetailRow p, Guid itemId) =>
        (await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(p.WorkspaceId, itemId)).AsTask())).Status;

    private static async Task DrainAsync(RunsFixture f)
    {
        while (await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None)) { }
    }

    private static Task<TaskGitHubProjectApp> SaveAppAsync(RunsFixture f, ProjectDetailRow p, string secret, string? clientSecret = null) =>
        f.As(f.Frank, m => m.Send(new SaveTaskGitHubProjectAppCommand(p.WorkspaceId, FakeGitHub.AppId, FakeGitHub.ClientId,
            f.GitHub.AppKey.ExportRSAPrivateKeyPem(), secret, clientSecret)).AsTask());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("G" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án GitHub", "", "kanban"))
            .AsTask());

    private static async Task DeleteAsync(RunsFixture f, params ProjectDetailRow[] projects)
    {
        foreach (var p in projects) await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
    }

    private static string Delivery() => "p11w7-" + Guid.CreateVersion7().ToString("N");
}

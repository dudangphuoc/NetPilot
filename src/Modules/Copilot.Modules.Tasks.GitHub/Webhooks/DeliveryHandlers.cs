using System.Text.Json;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Webhooks;

public sealed class DeliveryHandlers(IWriteSession db, IClock clock, PrStore prs, ReviewStore reviews)
{
    public static bool Handles(string @event) => @event is "pull_request" or "pull_request_review" or "check_suite";

    public async Task ApplyAsync(string @event, JsonElement payload, Guid workspaceId, Guid repoId, CancellationToken ct)
    {
        switch (@event)
        {
            case "pull_request":
                await prs.UpsertAsync(workspaceId, repoId, [GitHubJson.Pull(GitHubJson.Obj(payload, "pull_request"))], ct);
                break;
            case "pull_request_review":
                var rows = await prs.UpsertAsync(workspaceId, repoId, [GitHubJson.Pull(GitHubJson.Obj(payload, "pull_request"))], ct);
                if (rows.Count == 1 && GitHubJson.Review(GitHubJson.Obj(payload, "review")) is { } review)
                    await reviews.SaveGitHubAsync(workspaceId, rows[0], [review], ct);
                break;
            case "check_suite":
                var suite = GitHubJson.Obj(payload, "check_suite");
                if (GitHubJson.Str(suite, "head_sha") is { Length: > 0 } sha)
                    await db.SetChecksByHeadAsync(workspaceId, repoId, sha, SuiteChecks(suite), GitHubJson.Time(suite, "updated_at") ?? DateTimeOffset.UnixEpoch,
                        clock.UtcNow, ct);
                break;
        }
    }

    private static string SuiteChecks(JsonElement suite) =>
        GitHubJson.Str(suite, "status") != "completed" ? "pending"
        : GitHubJson.Str(suite, "conclusion") is "failure" or "timed_out" or "cancelled" or "action_required" or "startup_failure" ? "failure"
        : "success";
}

using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.GitHub.Tools;

public sealed class PrToolScope(IServiceScopeFactory scopes)
{
    public const string FallbackClient = "mcp";

    public async Task<JsonElement> RunAsync(AIFunctionArguments args, Func<IMediator, Guid, string, Task<JsonObject>> body)
    {
        var scope = args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope s ? s : ProviderScope.Instance;
        if (scope is not { UserId: { } user, WorkspaceId: { } workspace })
            return Json(new JsonObject { ["error"] = "TASKS_GITHUB_TOOL_SCOPE: pr tools need a signed-in user and a workspace" });
        await using var services = scopes.CreateAsyncScope();
        services.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(user, false, workspace);
        try
        {
            var client = await ClientAsync(services.ServiceProvider, scope, user);
            return Json(await body(services.ServiceProvider.GetRequiredService<IMediator>(), workspace, client));
        }
        catch (AppException e) { return Json(new JsonObject { ["error"] = $"{e.Reason}: {e.Message}" }); }
    }

    private static async Task<string> ClientAsync(IServiceProvider services, ProviderScope scope, Guid user)
    {
        if (scope.RunId is not { Length: > 0 } runId || services.GetService<IRunStore>() is not { } store) return FallbackClient;
        var run = await store.LoadAsync(runId, CancellationToken.None);
        if (run is null || run.UserId != user.ToString()) return FallbackClient;
        return run.Agent.StartsWith("mcp:", StringComparison.Ordinal) && run.Agent.Length > 4 ? run.Agent[4..] : "chat";
    }

    private static JsonElement Json(JsonObject o) => JsonDocument.Parse(o.ToJsonString()).RootElement.Clone();
}

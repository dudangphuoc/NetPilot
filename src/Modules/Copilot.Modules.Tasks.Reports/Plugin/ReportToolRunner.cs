using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Reports.Plugin;

public sealed class ReportToolRunner(IServiceScopeFactory scopes)
{
    public async Task<JsonElement> RunAsync(AIFunctionArguments args, Func<IMediator, Guid, Task<JsonObject>> body)
    {
        var scope = args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope s ? s : ProviderScope.Instance;
        if (scope.UserId is not { } user) return Error("task report tools need a signed-in user");
        if (scope.WorkspaceId is not { } workspace) return Error("task report tools need a workspace");
        await using var services = scopes.CreateAsyncScope();
        services.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(user, false, null);
        try
        {
            return Json(await body(services.ServiceProvider.GetRequiredService<IMediator>(), workspace));
        }
        catch (ValidationException e)
        {
            return Error($"{e.Reason}: {string.Join("; ", e.Metadata.Select(kv => $"{kv.Key}: {kv.Value}"))}");
        }
        catch (AppException e)
        {
            return Error($"{e.Reason}: {e.Message}");
        }
    }

    public static Guid[] Ids(string? csv) =>
        [.. (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(id => Id(id, "itemIds"))];

    public static Guid Id(string value, string name) => Guid.TryParse(value.Trim(), out var id)
        ? id
        : throw new ValidationException(new Dictionary<string, string> { [name] = $"'{value}' is not an id" });

    public static JsonElement Error(string message) => Json(new JsonObject { ["error"] = message });

    private static JsonElement Json(JsonObject o) => JsonDocument.Parse(o.ToJsonString()).RootElement.Clone();
}

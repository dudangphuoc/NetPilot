using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Plugin;

public sealed class TaskToolRunner(IServiceScopeFactory scopes)
{
    public async Task<JsonElement> RunAsync(AIFunctionArguments args, Func<IMediator, ProjectDetailRow, Task<JsonObject>> body, CancellationToken ct)
    {
        var scope = args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope s ? s : ProviderScope.Instance;
        if (scope is not { UserId: { } user, WorkspaceId: { } ws }) return Error("task tools need a signed-in user in a project workspace");
        await using var services = scopes.CreateAsyncScope();
        var sp = services.ServiceProvider;
        sp.GetRequiredService<CurrentUser>().SignIn(user, false, ws);
        try
        {
            var found = await sp.GetRequiredService<IReadSession>().ProjectGetByWorkspaceAsync(ws, user, ct);
            if (found is null) return Error("TASKS_PROJECT_NOT_FOUND: this workspace is not a task project");
            var project = await sp.GetRequiredService<ProjectAccess>().RequireAsync(found.Id, ProjectRole.Read, ct);
            return Json(await body(sp.GetRequiredService<IMediator>(), project));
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

    public Task<JsonElement> RunUserAsync(AIFunctionArguments args, Func<IMediator, Task<JsonObject>> body, CancellationToken ct) =>
        RunScopedAsync(args, (_, m) => body(m), ct);

    public Task<JsonElement> RunProjectAsync(AIFunctionArguments args, string project, Func<IServiceProvider, IMediator, ProjectDetailRow, Task<JsonObject>> body,
        CancellationToken ct) =>
        RunScopedAsync(args, async (sp, m) =>
        {
            var projects = await m.Query(new ListTaskProjectsQuery(), ct);
            var key = project.Trim();
            var found = key.Length == 0
                ? projects.Count == 1 ? projects[0] : throw new ValidationException(new Dictionary<string, string> { ["project"] = "Pass a project id or key; call list_projects" })
                : projects.FirstOrDefault(p => p.Id.ToString() == key || string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase))
                    ?? throw ProjectAccess.NotFound();
            return await body(sp, m, found.Detail);
        }, ct);

    private async Task<JsonElement> RunScopedAsync(AIFunctionArguments args, Func<IServiceProvider, IMediator, Task<JsonObject>> body, CancellationToken ct)
    {
        var scope = args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope s ? s : ProviderScope.Instance;
        if (scope.UserId is not { } user) return Error("task tools need a signed-in user");
        await using var services = scopes.CreateAsyncScope();
        var sp = services.ServiceProvider;
        sp.GetRequiredService<CurrentUser>().SignIn(user, false, scope.WorkspaceId);
        try
        {
            return Json(await body(sp, sp.GetRequiredService<IMediator>()));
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

    public static Guid Id(string value, string name) => Guid.TryParse(value.Trim(), out var id)
        ? id
        : throw new ValidationException(new Dictionary<string, string> { [name] = $"'{value}' is not an id" });

    public static Guid? OptionalId(string value, string name) => string.IsNullOrWhiteSpace(value) ? null : Id(value, name);

    public static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string[]? Labels(string csv) => string.IsNullOrWhiteSpace(csv)
        ? null
        : [.. csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private static JsonElement Error(string message) => Json(new JsonObject { ["error"] = message });

    private static JsonElement Json(JsonObject o) => JsonDocument.Parse(o.ToJsonString()).RootElement.Clone();
}

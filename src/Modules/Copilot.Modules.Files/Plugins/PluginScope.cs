using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

/// <summary>Who a plugin tool runs for (the run user and workspace from the call context); file lookup by id.</summary>
public static class PluginScope
{
    public static (Guid UserId, Guid? WorkspaceId) Of(AIFunctionArguments args) =>
        args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope { UserId: { } user } scope
            ? (user, scope.WorkspaceId)
            : throw new InvalidOperationException("file tools need a signed-in user");

    public static Task<FileContentRow> FileAsync(FileStore store, AIFunctionArguments args, string fileId, CancellationToken ct) =>
        Guid.TryParse(fileId.Replace("file:", "", StringComparison.Ordinal).Trim(), out var id)
            ? store.GetAsync(Of(args).UserId, id, ct)
            : throw new ArgumentException($"'{fileId}' is not a file id (use the id after 'file:' in the attachment line)");

    public static JsonNode Node(System.Text.Json.JsonElement value, string name)
    {
        if (value.ValueKind != System.Text.Json.JsonValueKind.String) return JsonNode.Parse(value.GetRawText())!;
        var text = value.GetString() ?? "";
        try { return JsonNode.Parse(text) ?? new JsonArray(); }
        catch (System.Text.Json.JsonException) { }
        try { return JsonNode.Parse(text.Replace('\'', '"')) ?? new JsonArray(); }
        catch (System.Text.Json.JsonException e) { throw new ArgumentException($"{name} must be JSON: {e.Message}"); }
    }
}

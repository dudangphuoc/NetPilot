using Copilot.Modules.Files.Plugins;
using Copilot.Modules.Files.Storage;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private static Task<string?> PluginToolsMatchCatalog()
    {
        var store = new FileStore(null!, new Copilot.Security.SystemClock(TimeProvider.System), new RowBlobStore());
        var tools = new PluginTools(store, new SandboxClient(new HttpClient(), new Uri("http://127.0.0.1:1/"), store),
            new VisionClient(new HttpClient(), "http://127.0.0.1:1/v1", "m", "k")).All;
        var plugins = new[] { PluginCatalog.Files, PluginCatalog.Reports, PluginCatalog.Vision };
        var orphan = tools.Where(t => !plugins.Any(p => p.Tools.Any(pattern => Copilot.Harness.ToolCatalog.Matches(pattern, t.Name)))).Select(t => t.Name).ToList();
        return Task.FromResult(Expect(tools.Count == PluginTools.Count, $"PluginTools.Count {PluginTools.Count} but {tools.Count} tools")
            ?? Expect(orphan.Count == 0, $"tools outside any plugin: {string.Join(',', orphan)}")
            ?? Expect(tools.All(t => t.JsonSchema.GetRawText().Contains("fileId", StringComparison.Ordinal) || t.Name == "chart_create" || t.Name == "report_create"), "schema")
            ?? Expect(Required(tools, "file_read") == "fileId" && Required(tools, "vision_describe") == "fileId", $"optional params required: {Required(tools, "file_read")}")
            ?? Expect(BadProperties(tools).Count == 0, $"non-object property schemas (Ollama rejects them): {string.Join(',', BadProperties(tools))}"));
    }

    private static string Required(IEnumerable<Microsoft.Extensions.AI.AIFunction> tools, string name) =>
        tools.Single(t => t.Name == name).JsonSchema.TryGetProperty("required", out var r) ? string.Join(',', r.EnumerateArray().Select(e => e.GetString())) : "";

    private static List<string> BadProperties(IEnumerable<Microsoft.Extensions.AI.AIFunction> tools)
    {
        var bad = new List<string>();
        foreach (var t in tools)
            if (t.JsonSchema.TryGetProperty("properties", out var props))
                bad.AddRange(props.EnumerateObject().Where(p => p.Value.ValueKind != System.Text.Json.JsonValueKind.Object).Select(p => $"{t.Name}.{p.Name}"));
        return bad;
    }
}

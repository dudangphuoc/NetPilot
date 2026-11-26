using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

/// <summary>Plugin "reports": documents (docx, pdf, xlsx, html, md) and charts (png) as downloadable files.</summary>
public static class ReportTools
{
    public static IEnumerable<AIFunction> Create(FileStore store, SandboxClient sandbox) =>
    [
        new SchemaFunction(AIFunctionFactory.Create(async (AIFunctionArguments args, string title, string markdown, string format, CancellationToken ct,
            JsonElement? tables = null, string? imageFileIds = null) => await Report(store, sandbox, args, title, markdown, format, tables, imageFileIds ?? "", ct),
            "report_create",
            "Create a report file. format: docx | pdf | xlsx | html | md. markdown: the body (#, ##, - lists). tables: optional. "
            + "imageFileIds: optional comma-separated chart file ids to embed.", FilesJson.Relaxed), ReportSchema),
        new SchemaFunction(AIFunctionFactory.Create(async (AIFunctionArguments args, string kind, string title, JsonElement labels, JsonElement series,
            CancellationToken ct, string? xLabel = null, string? yLabel = null) =>
            {
                var body = new JsonObject
                {
                    ["kind"] = kind is { Length: > 0 } ? kind : "bar", ["title"] = title, ["x_label"] = xLabel ?? "", ["y_label"] = yLabel ?? "",
                    ["labels"] = PluginScope.Node(labels, "labels"), ["series"] = PluginScope.Node(series, "series"),
                };
                var (user, workspace) = PluginScope.Of(args);
                return await sandbox.RunAsync("chart", body, user, workspace, ct);
            },
            "chart_create", "Create a PNG chart from labels and one or more numeric series.", FilesJson.Relaxed), ChartSchema),
    ];

    private const string ReportSchema = """
        {"type":"object","required":["title","markdown","format"],"properties":{
          "title":{"type":"string"},
          "markdown":{"type":"string","description":"report body in Markdown (#, ##, - lists)"},
          "format":{"type":"string","enum":["docx","pdf","xlsx","html","md"]},
          "tables":{"type":"array","items":{"type":"object","properties":{"name":{"type":"string"},
            "columns":{"type":"array","items":{"type":"string"}},"rows":{"type":"array","items":{"type":"array","items":{"type":["string","number","null"]}}}}}},
          "imageFileIds":{"type":"string","description":"comma-separated file ids of charts to embed"}}}
        """;

    private const string ChartSchema = """
        {"type":"object","required":["kind","title","labels","series"],"properties":{
          "kind":{"type":"string","enum":["bar","line","pie","scatter"]},
          "title":{"type":"string"},
          "labels":{"type":"array","items":{"type":"string"},"description":"x-axis labels, e.g. [\"T1\",\"T2\"]"},
          "series":{"type":"object","additionalProperties":{"type":"array","items":{"type":"number"}},
            "description":"series name → values, e.g. {\"Doanh thu\":[120,150]}"},
          "xLabel":{"type":"string"},"yLabel":{"type":"string"}}}
        """;

    private static async Task<JsonElement> Report(FileStore store, SandboxClient sandbox, AIFunctionArguments args, string title, string markdown, string format,
        JsonElement? tables, string imageFileIds, CancellationToken ct)
    {
        var images = new JsonArray();
        foreach (var id in imageFileIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            images.Add((JsonNode?)SandboxClient.FileNode(await PluginScope.FileAsync(store, args, id, ct)));
        var body = new JsonObject
        {
            ["title"] = title, ["markdown"] = markdown, ["format"] = format is { Length: > 0 } ? format : "docx",
            ["tables"] = tables is { } t ? PluginScope.Node(t, "tables") : new JsonArray(), ["images"] = images,
        };
        var (user, workspace) = PluginScope.Of(args);
        return await sandbox.RunAsync("report", body, user, workspace, ct);
    }
}

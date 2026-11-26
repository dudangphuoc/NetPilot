using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

/// <summary>Plugin "files": read documents (PDF, Word, Excel, PowerPoint, CSV, HTML, text), preview tables, unzip
/// archives and convert spreadsheets, through the sandbox.</summary>
public static class FileTools
{
    public static IEnumerable<AIFunction> Create(FileStore store, SandboxClient sandbox) =>
    [
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, CancellationToken ct, int maxChars = 20_000) =>
            await Run(store, sandbox, args, "extract_text", fileId, b => b["max_chars"] = maxChars is > 0 ? maxChars : 20_000, ct),
            "file_read", "Extract the text of an attached or generated file (pdf, docx, xlsx, pptx, csv, html, txt…). maxChars 0 = 20000.", FilesJson.Relaxed),
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, CancellationToken ct, string? sheet = null, int rows = 200) =>
            await Run(store, sandbox, args, "table_preview", fileId, b => { b["sheet"] = sheet is { Length: > 0 } ? sheet : null; b["rows"] = rows is > 0 ? rows : 200; }, ct),
            "file_table", "Preview a spreadsheet or CSV: sheets, columns, rows and statistics over all rows. rows 0 = up to 200 rows.", FilesJson.Relaxed),
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, CancellationToken ct) =>
            await Run(store, sandbox, args, "unzip", fileId, _ => { }, ct),
            "file_unzip", "Extract a .zip archive; each file inside becomes a new file with its own id.", FilesJson.Relaxed),
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, string to, CancellationToken ct) =>
            await Run(store, sandbox, args, "convert", fileId, b => b["to"] = to, ct),
            "file_convert", "Convert a spreadsheet: to = csv or xlsx.", FilesJson.Relaxed),
    ];

    private static async Task<JsonElement> Run(FileStore store, SandboxClient sandbox, AIFunctionArguments args, string op, string fileId, Action<JsonObject> fill,
        CancellationToken ct)
    {
        var file = await PluginScope.FileAsync(store, args, fileId, ct);
        var body = new JsonObject { ["file"] = SandboxClient.FileNode(file) };
        fill(body);
        var (user, workspace) = PluginScope.Of(args);
        return await sandbox.RunAsync(op, body, user, workspace, ct);
    }
}

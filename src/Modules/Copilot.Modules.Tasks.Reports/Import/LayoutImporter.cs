using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Plugins;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Reports.Layouts;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Reports.Import;

public sealed class LayoutImporter(LayoutExtractClient extractor, VisionClient vision, ProjectChatClients chats, FileStore files, IAfterRollback afterRollback,
    ILogger<LayoutImporter> log)
{
    public const string AiFallback = "LAYOUT_AI_FALLBACK";
    public const string VisionFailed = "LAYOUT_VISION_FAILED";
    public const int MaxAttachments = 10;
    public const int MaxAttachmentBytes = 5 * 1024 * 1024;

    private const string VisionPrompt =
        "This image is a page of a report. List its parts from top to bottom, one per line: headings, paragraphs, tables with their column headers, "
        + "bullet lists, charts and images. Do not invent content.";

    public async Task<LayoutImportResult> ImportAsync(LayoutOwner owner, FileContentRow file, CancellationToken ct)
    {
        var extract = await extractor.ExtractAsync(file.Name, file.Content, ct);
        var warnings = new List<string>();
        var saved = await SaveAsync(owner, extract.Files, ct);
        var described = file.MediaType.StartsWith("image/", StringComparison.Ordinal) ? await DescribeAsync(file, warnings, ct) : "";
        var body = await AskAsync(owner, extract.Blocks, described, warnings, ct);
        if (body is null)
        {
            warnings.Add(AiFallback);
            body = LayoutImportFallback.Build(extract.Blocks, saved);
        }
        body = LayoutImportAttachments.Resolve(body, saved);
        LayoutValidator.Validate(body);
        return new LayoutImportResult(LayoutValidator.Serialize(body), [.. warnings.Distinct()]);
    }

    private async Task<List<LayoutImportedFile>> SaveAsync(LayoutOwner owner, List<LayoutExtractFile> extracted, CancellationToken ct)
    {
        var saved = new List<LayoutImportedFile>();
        foreach (var f in extracted.Where(f => f.Content.Length is > 0 and <= MaxAttachmentBytes).Take(MaxAttachments))
        {
            var name = string.IsNullOrWhiteSpace(f.Name) ? $"image{saved.Count + 1}" : f.Name;
            var stored = await files.SaveAsync(owner.UserId, owner.Project?.WorkspaceId, name, f.MediaType, f.Content, "generated", ct);
            afterRollback.Enqueue($"tasks-layout-import:{stored.Id}", _ => files.DeleteAsync(owner.UserId, stored.Id, CancellationToken.None));
            saved.Add(new LayoutImportedFile(stored.Id, stored.Name));
        }
        return saved;
    }

    private async Task<string> DescribeAsync(FileContentRow file, List<string> warnings, CancellationToken ct)
    {
        try
        {
            return await vision.AskAsync(file, VisionPrompt, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(e, "vision read of layout file {File} failed", file.Id);
            warnings.Add(VisionFailed);
            return "";
        }
    }

    private async Task<LayoutBody?> AskAsync(LayoutOwner owner, JsonArray blocks, string described, List<string> warnings, CancellationToken ct)
    {
        if (owner.Project is not { } p) return null;
        try
        {
            var chat = await chats.ForProjectAsync(p.WorkspaceId, p.Id, owner.UserId, ct);
            var content = "blocks: " + blocks.ToJsonString() + (described.Length > 0 ? "\nimage description:\n" + described : "");
            var reply = await chat.GetResponseAsync(
                [new ChatMessage(ChatRole.System, LayoutImportPrompt.Instructions), new ChatMessage(ChatRole.User, UntrustedContent.Tag("template_file", content))],
                new ChatOptions { Temperature = 0 }, ct);
            return LayoutImportReply.Parse(reply.Text, warnings);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(e, "AI layout import for project {Project} fell back to the extracted blocks", p.Id);
            return null;
        }
    }
}

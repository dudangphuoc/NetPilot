using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

/// <summary>Plugin "vision": describe an image, read its text (OCR) and detect objects with bounding boxes.</summary>
public static class VisionTools
{
    public const string DetectPrompt = "Detect every {0} in the image. Answer only with a JSON array: "
        + """[{"label":"...","bbox_2d":[x1,y1,x2,y2]}] in pixel coordinates; [] if there is none.""";

    public static IEnumerable<AIFunction> Create(FileStore store, VisionClient vision) =>
    [
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, CancellationToken ct, string? question = null) =>
            await Ask(store, vision, args, fileId, question is { Length: > 0 } ? question : "Describe this image in detail.", ct),
            "vision_describe", "Look at an image file and describe it or answer a question about it.", FilesJson.Relaxed),
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, CancellationToken ct) =>
            await Ask(store, vision, args, fileId, "Read all text in this image exactly as written, keeping line breaks. Output only the text.", ct),
            "vision_ocr", "Read the text in an image (OCR): screenshots, scans, photos of documents.", FilesJson.Relaxed),
        AIFunctionFactory.Create(async (AIFunctionArguments args, string fileId, CancellationToken ct, string? objects = null) =>
            await Ask(store, vision, args, fileId, string.Format(System.Globalization.CultureInfo.InvariantCulture, DetectPrompt,
                objects is { Length: > 0 } ? objects : "object"), ct),
            "vision_detect", "Detect objects in an image and return labels with bounding boxes. objects: what to look for (e.g. 'person, car').",
            FilesJson.Relaxed),
    ];

    private static async Task<JsonElement> Ask(FileStore store, VisionClient vision, AIFunctionArguments args, string fileId, string prompt, CancellationToken ct)
    {
        var file = await PluginScope.FileAsync(store, args, fileId, ct);
        if (!MediaTypes.IsImage(file.MediaType)) return SandboxClient.Error($"{file.Name} is {file.MediaType}, not an image");
        var answer = await vision.AskAsync(file, prompt, ct);
        return JsonDocument.Parse(new JsonObject { ["model"] = vision.Model, ["file"] = file.Name, ["answer"] = answer }.ToJsonString()).RootElement.Clone();
    }
}

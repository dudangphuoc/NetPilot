namespace Copilot.Modules.Files.Storage;

/// <summary>Media type from the client, or from the extension when the client sent none or a generic one.</summary>
public static class MediaTypes
{
    private static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".txt"] = "text/plain", [".md"] = "text/markdown", [".csv"] = "text/csv", [".json"] = "application/json", [".html"] = "text/html",
        [".pdf"] = "application/pdf", [".zip"] = "application/zip", [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg",
        [".webp"] = "image/webp", [".gif"] = "image/gif",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
    };

    public static string Normalize(string mediaType, string name) =>
        mediaType is { Length: > 0 } and not "application/octet-stream" ? mediaType
            : ByExtension.GetValueOrDefault(Path.GetExtension(name), "application/octet-stream");

    public static bool IsImage(string mediaType) => mediaType.StartsWith("image/", StringComparison.Ordinal);
}

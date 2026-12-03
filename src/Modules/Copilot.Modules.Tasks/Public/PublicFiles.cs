using System.Text.RegularExpressions;
using Copilot.Data;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Storage;

namespace Copilot.Modules.Tasks.Public;

public static partial class PublicFiles
{
    public static async Task<FileContentRow?> FileAsync(IReadSession db, FileStore files, string slug, Guid fileId, CancellationToken ct)
    {
        if (!PublicReader.IsSlug(slug) || await db.PublicFileAsync(slug, fileId, ct) is not { } workspace) return null;
        return await files.GetInWorkspaceAsync(workspace, fileId, ct);
    }

    public static string Rewrite(string body, string slug) => FileLink().Replace(body, m => $"{m.Groups[1].Value}/api/public/p/{slug}/files/{m.Groups[2].Value}");

    [GeneratedRegex(@"(\(|\s|^|"")/files/([0-9a-fA-F-]{36})", RegexOptions.Multiline)]
    private static partial Regex FileLink();
}

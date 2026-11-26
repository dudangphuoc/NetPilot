namespace Copilot.Modules.Files.Storage;

/// <summary>A file as tools and the chat see it: Url downloads it with the owner's session.</summary>
public sealed record StoredFile(Guid Id, string Name, string MediaType, int SizeBytes)
{
    public string Url => $"/files/{Id}";

    public string Manifest => $"📎 {Name} · {MediaType} · {SizeBytes} B · file:{Id}";
}

namespace Copilot.Modules.Files.Storage;

public sealed record StoredFile(Guid Id, string Name, string MediaType, int SizeBytes)
{
    public string Url => $"/files/{Id}";

    public string Manifest => $"📎 {Name} · {MediaType} · {SizeBytes} B · file:{Id}";
}

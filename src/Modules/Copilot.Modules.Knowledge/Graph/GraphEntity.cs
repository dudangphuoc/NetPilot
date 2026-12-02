namespace Copilot.Modules.Knowledge.Graph;

public sealed record GraphEntity(string Key, string Name, string Type)
{
    public static string KeyOf(string name) => string.Join(' ', name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}

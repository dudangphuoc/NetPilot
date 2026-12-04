namespace Copilot.Modules.Tasks.Public;

public sealed record PublicDirectoryEntry(string Slug, string Key, string Name, string ShortDescription, int Total, int Done, int InProgress,
    DateTimeOffset UpdatedAt);

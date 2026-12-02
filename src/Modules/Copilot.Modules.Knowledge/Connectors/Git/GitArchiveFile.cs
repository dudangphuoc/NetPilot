namespace Copilot.Modules.Knowledge.Connectors.Git;

public sealed record GitArchiveFile(string Path, string Name, long Length, byte[]? Content);

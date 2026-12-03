namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record UserTokenRow(string Login, byte[] Tokens, int KeyVersion, DateTimeOffset UpdatedAt);

namespace Copilot.Modules.Providers.Persistence;

public sealed record UsageRow(DateTimeOffset Minute, int Requests, int Errors, long InputTokens, long OutputTokens);

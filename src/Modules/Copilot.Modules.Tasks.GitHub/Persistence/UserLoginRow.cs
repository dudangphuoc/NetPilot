namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record UserLoginRow(Guid Id, byte[] DeviceCode, int KeyVersion, int IntervalSeconds, DateTimeOffset NextPollAt, DateTimeOffset ExpiresAt,
    Guid? WorkspaceId);

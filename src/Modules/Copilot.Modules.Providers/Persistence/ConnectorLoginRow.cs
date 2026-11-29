namespace Copilot.Modules.Providers.Persistence;

public sealed record ConnectorLoginRow(Guid Id, byte[] DeviceCode, int KeyVersion, int IntervalSeconds, DateTimeOffset NextPollAt, DateTimeOffset ExpiresAt);

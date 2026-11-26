namespace Copilot.Modules.Providers.Persistence;

/// <summary>A device-flow sign-in in progress (device code still sealed).</summary>
public sealed record ConnectorLoginRow(Guid Id, byte[] DeviceCode, int KeyVersion, int IntervalSeconds, DateTimeOffset NextPollAt, DateTimeOffset ExpiresAt);

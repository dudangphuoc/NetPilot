using System.Collections.Concurrent;
using Copilot.Security;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Per connection: after <see cref="Threshold"/> consecutive server-side failures the connection is skipped
/// for <see cref="OpenFor"/> (20/01 §3). A bad key or quota never opens it.</summary>
public sealed class CircuitBreaker(IClock clock)
{
    public const int Threshold = 5;
    public static readonly TimeSpan OpenFor = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<Guid, (int Failures, DateTimeOffset OpenUntil)> _state = new();

    public bool IsOpen(Guid connection) => _state.TryGetValue(connection, out var s) && s.OpenUntil > clock.UtcNow;

    public void Success(Guid connection) => _state.TryRemove(connection, out _);

    public void Failure(Guid connection) => _state.AddOrUpdate(connection, (1, DateTimeOffset.MinValue), (_, s) =>
        s.Failures + 1 >= Threshold ? (0, clock.UtcNow + OpenFor) : (s.Failures + 1, s.OpenUntil));
}

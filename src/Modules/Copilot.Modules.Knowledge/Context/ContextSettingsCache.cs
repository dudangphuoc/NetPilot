using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Context;

public sealed class ContextSettingsCache(IServiceScopeFactory scopes, IClock clock)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(60);

    private CachedSettings? current;

    public async ValueTask<ContextSettingsValues> GetAsync(CancellationToken ct)
    {
        var held = Volatile.Read(ref current);
        var now = clock.UtcNow;
        if (held is not null && now - held.ReadAt < Lifetime) return held.Values;
        await using var scope = scopes.CreateAsyncScope();
        var values = await scope.ServiceProvider.GetRequiredService<IReadSession>().ContextGetSettingsAsync(ct) ?? ContextSettingsValues.Default;
        Volatile.Write(ref current, new CachedSettings(values, now));
        return values;
    }

    public void Invalidate() => Volatile.Write(ref current, null);
}

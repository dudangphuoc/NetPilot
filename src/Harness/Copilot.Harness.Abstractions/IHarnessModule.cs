using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Harness;

/// <summary>A compiled-in module; the host's generator calls Register in layer order (C-07).</summary>
public interface IHarnessModule
{
    static abstract void Register(IServiceCollection services, IConfiguration configuration);
}

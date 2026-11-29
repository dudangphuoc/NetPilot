using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Harness;

public interface IHarnessModule
{
    static abstract void Register(IServiceCollection services, IConfiguration configuration);
}

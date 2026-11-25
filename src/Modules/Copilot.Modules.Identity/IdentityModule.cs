using Copilot.Harness;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Identity.IdentityModule), "identity", ModuleLayer.Kernel)]

namespace Copilot.Modules.Identity;

/// <summary>Module identity (cookbook/40-module). P0 skeleton: registers nothing yet.</summary>
public sealed class IdentityModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
    }
}

using Copilot.Harness;
using Copilot.Modules.Evals.Generated;
using Copilot.Modules.Evals.Running;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Evals.EvalsModule), "evals", ModuleLayer.Products)]

namespace Copilot.Modules.Evals;

/// <summary>Module evals (1.10, H09): cases with deterministic criteria, 👎 → case, background suite runs.</summary>
public sealed class EvalsModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<EvalRunner>();
        services.AddGeneratedHandlers();
    }
}

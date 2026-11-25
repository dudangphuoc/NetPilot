using Copilot.Harness;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Tools.ToolsModule), "tools", ModuleLayer.Foundation)]

namespace Copilot.Modules.Tools;

/// <summary>Module tools. P0: two sample tools built with AIFunctionFactory + source-gen JSON (C-09).</summary>
public sealed class ToolsModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<AITool>(sp => SampleTools.Weather());
        services.AddSingleton<AITool>(sp => SampleTools.Clock(sp.GetRequiredService<IClock>()));
    }
}

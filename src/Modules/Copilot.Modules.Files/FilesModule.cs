using Copilot.Harness;
using Copilot.Modules.Files.Generated;
using Copilot.Modules.Files.Plugins;
using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Files.FilesModule), "files", ModuleLayer.Foundation)]

namespace Copilot.Modules.Files;

/// <summary>Module files (C-28): attachments and tool-generated files owned by a user; FileStore for tools.</summary>
public sealed class FilesModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<FileStore>();
        services.AddSingleton(sp => new SandboxClient(new HttpClient { Timeout = TimeSpan.FromMinutes(2) },
            new Uri(configuration["Sandbox:Url"] ?? "http://172.31.91.30:8090/"), sp.GetRequiredService<FileStore>()));
        services.AddSingleton(_ => new VisionClient(new HttpClient { Timeout = TimeSpan.FromMinutes(3) }, configuration["Vision:Endpoint"] ?? "http://172.31.90.20:11434/v1",
            configuration["Vision:Model"] ?? "qwen2.5vl:7b", configuration["Vision:ApiKey"] ?? "none"));
        foreach (var plugin in (ToolPlugin[])[PluginCatalog.Files, PluginCatalog.Reports, PluginCatalog.Vision]) services.AddSingleton(plugin);
        services.AddSingleton<PluginTools>();
        for (var i = 0; i < PluginTools.Count; i++)
        {
            var index = i;
            services.AddSingleton<AITool>(sp => sp.GetRequiredService<PluginTools>().All[index]);
        }
        services.AddGeneratedHandlers();
    }
}

using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

/// <summary>Tools of the files, reports and vision plugins, built once; each registered as its own AITool.</summary>
public sealed class PluginTools(FileStore store, SandboxClient sandbox, VisionClient vision)
{
    public const int Count = 9;

    public IReadOnlyList<AIFunction> All { get; } =
        [.. FileTools.Create(store, sandbox), .. ReportTools.Create(store, sandbox), .. VisionTools.Create(store, vision)];
}

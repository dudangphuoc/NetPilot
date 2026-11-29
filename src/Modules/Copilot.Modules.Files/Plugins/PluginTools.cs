using Copilot.Modules.Files.Storage;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

public sealed class PluginTools(FileStore store, SandboxClient sandbox, VisionClient vision)
{
    public const int Count = 9;

    public IReadOnlyList<AIFunction> All { get; } =
        [.. FileTools.Create(store, sandbox), .. ReportTools.Create(store, sandbox), .. VisionTools.Create(store, vision)];
}

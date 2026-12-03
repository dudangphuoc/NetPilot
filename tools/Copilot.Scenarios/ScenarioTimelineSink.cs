using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Scenarios;

public sealed class ScenarioTimelineSink(bool fail) : ITaskTimelineSink
{
    public List<string> Bodies { get; } = [];

    public ValueTask AppendAsync(IWriteSession db, Guid workspaceId, Guid? projectId, Guid? itemId, string kind, string refJson, string bodyMarkdown,
        Guid? actorPersonId, DateTimeOffset at, CancellationToken ct)
    {
        if (fail) throw new InvalidOperationException("scenario sink failure");
        Bodies.Add(bodyMarkdown);
        return ValueTask.CompletedTask;
    }
}

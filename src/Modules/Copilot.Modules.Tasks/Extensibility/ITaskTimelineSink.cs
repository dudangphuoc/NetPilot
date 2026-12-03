using Copilot.Data;

namespace Copilot.Modules.Tasks.Extensibility;

public interface ITaskTimelineSink
{
    ValueTask AppendAsync(IWriteSession db, Guid workspaceId, Guid? projectId, Guid? itemId, string kind, string refJson, string bodyMarkdown,
        Guid? actorPersonId, DateTimeOffset at, CancellationToken ct);
}

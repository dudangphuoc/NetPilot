using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorHostGuard(bool allowPrivate)
{
    public StoreHostGuard Guard { get; } = new(allowPrivate, "KNOWLEDGE_CONNECTOR_HOST", "A connector");
}

using System.Diagnostics;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorRunContext(ConnectorRow connector, Guid lease, Dictionary<string, ConnectorSourceRow> existing, int maxDocuments)
{
    public ConnectorRow Connector { get; } = connector;
    public Guid Lease { get; } = lease;
    public Dictionary<string, ConnectorSourceRow> Existing { get; } = existing;
    public int MaxDocuments { get; } = maxDocuments;
    public HashSet<string> Seen { get; } = [with(StringComparer.Ordinal)];
    public ConnectorTally Tally { get; } = new();
    public ConnectorScan Scan { get; } = new();
    public Stopwatch SinceHold { get; } = Stopwatch.StartNew();
}

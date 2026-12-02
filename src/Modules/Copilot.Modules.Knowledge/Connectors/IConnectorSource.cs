namespace Copilot.Modules.Knowledge.Connectors;

public interface IConnectorSource
{
    string Kind { get; }

    void Validate(IReadOnlyDictionary<string, string> config, bool hasSecret);

    IReadOnlyList<Uri> Endpoints(IReadOnlyDictionary<string, string> config);

    IAsyncEnumerable<ConnectorEntry> ScanAsync(ConnectorSession session, ConnectorScan scan, CancellationToken ct);
}

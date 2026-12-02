namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorScan
{
    public string Cursor { get; set; } = "";

    public bool Unchanged { get; set; }

    public bool Truncated { get; set; }
}

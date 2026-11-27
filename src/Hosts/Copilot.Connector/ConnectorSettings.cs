namespace Copilot.Connector;

/// <summary>Shared plugin token the server sends, and the directory where the SDK keeps session state.</summary>
public sealed record ConnectorSettings(string Token, string Home)
{
    public override string ToString() => $"ConnectorSettings(home {Home})";
}

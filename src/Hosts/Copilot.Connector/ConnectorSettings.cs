namespace Copilot.Connector;

public sealed record ConnectorSettings(string Token, string Home)
{
    public override string ToString() => $"ConnectorSettings(home {Home})";
}

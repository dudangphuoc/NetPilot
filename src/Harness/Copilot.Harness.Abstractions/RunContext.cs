namespace Copilot.Harness;

public sealed record RunContext(string Text, IReadOnlyList<string> Attached, IReadOnlyList<string> ToolPatterns)
{
    public const string General = "general";

    public static readonly RunContext Empty = new("", [], []);

    public static string Mcp(string server) => "mcp:" + server;
}

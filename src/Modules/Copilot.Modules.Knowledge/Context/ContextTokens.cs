namespace Copilot.Modules.Knowledge.Context;

public static class ContextTokens
{
    public static int Estimate(string text) => (text.Length + 2) / 3;
}

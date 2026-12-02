namespace Copilot.Modules.Knowledge.Context.Commands;

public sealed record ContextPreview(string Text, int Tokens, IReadOnlyList<string> Attached);

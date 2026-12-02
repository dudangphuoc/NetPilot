using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

public sealed record ContextPackView(ContextPackRow Pack, bool Editable);

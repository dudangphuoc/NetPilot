using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextItemSave(DocumentOutcome Outcome, ContextItemRow Item);

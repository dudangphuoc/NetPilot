using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Views;

public sealed record ProjectViewItem(ItemRow Item, DateOnly? Start, DateOnly? Target);

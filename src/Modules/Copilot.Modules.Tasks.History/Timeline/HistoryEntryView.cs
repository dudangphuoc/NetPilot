using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Timeline;

public sealed record HistoryEntryView(EntryRow Entry, List<EntryRevisionRow> Revisions);

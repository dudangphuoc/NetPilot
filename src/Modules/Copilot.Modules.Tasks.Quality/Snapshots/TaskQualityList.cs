using Copilot.Modules.Tasks.Quality.Persistence;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

public sealed record TaskQualityList(bool AllPeople, Guid? OwnPersonId, List<SnapshotRow> Snapshots, bool Truncated = false);

namespace Copilot.Modules.Tasks.Items;

public sealed record TaskTimelineRef(Guid ItemId, string Key, int Version, string[] Fields);

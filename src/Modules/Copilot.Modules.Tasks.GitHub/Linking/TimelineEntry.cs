namespace Copilot.Modules.Tasks.GitHub.Linking;

public sealed record TimelineEntry(Guid ItemId, string Kind, PrTimelineRef Ref, string Body, Guid? ActorPersonId, DateTimeOffset At);

namespace Copilot.Modules.Tasks.Reports.Persistence;

public sealed record LayoutRow(Guid Id, string LayoutKey, int Version, Guid? ProjectId, Guid? OwnerUserId, string Name, string Body, bool IsTemplate,
    Guid? CreatedBy, DateTimeOffset CreatedAt);

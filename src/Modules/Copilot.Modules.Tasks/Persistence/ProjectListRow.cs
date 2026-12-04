namespace Copilot.Modules.Tasks.Persistence;

public sealed record ProjectListRow(Guid Id, Guid WorkspaceId, string Key, string Name, string ShortDescription, string Readme, string? DefaultRepoOwner,
    string? DefaultRepoName, string Template, Guid CreatedBy, DateTimeOffset? ClosedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? Role,
    int OpenItems, string Health, bool Published, int TotalItems, DateTimeOffset LastActivityAt, int MemberCount, Guid[] MemberIds)
{
    public IReadOnlyList<ProjectMemberBrief> Members { get; init; } = [];

    public ProjectDetailRow Detail => new(Id, WorkspaceId, Key, Name, ShortDescription, Readme, DefaultRepoOwner, DefaultRepoName, Template, CreatedBy, ClosedAt,
        CreatedAt, UpdatedAt, Role);
}

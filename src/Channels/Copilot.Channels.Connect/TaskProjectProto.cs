using Copilot.Modules.Tasks.Persistence;
using Google.Protobuf.WellKnownTypes;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public static class TaskProjectProto
{
    public static V1.TaskProject From(ProjectDetailRow p) => new()
    {
        Id = p.Id.ToString(), Key = p.Key, Name = p.Name, UpdatedAt = Timestamp.FromDateTimeOffset(p.UpdatedAt), WorkspaceId = p.WorkspaceId.ToString(),
        ShortDescription = p.ShortDescription, Readme = p.Readme, DefaultRepoOwner = p.DefaultRepoOwner ?? "", DefaultRepoName = p.DefaultRepoName ?? "",
        Template = p.Template, CreatedBy = p.CreatedBy.ToString(), ClosedAt = p.ClosedAt is { } c ? Timestamp.FromDateTimeOffset(c) : null,
        CreatedAt = Timestamp.FromDateTimeOffset(p.CreatedAt), MyRole = p.Role ?? "",
    };

    public static V1.TaskProject From(ProjectListRow p)
    {
        var proto = From(p.Detail);
        proto.OpenItems = p.OpenItems;
        proto.Health = p.Health;
        proto.Published = p.Published;
        proto.TotalItems = p.TotalItems;
        proto.LastActivityAt = Timestamp.FromDateTimeOffset(p.LastActivityAt);
        proto.MemberCount = p.MemberCount;
        proto.Members.AddRange(p.Members.Select(m => new V1.TaskProjectMember { UserId = m.UserId.ToString(), Name = m.Name }));
        return proto;
    }

    public static V1.TaskProjectMember From(ProjectMemberRow m) => new()
    {
        UserId = m.UserId.ToString(), Email = m.Email, Name = m.Name, Role = m.Role, AddedAt = Timestamp.FromDateTimeOffset(m.AddedAt),
    };
}

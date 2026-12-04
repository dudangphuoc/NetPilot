using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Public;

[Access(AccessKind.Authenticated)]
public sealed record SetProjectPublishCommand(Guid ProjectId, bool Enabled, bool ShowComments) : ICommand<ProjectPublishState>;

public sealed class SetProjectPublishCommandHandler(IWriteSession db, ProjectAccess access, ICurrentUser user, IClock clock)
    : ICommandHandler<SetProjectPublishCommand, ProjectPublishState>
{
    public const string Published = "published";
    public const string Unpublished = "unpublished";

    public async ValueTask<ProjectPublishState> Handle(SetProjectPublishCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var before = ProjectPublishState.From(await db.PublicPublishSettingsAsync(project.Id, ct));
        var after = ProjectPublishState.From(await db.PublicPublishSetAsync(project.Id, c.Enabled, JoinCodes.New(), c.ShowComments, clock.UtcNow, ct));
        if (before.Enabled != after.Enabled)
            await ProjectAudit.WriteAsync(db, clock, project.Id, user.UserId, null, null, after.Enabled ? Published : Unpublished, null, ct);
        return after;
    }
}

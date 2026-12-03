using Copilot.Modules.Tasks.Access;

namespace Copilot.Scenarios;

public static class ProjectJoin
{
    public static async Task<InviteAccepted> AddMemberAsync(RunsFixture f, Guid admin, Guid user, Guid projectId, string email, string role)
    {
        var invite = await f.As(admin, m => m.Send(new InviteProjectMemberCommand(projectId, email.Split('@')[0], email, role)).AsTask());
        return await f.As(user, m => m.Send(new AcceptProjectInviteCommand(Token(invite.Link))).AsTask());
    }

    public static string Token(string link) => link[(link.LastIndexOf('/') + 1)..];
}

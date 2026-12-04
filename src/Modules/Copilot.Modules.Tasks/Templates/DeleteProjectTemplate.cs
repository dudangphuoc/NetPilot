using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Templates;

[Access(AccessKind.Authenticated)]
public sealed record DeleteProjectTemplateCommand(Guid TemplateId) : ICommand<bool>;

public sealed class DeleteProjectTemplateCommandHandler(IWriteSession db, ICurrentUser user) : ICommandHandler<DeleteProjectTemplateCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteProjectTemplateCommand c, CancellationToken ct)
    {
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("TASKS_KEY_SCOPED", "A workspace API key cannot delete templates");
        var owner = user.RequireUser();
        _ = await db.UserTemplateGetAsync(c.TemplateId, owner, ct) ?? throw new NotFoundException("TASKS_TEMPLATE_NOT_FOUND", "No such template");
        await db.UserTemplateDeleteAsync(c.TemplateId, owner, ct);
        return true;
    }
}

using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutOwner(ProjectDetailRow? Project, Guid UserId)
{
    public Guid? ProjectId => Project?.Id;

    public Guid? OwnerUserId => Project is null ? UserId : null;
}

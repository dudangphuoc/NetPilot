using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Items;

[RequiresPermission("tasks.write")]
public sealed record CreateTaskItemCommand(Guid WorkspaceId, string Title, string Description, Guid? ProjectId, string? Status, string? StatusCategory,
    Guid? AssigneePersonId, string? Priority, DateTimeOffset? DueAt, int? EstimateSeconds, decimal? StoryPoints, string[] Labels,
    Guid? SprintId = null) : ICommand<ItemRow>;

public sealed class CreateTaskItemCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, ItemWriter writer)
    : ICommandHandler<CreateTaskItemCommand, ItemRow>
{
    public async ValueTask<ItemRow> Handle(CreateTaskItemCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Core, ct);
        var actor = user.UserId is { } u ? await db.FindPersonByUserAsync(c.WorkspaceId, u, ct) : null;
        var draft = new TaskItemDraft(c.WorkspaceId, c.Title)
        {
            ProjectId = c.ProjectId, Description = c.Description, Status = string.IsNullOrWhiteSpace(c.Status) ? "To Do" : c.Status,
            StatusCategory = string.IsNullOrWhiteSpace(c.StatusCategory) ? "todo" : c.StatusCategory, AssigneePersonId = c.AssigneePersonId,
            ReporterPersonId = actor, Priority = c.Priority, DueAt = c.DueAt, EstimateSeconds = c.EstimateSeconds, StoryPoints = c.StoryPoints,
            Labels = c.Labels, ActorPersonId = actor, SprintId = c.SprintId,
        };
        var change = await writer.CreateAsync(draft, TaskSources.Copilot, ct);
        return await db.GetItemAsync(c.WorkspaceId, change.ItemId, ct) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}

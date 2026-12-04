using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Insights;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Sprints;
using Copilot.Modules.Tasks.Templates;
using Copilot.Modules.Tasks.Views;
using Copilot.Modules.Tasks.Workflows;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using System.Threading.Channels;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksGrpcService(IMediator mediator, TaskEventHub hub) : V1.TasksService.TasksServiceBase
{
    public override async Task<V1.CreateTaskProjectResponse> CreateTaskProject(V1.CreateTaskProjectRequest r, ServerCallContext context) =>
        new() { Project = TaskProjectProto.From(await mediator.Send(new CreateTaskProjectCommand(r.Key, r.Name, r.ShortDescription,
            r.Template.Length == 0 ? ProjectTemplates.Default : r.Template,
            r.UserTemplateId.Length == 0 ? null : ProtoIds.Parse(r.UserTemplateId, "user_template_id")), context.CancellationToken)) };

    public override async Task<V1.DuplicateTaskProjectResponse> DuplicateTaskProject(V1.DuplicateTaskProjectRequest r, ServerCallContext context) =>
        new() { Project = TaskProjectProto.From(await mediator.Send(new DuplicateTaskProjectCommand(Project(r.ProjectId), r.Key, r.Name, r.CopyMembers,
            r.CopyOpenItems, r.CopyConnections), context.CancellationToken)) };

    public override async Task<V1.SaveProjectAsTemplateResponse> SaveProjectAsTemplate(V1.SaveProjectAsTemplateRequest r, ServerCallContext context) =>
        new() { Template = Template(await mediator.Send(new SaveProjectAsTemplateCommand(Project(r.ProjectId), r.Name), context.CancellationToken)) };

    public override async Task<V1.DeleteProjectTemplateResponse> DeleteProjectTemplate(V1.DeleteProjectTemplateRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteProjectTemplateCommand(ProtoIds.Parse(r.TemplateId, "template_id")), context.CancellationToken);
        return new V1.DeleteProjectTemplateResponse();
    }

    public override async Task<V1.GetTaskProjectResponse> GetTaskProject(V1.GetTaskProjectRequest r, ServerCallContext context) =>
        new() { Project = TaskProjectProto.From(await mediator.Query(new GetTaskProjectQuery(Project(r.ProjectId)), context.CancellationToken)) };

    public override async Task<V1.UpdateTaskProjectResponse> UpdateTaskProject(V1.UpdateTaskProjectRequest r, ServerCallContext context) =>
        new()
        {
            Project = TaskProjectProto.From(await mediator.Send(new UpdateTaskProjectCommand(Project(r.ProjectId), r.HasName ? r.Name : null,
                r.HasShortDescription ? r.ShortDescription : null, r.HasReadme ? r.Readme : null, r.HasDefaultRepoOwner ? r.DefaultRepoOwner : null,
                r.HasDefaultRepoName ? r.DefaultRepoName : null, r.ClearDefaultRepo), context.CancellationToken)),
        };

    public override async Task<V1.CloseTaskProjectResponse> CloseTaskProject(V1.CloseTaskProjectRequest r, ServerCallContext context) =>
        new() { Project = TaskProjectProto.From(await mediator.Send(new CloseTaskProjectCommand(Project(r.ProjectId), r.Closed), context.CancellationToken)) };

    public override async Task<V1.DeleteTaskProjectResponse> DeleteTaskProject(V1.DeleteTaskProjectRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteTaskProjectCommand(Project(r.ProjectId)), context.CancellationToken);
        return new V1.DeleteTaskProjectResponse();
    }

    public override async Task<V1.ListProjectMembersResponse> ListProjectMembers(V1.ListProjectMembersRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListProjectMembersQuery(Project(r.ProjectId)), context.CancellationToken);
        var response = new V1.ListProjectMembersResponse();
        response.Members.AddRange(rows.Select(TaskProjectProto.From));
        return response;
    }

    public override async Task<V1.SetProjectMemberResponse> SetProjectMember(V1.SetProjectMemberRequest r, ServerCallContext context) =>
        new() { Member = TaskProjectProto.From(await mediator.Send(new SetProjectMemberCommand(Project(r.ProjectId), r.Email, r.Role), context.CancellationToken)) };

    public override async Task<V1.RemoveProjectMemberResponse> RemoveProjectMember(V1.RemoveProjectMemberRequest r, ServerCallContext context)
    {
        await mediator.Send(new RemoveProjectMemberCommand(Project(r.ProjectId), ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken);
        return new V1.RemoveProjectMemberResponse();
    }

    public override async Task<V1.TransferProjectOwnerResponse> TransferProjectOwner(V1.TransferProjectOwnerRequest r, ServerCallContext context)
    {
        await mediator.Send(new TransferProjectOwnerCommand(Project(r.ProjectId), ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken);
        return new V1.TransferProjectOwnerResponse();
    }

    public override async Task WatchProject(V1.WatchProjectRequest r, IServerStreamWriter<V1.WatchProjectResponse> stream, ServerCallContext context)
    {
        var ct = context.CancellationToken;
        try
        {
            var project = await mediator.Query(new GetTaskProjectQuery(Project(r.ProjectId)), ct);
            var events = hub.Subscribe(project.WorkspaceId.ToString(), out var unsubscribe);
            try { await PumpAsync(events, stream, ct); }
            finally { unsubscribe(); }
        }
        catch (Exception) when (ct.IsCancellationRequested) { }
    }

    private static async Task PumpAsync(ChannelReader<TaskEvent> events, IServerStreamWriter<V1.WatchProjectResponse> stream, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using var ping = CancellationTokenSource.CreateLinkedTokenSource(ct);
            ping.CancelAfter(TimeSpan.FromSeconds(25));
            bool ready;
            try { ready = await events.WaitToReadAsync(ping.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { ready = true; }
            if (!ready) return;
            if (!events.TryPeek(out _))
            {
                await stream.WriteAsync(new V1.WatchProjectResponse { Kind = "ping" }, ct);
                continue;
            }
            while (events.TryRead(out var e))
                await stream.WriteAsync(new V1.WatchProjectResponse { ItemId = e.ItemId, Kind = e.Kind }, ct);
        }
    }

    public override async Task<V1.ListTaskProjectsResponse> ListTaskProjects(V1.ListTaskProjectsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskProjectsQuery(), context.CancellationToken);
        var response = new V1.ListTaskProjectsResponse();
        response.Projects.AddRange(rows.Select(TaskProjectProto.From));
        return response;
    }

    public override async Task<V1.ListTaskItemsResponse> ListTaskItems(V1.ListTaskItemsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskItemsQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Status,
            ProtoIds.ParseOptional(r.AssigneePersonId, "assignee_person_id"), ProtoIds.ParseOptional(r.AfterId, "after_id"), r.Limit,
            ProtoIds.ParseOptional(r.SprintId, "sprint_id"), r.Backlog), context.CancellationToken);
        var response = new V1.ListTaskItemsResponse();
        response.Items.AddRange(await ItemsAsync(Ws(r.WorkspaceId), rows, context.CancellationToken));
        return response;
    }

    public override async Task<V1.GetTaskItemResponse> GetTaskItem(V1.GetTaskItemRequest r, ServerCallContext context) =>
        new() { Item = await ItemAsync(await mediator.Query(new GetTaskItemQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken), context) };

    public override async Task<V1.ListProjectFieldsResponse> ListProjectFields(V1.ListProjectFieldsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListProjectFieldsQuery(Project(r.ProjectId)), context.CancellationToken);
        var response = new V1.ListProjectFieldsResponse();
        response.Fields.AddRange(rows.Select(TaskFieldProto.From));
        return response;
    }

    public override async Task<V1.CreateProjectFieldResponse> CreateProjectField(V1.CreateProjectFieldRequest r, ServerCallContext context) =>
        new() { Field = TaskFieldProto.From(await mediator.Send(new CreateProjectFieldCommand(Project(r.ProjectId), r.Name, r.Kind), context.CancellationToken)) };

    public override async Task<V1.UpdateProjectFieldResponse> UpdateProjectField(V1.UpdateProjectFieldRequest r, ServerCallContext context) => new()
    {
        Field = TaskFieldProto.From(await mediator.Send(new UpdateProjectFieldCommand(Project(r.ProjectId), ProtoIds.Parse(r.FieldId, "field_id"),
            r.HasName ? r.Name : null, r.HasPosition ? r.Position : null), context.CancellationToken)),
    };

    public override async Task<V1.DeleteProjectFieldResponse> DeleteProjectField(V1.DeleteProjectFieldRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteProjectFieldCommand(Project(r.ProjectId), ProtoIds.Parse(r.FieldId, "field_id")), context.CancellationToken);
        return new V1.DeleteProjectFieldResponse();
    }

    public override async Task<V1.SetFieldOptionsResponse> SetFieldOptions(V1.SetFieldOptionsRequest r, ServerCallContext context) => new()
    {
        Field = TaskFieldProto.From(await mediator.Send(new SetFieldOptionsCommand(Project(r.ProjectId), ProtoIds.Parse(r.FieldId, "field_id"),
            [.. r.Options.Select(o => new FieldOptionInput(ProtoIds.ParseOptional(o.Id, "options.id"), o.Name, o.Color, o.Category))]), context.CancellationToken)),
    };

    public override async Task<V1.AddIterationResponse> AddIteration(V1.AddIterationRequest r, ServerCallContext context) => new()
    {
        Iteration = ToProto(await mediator.Send(new AddIterationCommand(Project(r.ProjectId), ProtoIds.Parse(r.FieldId, "field_id"),
            r.HasDurationDays ? r.DurationDays : null), context.CancellationToken)),
    };

    public override async Task<V1.SetItemFieldValueResponse> SetItemFieldValue(V1.SetItemFieldValueRequest r, ServerCallContext context)
    {
        var row = await mediator.Send(new SetItemFieldValueCommand(Project(r.ProjectId), ProtoIds.Parse(r.ItemId, "item_id"),
            ProtoIds.Parse(r.FieldId, "field_id"), TaskFieldProto.Input(r.Value)), context.CancellationToken);
        return new V1.SetItemFieldValueResponse { Item = await ItemAsync(row, context) };
    }

    public override async Task<V1.SetItemParentResponse> SetItemParent(V1.SetItemParentRequest r, ServerCallContext context)
    {
        var row = await mediator.Send(new SetItemParentCommand(Project(r.ProjectId), ProtoIds.Parse(r.ItemId, "item_id"),
            ProtoIds.ParseOptional(r.ParentId, "parent_id")), context.CancellationToken);
        return new V1.SetItemParentResponse { Item = await ItemAsync(row, context) };
    }

    public override async Task<V1.ListProjectViewsResponse> ListProjectViews(V1.ListProjectViewsRequest r, ServerCallContext context)
    {
        var views = await mediator.Query(new ListProjectViewsQuery(Project(r.ProjectId)), context.CancellationToken);
        var response = new V1.ListProjectViewsResponse();
        response.Views.AddRange(views.Select(TaskViewProto.From));
        return response;
    }

    public override async Task<V1.CreateProjectViewResponse> CreateProjectView(V1.CreateProjectViewRequest r, ServerCallContext context) => new()
    {
        View = TaskViewProto.From(await mediator.Send(new CreateProjectViewCommand(Project(r.ProjectId), r.Name, r.Layout, TaskViewProto.Config(r.Config)),
            context.CancellationToken)),
    };

    public override async Task<V1.UpdateProjectViewResponse> UpdateProjectView(V1.UpdateProjectViewRequest r, ServerCallContext context) => new()
    {
        View = TaskViewProto.From(await mediator.Send(new UpdateProjectViewCommand(Project(r.ProjectId), ProtoIds.Parse(r.ViewId, "view_id"),
            r.HasName ? r.Name : null, r.HasLayout ? r.Layout : null, r.HasPosition ? r.Position : null, TaskViewProto.Config(r.Config)),
            context.CancellationToken)),
    };

    public override async Task<V1.DeleteProjectViewResponse> DeleteProjectView(V1.DeleteProjectViewRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteProjectViewCommand(Project(r.ProjectId), ProtoIds.Parse(r.ViewId, "view_id")), context.CancellationToken);
        return new V1.DeleteProjectViewResponse();
    }

    public override async Task<V1.ListProjectItemsResponse> ListProjectItems(V1.ListProjectItemsRequest r, ServerCallContext context)
    {
        var page = await mediator.Query(new ListProjectItemsQuery(Project(r.ProjectId), ProtoIds.Parse(r.ViewId, "view_id"), r.Page, Quick(r)),
            context.CancellationToken);
        var rows = page.Groups.SelectMany(g => g.Items).Select(i => i.Item).ToList();
        var items = (await ItemsAsync(page.View.Row.WorkspaceId, rows, context.CancellationToken)).ToDictionary(i => i.Id);
        var response = new V1.ListProjectItemsResponse { View = TaskViewProto.From(page.View) };
        if (page.NextPage is { } next) response.NextPage = next;
        response.Groups.AddRange(page.Groups.Select(g =>
        {
            var group = new V1.ProjectItemGroup { Key = g.Key, Name = g.Name, Color = g.Color };
            group.Items.AddRange(g.Items.Select(i => new V1.ProjectViewItem
            {
                Item = items[i.Item.Id.ToString()], Start = TaskViewProto.Day(i.Start), Target = TaskViewProto.Day(i.Target),
            }));
            return group;
        }));
        return response;
    }

    public override async Task<V1.ListProjectWorkflowsResponse> ListProjectWorkflows(V1.ListProjectWorkflowsRequest r, ServerCallContext context)
    {
        var workflows = await mediator.Query(new ListProjectWorkflowsQuery(Project(r.ProjectId)), context.CancellationToken);
        var response = new V1.ListProjectWorkflowsResponse();
        response.Workflows.AddRange(workflows.Select(Workflow));
        return response;
    }

    public override async Task<V1.ListTaskProjectTemplatesResponse> ListTaskProjectTemplates(V1.ListTaskProjectTemplatesRequest r, ServerCallContext context)
    {
        var templates = await mediator.Query(new ListTaskProjectTemplatesQuery(), context.CancellationToken);
        var response = new V1.ListTaskProjectTemplatesResponse();
        response.Templates.AddRange(templates.Select(Template));
        return response;
    }

    private static V1.TaskProjectTemplate Template(ProjectTemplate t) => new()
    {
        Id = t.Id, Name = t.Name, Description = t.Description, Fields = { t.Fields.Select(f => f.Name) }, Views = { t.Views.Select(v => v.Name) },
        WorkflowCount = t.Workflows.Length, Kind = t.Kind,
    };

    public override async Task<V1.SaveProjectWorkflowResponse> SaveProjectWorkflow(V1.SaveProjectWorkflowRequest r, ServerCallContext context) => new()
    {
        Workflow = Workflow(await mediator.Send(new SaveProjectWorkflowCommand(Project(r.ProjectId), r.Trigger, ProtoIds.Parse(r.FieldId, "field_id"),
            ProtoIds.Parse(r.OptionId, "option_id"), r.Enabled), context.CancellationToken)),
    };

    private static V1.ProjectWorkflow Workflow(ProjectWorkflow w) => new()
    {
        Id = w.Id.ToString(), Trigger = w.Trigger, FieldId = w.FieldId.ToString(), OptionId = w.OptionId.ToString(), Enabled = w.Enabled,
        UpdatedAt = Timestamp.FromDateTimeOffset(w.UpdatedAt),
    };

    private async Task<V1.TaskItem> ItemAsync(ItemRow row, ServerCallContext context) =>
        (await ItemsAsync(row.WorkspaceId, [row], context.CancellationToken))[0];

    private async Task<List<V1.TaskItem>> ItemsAsync(Guid workspaceId, List<ItemRow> rows, CancellationToken ct)
    {
        var data = await mediator.Query(new ListItemFieldDataQuery(workspaceId, [.. rows.Select(i => i.Id)]), ct);
        return [.. rows.Select(i => TaskFieldProto.Enrich(ToProto(i), i.Id, data))];
    }

    public override async Task<V1.CreateTaskItemResponse> CreateTaskItem(V1.CreateTaskItemRequest r, ServerCallContext context)
    {
        var row = await mediator.Send(new CreateTaskItemCommand(Ws(r.WorkspaceId), r.Title, r.Description, ProtoIds.ParseOptional(r.ProjectId, "project_id"),
            r.Status, r.StatusCategory, ProtoIds.ParseOptional(r.AssigneePersonId, "assignee_person_id"), r.Priority is { Length: > 0 } p ? p : null,
            r.DueAt?.ToDateTimeOffset(), r.HasEstimateSeconds ? r.EstimateSeconds : null, r.HasStoryPoints ? (decimal)r.StoryPoints : null, [.. r.Labels],
            ProtoIds.ParseOptional(r.SprintId, "sprint_id")),
            context.CancellationToken);
        return new V1.CreateTaskItemResponse { Item = await ItemAsync(row, context) };
    }

    public override async Task<V1.UpdateTaskItemResponse> UpdateTaskItem(V1.UpdateTaskItemRequest r, ServerCallContext context)
    {
        var row = await mediator.Send(new UpdateTaskItemCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id"), r.ExpectedVersion > 0 ? r.ExpectedVersion : null,
            ToFields(r)), context.CancellationToken);
        return new V1.UpdateTaskItemResponse { Item = await ItemAsync(row, context) };
    }

    public override async Task<V1.DeleteTaskItemsResponse> DeleteTaskItems(V1.DeleteTaskItemsRequest r, ServerCallContext context) =>
        new()
        {
            Deleted = await mediator.Send(new DeleteTaskItemsCommand(Project(r.ProjectId), [.. r.Ids.Select(id => ProtoIds.Parse(id, "ids"))]),
                context.CancellationToken),
        };

    public override async Task<V1.ListTaskItemEventsResponse> ListTaskItemEvents(V1.ListTaskItemEventsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskItemEventsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), r.Limit), context.CancellationToken);
        var response = new V1.ListTaskItemEventsResponse();
        response.Events.AddRange(rows.Select(e => new V1.TaskItemEvent
        {
            Id = e.Id.ToString(), ItemId = e.ItemId.ToString(), Field = e.Field, OldJson = e.Old ?? "", NewJson = e.New ?? "", Source = e.Source,
            ActorPersonId = e.ActorPersonId?.ToString() ?? "", At = Timestamp.FromDateTimeOffset(e.At),
        }));
        return response;
    }

    public override async Task<V1.ListTaskPeopleResponse> ListTaskPeople(V1.ListTaskPeopleRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskPeopleQuery(Ws(r.WorkspaceId)), context.CancellationToken);
        var response = new V1.ListTaskPeopleResponse();
        response.People.AddRange(rows.Select(p => new V1.TaskPerson
        {
            Id = p.Id.ToString(), UserId = p.UserId?.ToString() ?? "", DisplayName = p.DisplayName, Email = p.Email ?? "", JiraAccountId = p.JiraAccountId ?? "",
            GithubLogin = p.GithubLogin ?? "", UpdatedAt = Timestamp.FromDateTimeOffset(p.UpdatedAt),
        }));
        return response;
    }

    public override async Task<V1.LinkTaskPersonResponse> LinkTaskPerson(V1.LinkTaskPersonRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new LinkTaskPersonCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.PersonId, "person_id"), r.DisplayName, r.Email,
            ProtoIds.ParseOptional(r.UserId, "user_id"), r.JiraAccountId, r.GithubLogin), context.CancellationToken);
        return new V1.LinkTaskPersonResponse { PersonId = id.ToString() };
    }

    public override async Task<V1.ListTaskCommentsResponse> ListTaskComments(V1.ListTaskCommentsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskCommentsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), r.Limit), context.CancellationToken);
        var response = new V1.ListTaskCommentsResponse();
        response.Comments.AddRange(rows.Select(c => new V1.TaskComment
        {
            Id = c.Id.ToString(), ItemId = c.ItemId.ToString(), AuthorPersonId = c.AuthorPersonId?.ToString() ?? "", AuthorName = c.AuthorName ?? "",
            Body = c.Body, Source = c.Source, ExternalId = c.ExternalId ?? "", At = Timestamp.FromDateTimeOffset(c.At), PushError = c.PushError ?? "",
        }));
        return response;
    }

    public override async Task<V1.AddTaskCommentResponse> AddTaskComment(V1.AddTaskCommentRequest r, ServerCallContext context)
    {
        var id = await mediator.Send(new AddTaskCommentCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), r.Body), context.CancellationToken);
        return new V1.AddTaskCommentResponse { Id = id.ToString() };
    }

    public override async Task<V1.ListTaskWorklogsResponse> ListTaskWorklogs(V1.ListTaskWorklogsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskWorklogsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), r.Limit), context.CancellationToken);
        var response = new V1.ListTaskWorklogsResponse();
        response.Worklogs.AddRange(rows.Select(w => new V1.TaskWorklog
        {
            Id = w.Id.ToString(), ItemId = w.ItemId.ToString(), PersonId = w.PersonId?.ToString() ?? "", PersonName = w.PersonName ?? "", Seconds = w.Seconds,
            StartedAt = Timestamp.FromDateTimeOffset(w.StartedAt), Source = w.Source, ExternalId = w.ExternalId ?? "", Note = w.Note, PushError = w.PushError ?? "",
        }));
        return response;
    }

    public override async Task<V1.AddTaskWorklogResponse> AddTaskWorklog(V1.AddTaskWorklogRequest r, ServerCallContext context)
    {
        var startedAt = r.StartedAt?.ToDateTimeOffset() ?? throw new InvalidArgumentException("VALIDATION_FAILED", "started_at is required",
            new Dictionary<string, string> { ["started_at"] = "Required" });
        var id = await mediator.Send(new AddTaskWorklogCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), r.Seconds, startedAt, r.Note),
            context.CancellationToken);
        return new V1.AddTaskWorklogResponse { Id = id.ToString() };
    }

    public override async Task<V1.ListTaskSprintsResponse> ListTaskSprints(V1.ListTaskSprintsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskSprintsQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.IncludeClosed),
            context.CancellationToken);
        var response = new V1.ListTaskSprintsResponse();
        response.Sprints.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.CreateTaskSprintResponse> CreateTaskSprint(V1.CreateTaskSprintRequest r, ServerCallContext context) => new()
    {
        Sprint = ToProto(await mediator.Send(new CreateTaskSprintCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.ProjectId, "project_id"), r.Name,
            Day(r.StartsOn, "starts_on"), Day(r.EndsOn, "ends_on"), r.State, ProtoIds.ParseOptional(r.FieldId, "field_id")), context.CancellationToken)),
    };

    public override async Task<V1.UpdateTaskSprintResponse> UpdateTaskSprint(V1.UpdateTaskSprintRequest r, ServerCallContext context) => new()
    {
        Sprint = ToProto(await mediator.Send(new UpdateTaskSprintCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id"), r.Name, Day(r.StartsOn, "starts_on"),
            Day(r.EndsOn, "ends_on"), r.State), context.CancellationToken)),
    };

    public override async Task<V1.CloseTaskSprintResponse> CloseTaskSprint(V1.CloseTaskSprintRequest r, ServerCallContext context) =>
        new() { Sprint = ToProto(await mediator.Send(new CloseTaskSprintCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.Id, "id")), context.CancellationToken)) };

    public override async Task<V1.GetProjectBurnupResponse> GetProjectBurnup(V1.GetProjectBurnupRequest r, ServerCallContext context)
    {
        var points = await mediator.Query(new GetProjectBurnupQuery(Project(r.ProjectId), TaskInsightProto.OptionalDay(r.From, "from"),
            TaskInsightProto.OptionalDay(r.To, "to")), context.CancellationToken);
        var response = new V1.GetProjectBurnupResponse { Svg = BurnupSvg.Render(points) };
        response.Points.AddRange(points.Select(TaskInsightProto.From));
        return response;
    }

    public override async Task<V1.GetIterationProgressResponse> GetIterationProgress(V1.GetIterationProgressRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new GetIterationProgressQuery(Project(r.ProjectId), TaskInsightProto.OptionalId(r.IterationId, "iteration_id")),
            context.CancellationToken);
        var response = new V1.GetIterationProgressResponse();
        response.Iterations.AddRange(rows.Select(TaskInsightProto.From));
        return response;
    }

    public override async Task<V1.GetProjectBreakdownResponse> GetProjectBreakdown(V1.GetProjectBreakdownRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new GetProjectBreakdownQuery(Project(r.ProjectId), r.GroupBy), context.CancellationToken);
        var response = new V1.GetProjectBreakdownResponse();
        response.Rows.AddRange(rows.Select(TaskInsightProto.From));
        return response;
    }

    public override async Task<V1.ExportProjectInsightsCsvResponse> ExportProjectInsightsCsv(V1.ExportProjectInsightsCsvRequest r, ServerCallContext context)
    {
        var file = await mediator.Send(new ExportProjectInsightsCsvCommand(Project(r.ProjectId), r.Kind, r.GroupBy,
            TaskInsightProto.OptionalId(r.IterationId, "iteration_id"), TaskInsightProto.OptionalDay(r.From, "from"), TaskInsightProto.OptionalDay(r.To, "to")),
            context.CancellationToken);
        return new() { FileId = file.FileId.ToString(), Name = file.Name, Content = Google.Protobuf.ByteString.CopyFrom(file.Content) };
    }

    public override async Task<V1.GetProjectAiResponse> GetProjectAi(V1.GetProjectAiRequest r, ServerCallContext context) =>
        new() { Ai = ProjectAiProto(await mediator.Query(new GetProjectAiQuery(Project(r.ProjectId)), context.CancellationToken)) };

    public override async Task<V1.SetProjectAiResponse> SetProjectAi(V1.SetProjectAiRequest r, ServerCallContext context) =>
        new() { Ai = ProjectAiProto(await mediator.Send(new SetProjectAiCommand(Project(r.ProjectId), TaskInsightProto.OptionalId(r.ConnectionId, "connection_id"),
            r.Model), context.CancellationToken)) };

    public override async Task<V1.GetAiDefaultResponse> GetAiDefault(V1.GetAiDefaultRequest r, ServerCallContext context) =>
        new() { Ai = AiDefaultProto(await mediator.Query(new GetAiDefaultQuery(), context.CancellationToken)) };

    public override async Task<V1.SetAiDefaultResponse> SetAiDefault(V1.SetAiDefaultRequest r, ServerCallContext context) =>
        new() { Ai = AiDefaultProto(await mediator.Send(new SetAiDefaultCommand(TaskInsightProto.OptionalId(r.ConnectionId, "connection_id"), r.Model),
            context.CancellationToken)) };

    private static V1.AiDefault AiDefaultProto(AiDefaultRow ai) =>
        new() { ConnectionId = ai.ConnectionId?.ToString() ?? "", Model = ai.Model ?? "" };

    public override async Task<V1.ListProjectBotJobsResponse> ListProjectBotJobs(V1.ListProjectBotJobsRequest r, ServerCallContext context)
    {
        var response = new V1.ListProjectBotJobsResponse();
        response.Jobs.AddRange((await mediator.Query(new ListProjectBotJobsQuery(Project(r.ProjectId)), context.CancellationToken)).Select(TaskBotProto.From));
        return response;
    }

    public override async Task<V1.SaveProjectBotJobResponse> SaveProjectBotJob(V1.SaveProjectBotJobRequest r, ServerCallContext context) =>
        new() { Job = TaskBotProto.From(await mediator.Send(new SaveProjectBotJobCommand(Project(r.ProjectId), r.Kind, r.Cron, r.Timezone, r.Enabled, r.SettingsJson),
            context.CancellationToken)) };

    public override async Task<V1.RunProjectBotResponse> RunProjectBot(V1.RunProjectBotRequest r, ServerCallContext context) =>
        new() { Run = TaskBotProto.From(await mediator.Send(new RunProjectBotCommand(Project(r.ProjectId), r.Kind), context.CancellationToken)) };

    public override async Task<V1.ListProjectBotRunsResponse> ListProjectBotRuns(V1.ListProjectBotRunsRequest r, ServerCallContext context)
    {
        var response = new V1.ListProjectBotRunsResponse();
        response.Runs.AddRange((await mediator.Query(new ListProjectBotRunsQuery(Project(r.ProjectId)), context.CancellationToken)).Select(TaskBotProto.From));
        return response;
    }

    private static V1.ProjectAi ProjectAiProto(ProjectAiRow ai) =>
        new() { ProjectId = ai.Id.ToString(), ConnectionId = ai.BotConnectionId?.ToString() ?? "", Model = ai.BotModel ?? "" };

    private static ViewQuickFilter Quick(V1.ListProjectItemsRequest r) =>
        new(r.Search, [.. r.Statuses], [.. r.AssigneeIds.Where(a => a != "me").Select(a => ProtoIds.Parse(a, "assignee_ids"))], r.AssigneeIds.Contains("me"),
            [.. r.Labels], [.. r.Priorities], [.. r.IterationIds.Where(i => i != "current").Select(i => ProtoIds.Parse(i, "iteration_ids"))],
            r.IterationIds.Contains("current"), [.. r.ItemTypes], r.DueFrom.Length == 0 ? null : Day(r.DueFrom, "due_from"),
            r.DueTo.Length == 0 ? null : Day(r.DueTo, "due_to"));

    private static DateOnly Day(string value, string field) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var day)
            ? day
            : throw new InvalidArgumentException("VALIDATION_FAILED", $"{field} must be YYYY-MM-DD", new Dictionary<string, string> { [field] = "YYYY-MM-DD" });

    private static V1.TaskSprint ToProto(SprintRow s) => new()
    {
        Id = s.Id.ToString(), ProjectId = s.ProjectId?.ToString() ?? "", Name = s.Name, StartsOn = s.StartsOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        EndsOn = s.EndsOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), State = s.State,
        ClosedAt = s.ClosedAt is { } closed ? Timestamp.FromDateTimeOffset(closed) : null, CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt),
        UpdatedAt = Timestamp.FromDateTimeOffset(s.UpdatedAt), FieldId = s.FieldId?.ToString() ?? "", DurationDays = s.DurationDays,
    };

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static Guid Project(string value) => ProtoIds.Parse(value, "project_id");

    private static TaskItemFields ToFields(V1.UpdateTaskItemRequest r)
    {
        var clear = r.ClearFields.ToHashSet(StringComparer.Ordinal);
        return new TaskItemFields
        {
            Title = r.HasTitle ? r.Title : null, Description = r.HasDescription ? r.Description : null, Status = r.HasStatus ? r.Status : null,
            StatusCategory = r.HasStatusCategory ? r.StatusCategory : null,
            ProjectId = clear.Contains("project_id") ? new(null) : r.HasProjectId ? new(ProtoIds.Parse(r.ProjectId, "project_id")) : null,
            AssigneePersonId = clear.Contains("assignee_person_id") ? new(null)
                : r.HasAssigneePersonId ? new(ProtoIds.Parse(r.AssigneePersonId, "assignee_person_id")) : null,
            Priority = clear.Contains("priority") ? new(null) : r.HasPriority ? new(r.Priority) : null,
            DueAt = clear.Contains("due_at") ? new(null) : r.DueAt is { } due ? new(due.ToDateTimeOffset()) : null,
            EstimateSeconds = clear.Contains("estimate_seconds") ? new(null) : r.HasEstimateSeconds ? new(r.EstimateSeconds) : null,
            StoryPoints = clear.Contains("story_points") ? new(null) : r.HasStoryPoints ? new((decimal)r.StoryPoints) : null,
            Labels = r.Labels is { } labels ? [.. labels.Values] : null,
            SprintId = clear.Contains("sprint_id") ? new(null) : r.HasSprintId ? new(ProtoIds.Parse(r.SprintId, "sprint_id")) : null,
        };
    }

    private static V1.TaskItem ToProto(ItemRow i)
    {
        var item = new V1.TaskItem
        {
            Id = i.Id.ToString(), ProjectId = i.ProjectId?.ToString() ?? "", Key = i.Key, Title = i.Title, Description = i.Description, Status = i.Status,
            StatusCategory = i.StatusCategory, AssigneePersonId = i.AssigneePersonId?.ToString() ?? "", ReporterPersonId = i.ReporterPersonId?.ToString() ?? "",
            Priority = i.Priority ?? "", DueAt = i.DueAt is { } due ? Timestamp.FromDateTimeOffset(due) : null,
            DeletedRemoteAt = i.DeletedRemoteAt is { } gone ? Timestamp.FromDateTimeOffset(gone) : null,
            CreatedAt = Timestamp.FromDateTimeOffset(i.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(i.UpdatedAt), Version = i.Version,
            SprintId = i.SprintId?.ToString() ?? "",
        };
        if (i.EstimateSeconds is { } estimate) item.EstimateSeconds = estimate;
        if (i.StoryPoints is { } points) item.StoryPoints = (double)points;
        item.Labels.AddRange(i.Labels);
        return item;
    }
}

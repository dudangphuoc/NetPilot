using System.Globalization;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Portfolio;
using Copilot.Modules.Tasks.Quality.Portfolio;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksPortfolioGrpcService(IMediator mediator) : V1.TasksPortfolioService.TasksPortfolioServiceBase
{
    public override async Task<V1.ListPortfolioProjectsResponse> ListPortfolioProjects(V1.ListPortfolioProjectsRequest r, ServerCallContext context)
    {
        var response = new V1.ListPortfolioProjectsResponse();
        response.Projects.AddRange((await mediator.Query(new ListPortfolioProjectsQuery(), context.CancellationToken)).Select(p => new V1.PortfolioProject
        {
            ProjectId = p.ProjectId.ToString(), WorkspaceId = p.WorkspaceId.ToString(), Key = p.Key, Name = p.Name, Role = p.Role, Closed = p.ClosedAt is not null,
        }));
        return response;
    }

    public override async Task<V1.ListPortfolioMembersResponse> ListPortfolioMembers(V1.ListPortfolioMembersRequest r, ServerCallContext context)
    {
        var response = new V1.ListPortfolioMembersResponse();
        response.Members.AddRange((await mediator.Query(new ListPortfolioMembersQuery(r.IncludeClosed), context.CancellationToken)).Select(m => new V1.PortfolioMember
        {
            UserId = m.UserId.ToString(), Name = m.Name, Email = m.Email, Status = m.Status, ProjectId = m.ProjectId.ToString(), ProjectKey = m.ProjectKey,
            ProjectName = m.ProjectName, Role = m.Role, AddedAt = Timestamp.FromDateTimeOffset(m.AddedAt),
        }));
        return response;
    }

    public override async Task<V1.BulkInviteResponse> BulkInvite(V1.BulkInviteRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new BulkInviteCommand([.. r.Invitees.Select(i => new PortfolioInvitee(i.Name, i.Email))], Ids(r.ProjectIds, "project_ids"),
            r.Role), context.CancellationToken);
        var response = new V1.BulkInviteResponse();
        response.Applied.AddRange(result.Applied.Select(Entry));
        response.Skipped.AddRange(result.Skipped.Select(Entry));
        return response;
    }

    public override async Task<V1.BulkSetRoleResponse> BulkSetRole(V1.BulkSetRoleRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new BulkSetRoleCommand(Ids(r.UserIds, "user_ids"), Ids(r.ProjectIds, "project_ids"), r.Role), context.CancellationToken);
        var response = new V1.BulkSetRoleResponse();
        response.Applied.AddRange(result.Applied.Select(Entry));
        response.Skipped.AddRange(result.Skipped.Select(Entry));
        return response;
    }

    public override async Task<V1.BulkRemoveResponse> BulkRemove(V1.BulkRemoveRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new BulkRemoveCommand(Ids(r.UserIds, "user_ids"), Ids(r.ProjectIds, "project_ids")), context.CancellationToken);
        var response = new V1.BulkRemoveResponse();
        response.Applied.AddRange(result.Applied.Select(Entry));
        response.Skipped.AddRange(result.Skipped.Select(Entry));
        return response;
    }

    public override async Task<V1.ListPortfolioItemsResponse> ListPortfolioItems(V1.ListPortfolioItemsRequest r, ServerCallContext context)
    {
        var items = await mediator.Query(new ListPortfolioItemsQuery(Ids(r.ProjectIds, "project_ids"), r.Assignee, r.Status, r.Health,
            r.DueBefore?.ToDateTimeOffset(), r.DueAfter?.ToDateTimeOffset(), r.Search, [.. r.Labels], [.. r.Priorities], [.. r.ItemTypes], r.CurrentIteration),
            context.CancellationToken);
        var response = new V1.ListPortfolioItemsResponse();
        response.Items.AddRange(items.Select(i => new V1.PortfolioItem
        {
            Id = i.Id.ToString(), ProjectId = i.ProjectId.ToString(), ProjectKey = i.ProjectKey, Key = i.Key, Title = i.Title, Status = i.Status,
            StatusCategory = i.StatusCategory, AssigneeUserId = i.AssigneeUserId?.ToString() ?? "", AssigneeName = i.AssigneeName ?? "",
            DueAt = i.DueAt is { } due ? Timestamp.FromDateTimeOffset(due) : null, Health = i.Health, UpdatedAt = Timestamp.FromDateTimeOffset(i.UpdatedAt),
            Writable = i.Writable, Labels = { i.Labels }, Priority = i.Priority, Type = i.Type,
        }));
        return response;
    }

    public override async Task<V1.ListMyWorklogsResponse> ListMyWorklogs(V1.ListMyWorklogsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListMyWorklogsQuery(r.From?.ToDateTimeOffset(), r.To?.ToDateTimeOffset()), context.CancellationToken);
        var response = new V1.ListMyWorklogsResponse();
        response.Worklogs.AddRange(rows.Select(w => new V1.MyWorklog
        {
            Id = w.Id.ToString(), ItemId = w.ItemId.ToString(), ProjectId = w.ProjectId.ToString(), ProjectKey = w.ProjectKey, ItemKey = w.ItemKey,
            ItemTitle = w.ItemTitle, Seconds = w.Seconds, StartedAt = Timestamp.FromDateTimeOffset(w.StartedAt), Source = w.Source, Note = w.Note ?? "",
        }));
        return response;
    }

    public override async Task<V1.ListMyActivityResponse> ListMyActivity(V1.ListMyActivityRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListMyActivityQuery(r.Before?.ToDateTimeOffset(), r.Limit), context.CancellationToken);
        var response = new V1.ListMyActivityResponse();
        response.Entries.AddRange(rows.Select(e => new V1.MyActivity
        {
            Id = e.Id.ToString(), ItemId = e.ItemId.ToString(), ProjectId = e.ProjectId.ToString(), ProjectKey = e.ProjectKey, ItemKey = e.ItemKey,
            ItemTitle = e.ItemTitle, Field = e.Field, Old = e.Old ?? "", New = e.New ?? "", Source = e.Source, At = Timestamp.FromDateTimeOffset(e.At),
        }));
        return response;
    }

    public override async Task<V1.GetPortfolioPerformanceResponse> GetPortfolioPerformance(V1.GetPortfolioPerformanceRequest r, ServerCallContext context)
    {
        var data = await mediator.Query(new GetPortfolioPerformanceQuery(Filter(r)), context.CancellationToken);
        var response = new V1.GetPortfolioPerformanceResponse { From = PortfolioPerformanceReader.Date(data.From), To = PortfolioPerformanceReader.Date(data.To) };
        response.Rows.AddRange(data.Rows.Select(x => new V1.PortfolioPerformanceRow
        {
            GroupKey = x.GroupKey, GroupName = x.GroupName, PeriodKey = x.PeriodKey, PeriodStart = x.PeriodStart, Throughput = x.Throughput,
            CycleTimeMedianHours = x.CycleTimeMedianHours, OnTimeRate = x.OnTimeRate, OnTimeSample = x.OnTimeSample, QaRework = x.QaRework,
        }));
        response.Blockers.AddRange(data.Blockers.Select(b => new V1.PortfolioBlockers
        {
            GroupKey = b.GroupKey, GroupName = b.GroupName, OpenBlocked = b.OpenBlocked, MedianAgeDays = b.MedianAgeDays,
        }));
        return response;
    }

    public override async Task<V1.ExportPortfolioPerformanceCsvResponse> ExportPortfolioPerformanceCsv(V1.ExportPortfolioPerformanceCsvRequest r,
        ServerCallContext context)
    {
        var csv = await mediator.Query(new ExportPortfolioPerformanceCsvQuery(Filter(r.Filter ?? new())), context.CancellationToken);
        return new() { FileName = csv.FileName, Content = ByteString.CopyFrom(csv.Content) };
    }

    public override async Task<V1.ExportPortfolioPerformancePdfResponse> ExportPortfolioPerformancePdf(V1.ExportPortfolioPerformancePdfRequest r,
        ServerCallContext context)
    {
        var file = await mediator.Send(new ExportPortfolioPerformancePdfCommand(Filter(r.Filter ?? new())), context.CancellationToken);
        return new() { FileId = file.FileId.ToString(), FileName = file.FileName, ContentType = file.ContentType };
    }

    private static PortfolioPerformanceFilter Filter(V1.GetPortfolioPerformanceRequest r) =>
        new(r.Group, r.Period, Day(r.From, "from"), Day(r.To, "to"), Ids(r.ProjectIds, "project_ids"));

    private static DateOnly? Day(string value, string field) =>
        string.IsNullOrEmpty(value) ? null
        : DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day
        : throw new InvalidArgumentException("VALIDATION_FAILED", $"{field} must be YYYY-MM-DD", new Dictionary<string, string> { [field] = "Must be YYYY-MM-DD" });

    private static List<Guid> Ids(IEnumerable<string> values, string field) => [.. values.Select(v => ProtoIds.Parse(v, field))];

    private static V1.PortfolioBulkEntry Entry(PortfolioBulkEntry e) =>
        new() { ProjectId = e.ProjectId.ToString(), UserId = e.UserId?.ToString() ?? "", Email = e.Email, Reason = e.Reason };
}

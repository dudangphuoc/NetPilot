using Copilot.Cqrs;
using Copilot.Modules.Tasks.Reports.Exports;
using Copilot.Modules.Tasks.Reports.Import;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Modules.Tasks.Reports.Snapshots;
using Copilot.Modules.Tasks.Reports.SprintReports;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Projects;
using Copilot.Modules.Tasks.Reports.Templates;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksReportsGrpcService(IMediator mediator) : V1.TasksReportsService.TasksReportsServiceBase
{
    public override async Task<V1.UploadTaskTemplateResponse> UploadTaskTemplate(V1.UploadTaskTemplateRequest r, ServerCallContext context)
    {
        var ws = Ws(r.WorkspaceId);
        var template = await mediator.Send(new UploadTaskTemplateCommand(ws, r.Name, ProtoIds.Parse(r.FileId, "file_id")), context.CancellationToken);
        var sections = await mediator.Query(new ListTaskTemplateSectionsQuery(ws, template.Id), context.CancellationToken);
        var response = new V1.UploadTaskTemplateResponse { Template = ToProto(template) };
        response.Sections.AddRange(sections.Select(ToProto));
        return response;
    }

    public override async Task<V1.ListTaskTemplatesResponse> ListTaskTemplates(V1.ListTaskTemplatesRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskTemplatesQuery(Ws(r.WorkspaceId)), context.CancellationToken);
        var response = new V1.ListTaskTemplatesResponse();
        response.Templates.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.ListTaskTemplateSectionsResponse> ListTaskTemplateSections(V1.ListTaskTemplateSectionsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskTemplateSectionsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.TemplateId, "template_id")), context.CancellationToken);
        var response = new V1.ListTaskTemplateSectionsResponse();
        response.Sections.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.UpdateTaskTemplateSectionResponse> UpdateTaskTemplateSection(V1.UpdateTaskTemplateSectionRequest r, ServerCallContext context)
    {
        var row = await mediator.Send(new UpdateTaskTemplateSectionCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.TemplateId, "template_id"), r.Key, r.Title, r.Html,
            r.ExpectedVersion > 0 ? r.ExpectedVersion : null), context.CancellationToken);
        return new V1.UpdateTaskTemplateSectionResponse { Section = ToProto(row) };
    }

    public override async Task<V1.PreviewTaskTemplateSectionResponse> PreviewTaskTemplateSection(V1.PreviewTaskTemplateSectionRequest r,
        ServerCallContext context)
    {
        var html = await mediator.Query(new PreviewTaskTemplateSectionQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.TemplateId, "template_id"), r.Key,
            [.. r.ItemIds.Select(id => ProtoIds.Parse(id, "item_ids"))]), context.CancellationToken);
        return new V1.PreviewTaskTemplateSectionResponse { Html = html };
    }

    public override async Task<V1.ExportTaskPdfResponse> ExportTaskPdf(V1.ExportTaskPdfRequest r, ServerCallContext context)
    {
        var file = await mediator.Send(new ExportTaskPdfCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.TemplateId, "template_id"),
            [.. r.ItemIds.Select(id => ProtoIds.Parse(id, "item_ids"))]), context.CancellationToken);
        return new V1.ExportTaskPdfResponse { FileId = file.FileId.ToString(), FileName = file.FileName, ContentType = file.ContentType };
    }

    public override async Task<V1.ExportTaskProjectReportResponse> ExportTaskProjectReport(V1.ExportTaskProjectReportRequest r, ServerCallContext context)
    {
        var file = await mediator.Send(new ExportTaskProjectReportCommand(ProtoIds.Parse(r.ProjectId, "project_id"), r.Kind, Optional(r.IterationId, "iteration_id"),
            Optional(r.ViewId, "view_id"), ProtoIds.Parse(r.TemplateId, "template_id"), [.. r.Labels]), context.CancellationToken);
        return new V1.ExportTaskProjectReportResponse { FileId = file.FileId.ToString(), FileName = file.FileName, ContentType = file.ContentType };
    }

    public override async Task<V1.ListReportLayoutsResponse> ListReportLayouts(V1.ListReportLayoutsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListReportLayoutsQuery(Optional(r.ProjectId, "project_id"), r.TemplatesOnly), context.CancellationToken);
        var response = new V1.ListReportLayoutsResponse();
        response.Layouts.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetReportLayoutResponse> GetReportLayout(V1.GetReportLayoutRequest r, ServerCallContext context) =>
        new() { Layout = ToProto(await mediator.Query(new GetReportLayoutQuery(Optional(r.ProjectId, "project_id"), r.LayoutKey), context.CancellationToken)) };

    public override async Task<V1.SaveReportLayoutResponse> SaveReportLayout(V1.SaveReportLayoutRequest r, ServerCallContext context) =>
        new()
        {
            Layout = ToProto(await mediator.Send(new SaveReportLayoutCommand(Optional(r.ProjectId, "project_id"), r.LayoutKey, r.Name, r.BodyJson, r.IsTemplate),
                context.CancellationToken)),
        };

    public override async Task<V1.DeleteReportLayoutResponse> DeleteReportLayout(V1.DeleteReportLayoutRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteReportLayoutCommand(Optional(r.ProjectId, "project_id"), r.LayoutKey), context.CancellationToken);
        return new V1.DeleteReportLayoutResponse();
    }

    public override async Task<V1.ListReportLayoutPresetsResponse> ListReportLayoutPresets(V1.ListReportLayoutPresetsRequest r, ServerCallContext context)
    {
        var presets = await mediator.Query(new ListReportLayoutPresetsQuery(), context.CancellationToken);
        var response = new V1.ListReportLayoutPresetsResponse();
        response.Presets.AddRange(presets.Select(p => new V1.ReportLayoutPreset { Key = p.Key, Name = p.Name, BodyJson = p.BodyJson }));
        return response;
    }

    public override async Task<V1.RenderReportLayoutResponse> RenderReportLayout(V1.RenderReportLayoutRequest r, ServerCallContext context)
    {
        var rendered = await mediator.Query(new RenderReportLayoutQuery(Optional(r.ProjectId, "project_id"), r.BodyJson, LayoutPeriod.Parse(r.PeriodEnd), r.PeriodDays,
            r.Preview, r.Language), context.CancellationToken);
        var response = new V1.RenderReportLayoutResponse { Html = rendered.Html, Css = rendered.Css };
        response.Warnings.AddRange(rendered.Warnings);
        return response;
    }

    public override async Task<V1.ExportReportLayoutPdfResponse> ExportReportLayoutPdf(V1.ExportReportLayoutPdfRequest r, ServerCallContext context)
    {
        var file = await mediator.Send(new ExportReportLayoutPdfCommand(Optional(r.ProjectId, "project_id"), r.LayoutKey, LayoutPeriod.Parse(r.PeriodEnd),
            r.PeriodDays, r.Snapshot, r.Language), context.CancellationToken);
        var response = new V1.ExportReportLayoutPdfResponse { FileId = file.FileId.ToString(), FileName = file.FileName, ContentType = file.ContentType };
        response.Warnings.AddRange(file.Warnings);
        return response;
    }

    public override async Task<V1.ListReportSnapshotsResponse> ListReportSnapshots(V1.ListReportSnapshotsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListReportSnapshotsQuery(Optional(r.ProjectId, "project_id")), context.CancellationToken);
        var response = new V1.ListReportSnapshotsResponse();
        response.Snapshots.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.SetReportSnapshotPublishedResponse> SetReportSnapshotPublished(V1.SetReportSnapshotPublishedRequest r,
        ServerCallContext context) =>
        new()
        {
            Snapshot = ToProto(await mediator.Send(new SetReportSnapshotPublishedCommand(ProtoIds.Parse(r.SnapshotId, "snapshot_id"), r.Published),
                context.CancellationToken)),
        };

    public override async Task<V1.ImportReportLayoutResponse> ImportReportLayout(V1.ImportReportLayoutRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new ImportReportLayoutCommand(Optional(r.ProjectId, "project_id"), ProtoIds.Parse(r.FileId, "file_id")),
            context.CancellationToken);
        var response = new V1.ImportReportLayoutResponse { BodyJson = result.BodyJson };
        response.Warnings.AddRange(result.Warnings);
        return response;
    }

    public override async Task<V1.GetSprintReportResponse> GetSprintReport(V1.GetSprintReportRequest r, ServerCallContext context) =>
        SprintReportProto.Report(await mediator.Query(new GetSprintReportQuery(ProtoIds.Parse(r.ProjectId, "project_id"), Optional(r.SprintId, "sprint_id")),
            context.CancellationToken));

    public override async Task<V1.SnapshotSprintReportResponse> SnapshotSprintReport(V1.SnapshotSprintReportRequest r, ServerCallContext context) =>
        new()
        {
            Snapshot = ToProto(await mediator.Send(new SnapshotSprintReportCommand(ProtoIds.Parse(r.ProjectId, "project_id"), Optional(r.SprintId, "sprint_id")),
                context.CancellationToken)),
        };

    public override async Task<V1.GetTaskReleaseNoteResponse> GetTaskReleaseNote(V1.GetTaskReleaseNoteRequest r, ServerCallContext context) =>
        new() { Note = await mediator.Query(new GetTaskReleaseNoteQuery(ProtoIds.Parse(r.ItemId, "item_id")), context.CancellationToken) };

    public override async Task<V1.SetTaskReleaseNoteResponse> SetTaskReleaseNote(V1.SetTaskReleaseNoteRequest r, ServerCallContext context) =>
        new() { Note = await mediator.Send(new SetTaskReleaseNoteCommand(ProtoIds.Parse(r.ItemId, "item_id"), r.Note), context.CancellationToken) };

    public override async Task<V1.SetSprintGoalResponse> SetSprintGoal(V1.SetSprintGoalRequest r, ServerCallContext context) =>
        new()
        {
            Goal = await mediator.Send(new SetSprintGoalCommand(ProtoIds.Parse(r.ProjectId, "project_id"), ProtoIds.Parse(r.SprintId, "sprint_id"), r.Goal),
                context.CancellationToken),
        };

    public override async Task<V1.ListReportTemplatesResponse> ListReportTemplates(V1.ListReportTemplatesRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListReportTemplatesQuery(), context.CancellationToken);
        var response = new V1.ListReportTemplatesResponse();
        response.Templates.AddRange(rows.Select(SprintReportProto.Template));
        return response;
    }

    public override async Task<V1.SaveReportTemplateResponse> SaveReportTemplate(V1.SaveReportTemplateRequest r, ServerCallContext context) =>
        new()
        {
            Template = SprintReportProto.Template(await mediator.Send(new SaveReportTemplateCommand(Optional(r.Id, "id"), r.Kind, r.Name, r.ConfigJson),
                context.CancellationToken)),
        };

    public override async Task<V1.DeleteReportTemplateResponse> DeleteReportTemplate(V1.DeleteReportTemplateRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteReportTemplateCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteReportTemplateResponse();
    }

    private static V1.ReportLayout ToProto(LayoutRow l) => new()
    {
        Id = l.Id.ToString(), LayoutKey = l.LayoutKey, Version = l.Version, Name = l.Name, BodyJson = l.Body, IsTemplate = l.IsTemplate,
        Scope = l.ProjectId is null ? "overview" : "project", CreatedAt = Timestamp.FromDateTimeOffset(l.CreatedAt), ProjectId = l.ProjectId?.ToString() ?? "",
    };

    private static V1.ReportSnapshot ToProto(SnapshotRow s) => new()
    {
        Id = s.Id.ToString(), LayoutKey = s.LayoutKey, PeriodStart = LayoutPeriod.Day(s.PeriodStart), PeriodEnd = LayoutPeriod.Day(s.PeriodEnd),
        Published = s.PublishedAt is not null, PublishedAt = s.PublishedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
        CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt),
    };

    private static Guid? Optional(string value, string field) => string.IsNullOrWhiteSpace(value) ? null : ProtoIds.Parse(value, field);

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static V1.TaskTemplate ToProto(TemplateRow t) => new()
    {
        Id = t.Id.ToString(), Name = t.Name, SourceFileId = t.SourceFileId?.ToString() ?? "", SectionCount = t.SectionCount,
        CreatedBy = t.CreatedBy?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(t.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(t.UpdatedAt),
    };

    private static V1.TaskTemplateSection ToProto(SectionRow s) => new()
    {
        Id = s.Id.ToString(), TemplateId = s.TemplateId.ToString(), Key = s.SectionKey, Version = s.Version, Position = s.Position, Kind = s.Kind, Title = s.Title,
        Html = s.Html, CreatedBy = s.CreatedBy?.ToString() ?? "", CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt),
    };
}

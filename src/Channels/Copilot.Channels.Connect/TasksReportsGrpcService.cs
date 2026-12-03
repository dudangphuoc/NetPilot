using Copilot.Cqrs;
using Copilot.Modules.Tasks.Reports.Exports;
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

using System.Globalization;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Quality.Persistence;
using Copilot.Modules.Tasks.Quality.Snapshots;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksQualityGrpcService(IMediator mediator) : V1.TasksQualityService.TasksQualityServiceBase
{
    private const string MonthFormat = "yyyy-MM";

    public override async Task<V1.ListTaskQualityResponse> ListTaskQuality(V1.ListTaskQualityRequest r, ServerCallContext context)
    {
        var list = await mediator.Query(new ListTaskQualityQuery(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.PersonId, "person_id"),
            OptionalMonth(r.FromMonth, "from_month"), OptionalMonth(r.ToMonth, "to_month")), context.CancellationToken);
        var response = new V1.ListTaskQualityResponse { AllPeople = list.AllPeople, OwnPersonId = list.OwnPersonId?.ToString() ?? "",
            Truncated = list.Truncated };
        response.Snapshots.AddRange(list.Snapshots.Select(ToProto));
        return response;
    }

    public override async Task<V1.ComputeTaskQualityResponse> ComputeTaskQuality(V1.ComputeTaskQualityRequest r, ServerCallContext context)
    {
        var done = await mediator.Send(new ComputeTaskQualityCommand(Ws(r.WorkspaceId), Month(r.Month, "month")), context.CancellationToken);
        return new V1.ComputeTaskQualityResponse
        {
            Month = Format(done.Month), Snapshots = done.Snapshots, People = done.People, ComputedAt = Timestamp.FromDateTimeOffset(done.ComputedAt),
        };
    }

    public override async Task<V1.DeleteTaskQualityResponse> DeleteTaskQuality(V1.DeleteTaskQualityRequest r, ServerCallContext context)
    {
        var deleted = await mediator.Send(new DeleteTaskQualityCommand(Ws(r.WorkspaceId), Month(r.BeforeMonth, "before_month")), context.CancellationToken);
        return new V1.DeleteTaskQualityResponse { Deleted = deleted };
    }

    public override async Task<V1.ExportTaskQualityPdfResponse> ExportTaskQualityPdf(V1.ExportTaskQualityPdfRequest r, ServerCallContext context)
    {
        var file = await mediator.Send(new ExportTaskQualityPdfCommand(Ws(r.WorkspaceId), ProtoIds.ParseOptional(r.PersonId, "person_id"),
            OptionalMonth(r.FromMonth, "from_month"), OptionalMonth(r.ToMonth, "to_month"), r.Labels.ToDictionary(StringComparer.Ordinal)),
            context.CancellationToken);
        return new V1.ExportTaskQualityPdfResponse { FileId = file.FileId.ToString(), FileName = file.FileName, ContentType = file.ContentType };
    }

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static DateOnly? OptionalMonth(string value, string field) => string.IsNullOrEmpty(value) ? null : Month(value, field);

    private static DateOnly Month(string value, string field) =>
        DateOnly.TryParseExact(value, MonthFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var month) ? month
            : throw new InvalidArgumentException("VALIDATION_FAILED", $"{field} must be YYYY-MM", new Dictionary<string, string> { [field] = "Must be YYYY-MM" });

    private static string Format(DateOnly month) => month.ToString(MonthFormat, CultureInfo.InvariantCulture);

    private static V1.TaskQualitySnapshot ToProto(SnapshotRow s) => new()
    {
        PersonId = s.PersonId.ToString(), Month = Format(s.Month), Metric = s.Metric, Value = (double)s.Value, Sample = s.Sample,
        ComputedAt = Timestamp.FromDateTimeOffset(s.ComputedAt),
    };
}

using System.Globalization;
using Copilot.Modules.Tasks.Views;
using Google.Protobuf.WellKnownTypes;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public static class TaskViewProto
{
    public static V1.ProjectView From(ProjectView v)
    {
        var c = v.Config;
        var config = new V1.ProjectViewConfig
        {
            Filter = c.Filter ?? "", Sort = c.Sort ?? "", GroupBy = c.GroupBy ?? "", ColumnField = c.ColumnField ?? "", StartField = c.StartField ?? "",
            TargetField = c.TargetField ?? "", Zoom = c.Zoom ?? "",
        };
        config.VisibleFields.AddRange(c.VisibleFields ?? []);
        return new V1.ProjectView
        {
            Id = v.Row.Id.ToString(), ProjectId = v.Row.ProjectId.ToString(), Name = v.Row.Name, Layout = v.Row.Layout, Position = v.Row.Position,
            Config = config, CreatedAt = Timestamp.FromDateTimeOffset(v.Row.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(v.Row.UpdatedAt),
        };
    }

    public static ViewConfig? Config(V1.ProjectViewConfig? c) => c is null
        ? null
        : new(c.Filter, c.Sort, c.GroupBy, c.ColumnField, [.. c.VisibleFields], c.StartField, c.TargetField, c.Zoom);

    public static string Day(DateOnly? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
}

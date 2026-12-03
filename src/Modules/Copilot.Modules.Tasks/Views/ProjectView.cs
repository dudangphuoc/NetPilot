namespace Copilot.Modules.Tasks.Views;

public sealed record ProjectView(ViewRow Row, ViewConfig Config)
{
    public static ProjectView From(ViewRow row) => new(row, ViewJsonContext.Read(row.Config));
}

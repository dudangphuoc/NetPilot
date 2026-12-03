namespace Copilot.Modules.Tasks.Views;

public static class ViewLayouts
{
    public const string Table = "table";
    public const string Board = "board";
    public const string Roadmap = "roadmap";

    public static bool IsValid(string layout) => layout is Table or Board or Roadmap;
}

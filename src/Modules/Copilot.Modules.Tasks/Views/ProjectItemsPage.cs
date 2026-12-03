namespace Copilot.Modules.Tasks.Views;

public sealed record ProjectItemsPage(ProjectView View, List<ProjectItemGroup> Groups, int? NextPage);

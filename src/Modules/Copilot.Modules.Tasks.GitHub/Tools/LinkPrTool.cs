using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.Plugin;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.GitHub.Tools;

public static class LinkPrTool
{
    public static AIFunction Create(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string task, string repo, int number, CancellationToken ct, string project = "") =>
            await runner.RunProjectAsync(args, project, async (_, m, p) =>
            {
                var item = await ProjectTaskRefs.TaskAsync(m, p, task, ct);
                var name = repo.Trim();
                var repos = await m.Query(new ListTaskGitHubReposQuery(p.WorkspaceId), ct);
                var target = repos.FirstOrDefault(r => r.Id.ToString() == name || string.Equals($"{r.Owner}/{r.Name}", name, StringComparison.OrdinalIgnoreCase))
                    ?? throw ProjectTaskRefs.Invalid("repo", $"No connected repo '{name}'; known: {string.Join(", ", repos.Select(r => $"{r.Owner}/{r.Name}"))}");
                var prs = await m.Send(new LinkTaskPrCommand(p.WorkspaceId, item.Id, target.Id, number), ct);
                return new JsonObject
                {
                    ["task"] = item.Key,
                    ["pull_requests"] = new JsonArray([.. prs.Select(r => (JsonNode?)new JsonObject
                    {
                        ["repo"] = $"{r.Owner}/{r.Name}", ["number"] = r.Number, ["title"] = r.Title, ["state"] = r.State, ["url"] = r.Url,
                    })]),
                };
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "link_pr", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = ProjectTaskTools.SideEffect,
            Description = "Link a GitHub pull request to a task. repo is owner/name of a repo connected to the project; number is the PR number. "
                + "task is a task id or key; project is a project id or key (from list_projects).",
        });
}

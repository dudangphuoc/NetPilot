using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Plugin;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.Jira.Global;

public static class PullJiraIssueTool
{
    public static AIFunction Create(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string keys, CancellationToken ct, string project = "") =>
            await runner.RunProjectAsync(args, project, async (_, m, p) =>
            {
                var r = await m.Send(new PullJiraIssuesCommand(null, p.Id, keys), ct);
                return new JsonObject
                {
                    ["requested"] = r.Requested, ["created"] = r.Created, ["updated"] = r.Updated, ["unchanged"] = r.Unchanged, ["failed"] = r.Failed,
                    ["missing"] = r.Missing, ["error"] = r.Error,
                };
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "pull_jira_issue", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = ProjectTaskTools.SideEffect,
            Description = "Pull Jira issues by key (comma-separated, e.g. ABC-12) into the project through the Jira connection bound to it; needs the write role. "
                + "project is a project id or key (from list_projects).",
        });
}

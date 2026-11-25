using AgentGovernance;

// S13: Microsoft.AgentGovernance 4.0 kernel loading agentic-assistant's enforce policy, evaluating tool calls in AOT.
var kernel = new GovernanceKernel(new GovernanceOptions { EnableAudit = true, PolicyPaths = { args[0] } });
var events = 0;
kernel.OnAllEvents(_ => events++);
string[] tools = ["delete_task", "commit_and_push", "fetch_webpage", "get_weather"];
foreach (var t in tools)
{
    var r = kernel.EvaluateToolCall("did:mesh:spike", t, new Dictionary<string, object> { ["url_in_allowlist"] = "false" });
    Console.WriteLine($"[eval] {t,-16} allowed={r.Allowed} action={r.PolicyDecision?.Action} rule={r.PolicyDecision?.MatchedRule}");
}
Console.WriteLine($"[events] {events}");
return 0;

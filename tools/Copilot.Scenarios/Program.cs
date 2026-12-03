using Copilot.Scenarios;

var options = ScenarioOptions.Parse(args);
var scenarios = new List<Scenario>(HarnessScenarios.All(options.PromptsRoot));
await using var db = options.Postgres is { } pg ? await ScratchDatabase.CreateAsync(pg, options.DbRoot) : null;
if (db is not null)
{
    scenarios.AddRange(IdentityScenarios.All(db));
    scenarios.AddRange(ProviderScenarios.All(db));
    scenarios.AddRange(AgentScenarios.All(db));
    scenarios.AddRange(RunScenarios.All(db, Path.Combine(options.PromptsRoot ?? ".", "..", "policies")));
}
if (options.ServerUrl is { } url && options.ApiKey is { } key) scenarios.AddRange(GrpcScenarios.All(url, key, options.KnowledgeDir));
var results = new List<ScenarioResult>();
foreach (var scenario in scenarios.Where(s => options.Only is not { Length: > 0 } only || only.Any(p => s.Name.StartsWith(p, StringComparison.Ordinal)))) results.Add(await scenario.RunAsync());
foreach (var r in results) Console.WriteLine($"{(r.Passed ? "PASS" : "FAIL")} {r.Name}{(r.Passed ? "" : " — " + r.Detail)}");
Console.WriteLine($"{results.Count(r => r.Passed)}/{results.Count} passed");
return results.All(r => r.Passed) ? 0 : 1;

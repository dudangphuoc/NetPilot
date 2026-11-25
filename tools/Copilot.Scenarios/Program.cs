using Copilot.Scenarios;

var promptsRoot = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
var results = new List<ScenarioResult>();
foreach (var scenario in HarnessScenarios.All(promptsRoot))
    results.Add(await scenario.RunAsync());
foreach (var r in results) Console.WriteLine($"{(r.Passed ? "PASS" : "FAIL")} {r.Name}{(r.Passed ? "" : " — " + r.Detail)}");
Console.WriteLine($"{results.Count(r => r.Passed)}/{results.Count} passed");
return results.All(r => r.Passed) ? 0 : 1;

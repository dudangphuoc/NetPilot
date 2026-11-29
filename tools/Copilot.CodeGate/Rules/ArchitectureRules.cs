using Copilot.CodeGate.Architecture;

namespace Copilot.CodeGate.Rules;

public static class ArchitectureRules
{
    public static IEnumerable<Finding> Check(RepoFiles repo)
    {
        var manifest = ModuleManifest.Load(repo);
        var references = ModuleGraph.Build(repo, manifest);
        foreach (var edge in references.Where(r => !manifest.Allows(r.From, r.To)).Select(r => (r.From, r.To)).Distinct())
            yield return new("CPARCH001", $"{edge.From}->{edge.To}", $"{edge.From} -> {edge.To}", "dependency goes up a layer or is not declared in modules.json");
        foreach (var call in references.Where(r => r.Kind == "sql" && !manifest.Exposes(r.To, r.Target)).Select(r => (r.From, r.To, r.Target)).Distinct())
            yield return new("CPARCH002", $"{call.From}->{call.To}.{call.Target}", $"{call.From} -> {call.To}", $"calls {call.To} SQL method {call.Target}");
    }
}

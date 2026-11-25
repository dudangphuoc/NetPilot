using System.Text.Json.Nodes;
using Copilot.Harness;

namespace Copilot.Scenarios;

/// <summary>Template renderer checks: syntax subset and the real agentic-assistant prompt library.</summary>
public static class TemplateScenarios
{
    public static Task<string?> Subset()
    {
        var r = new TemplateRenderer(new Dictionary<string, string> { ["p/greet"] = "Chào {{name}}" });
        var data = JsonNode.Parse("""{"name":"An","items":["a","b"],"flag":false,"o":{"x":"<b>"}}""");
        var output = r.Render("{{> p/greet}}|{{#each items}}{{@index}}={{this}},{{/each}}|{{#if flag}}y{{else}}n{{/if}}|{{o.x}}|{{{o.x}}}|{{! note }}{{missing}}.", data);
        return Task.FromResult(output == "Chào An|0=a,1=b,|n|<b>|<b>|." ? null : $"got '{output}'");
    }

    public static Task<string?> RenderLibrary(string root)
    {
        var partials = Directory.EnumerateFiles(root, "*.hbs", SearchOption.AllDirectories)
            .Where(f => !f.Contains("/roles/", StringComparison.Ordinal))
            .ToDictionary(f => Path.GetRelativePath(root, f).Replace(".hbs", "", StringComparison.Ordinal), File.ReadAllText);
        var renderer = new TemplateRenderer(partials);
        var data = JsonNode.Parse("""{"task":{"description":"Thêm API xuất báo cáo","title":"Báo cáo"},"retrieval":{"items":[{"text":"ADR-7"}]}}""");
        var failures = new List<string>();
        var rendered = 0;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "roles"), "*.hbs"))
        {
            try
            {
                var output = renderer.Render(File.ReadAllText(file), data);
                rendered++;
                if (output.Contains("{{", StringComparison.Ordinal)) failures.Add($"{Path.GetFileName(file)}: unrendered tag");
                if (File.ReadAllText(file).Contains("{{task.description}}", StringComparison.Ordinal) && !output.Contains("Thêm API xuất báo cáo", StringComparison.Ordinal))
                    failures.Add($"{Path.GetFileName(file)}: task.description missing");
            }
            catch (Exception e) { failures.Add($"{Path.GetFileName(file)}: {e.Message}"); }
        }
        return Task.FromResult(failures.Count == 0 && rendered > 0 ? null : $"rendered {rendered}; {string.Join("; ", failures.Take(4))}");
    }
}

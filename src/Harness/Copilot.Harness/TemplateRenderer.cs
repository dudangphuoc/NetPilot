using System.Text;
using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Handlebars subset (C-12): {{path}}, {{{path}}}, {{#if}}/{{else}}, {{#each}} (this, @index), {{> partial}},
/// {{! }}. No HTML escaping: output is a prompt, not markup.</summary>
public sealed partial class TemplateRenderer(IReadOnlyDictionary<string, string> partials) : ITemplateRenderer
{
    private const int MaxPartialDepth = 8;

    public TemplateRenderer() : this(new Dictionary<string, string>())
    {
    }

    public string Render(string template, JsonNode? data, IReadOnlyDictionary<string, string> extra)
    {
        if (extra.Count == 0) return Render(template, data);
        var merged = new Dictionary<string, string>(partials);
        foreach (var (k, v) in extra) merged[k] = v;
        return new TemplateRenderer(merged).Render(template, data);
    }

    /// <summary>Null when the template parses; otherwise the syntax error.</summary>
    public static string? CheckSyntax(string template)
    {
        try { Parse(template); return null; }
        catch (Exception e) when (e is FormatException or InvalidOperationException) { return e.Message; }
    }

    public string Render(string template, JsonNode? data)
    {
        var sb = new StringBuilder(template.Length);
        RenderNodes(Parse(template), new Scope(data, null, -1), sb, 0);
        return sb.ToString();
    }

    private void RenderNodes(List<TemplateNode> nodes, Scope scope, StringBuilder sb, int depth)
    {
        foreach (var node in nodes)
        {
            switch (node.Kind)
            {
                case TemplateNodeKind.Text: sb.Append(node.Value); break;
                case TemplateNodeKind.Value: sb.Append(Stringify(scope.Lookup(node.Value))); break;
                case TemplateNodeKind.If: RenderNodes(IsTruthy(scope.Lookup(node.Value)) ? node.Children : node.Else, scope, sb, depth); break;
                case TemplateNodeKind.Each: RenderEach(node, scope, sb, depth); break;
                case TemplateNodeKind.Partial: RenderPartial(node.Value, scope, sb, depth); break;
            }
        }
    }

    private void RenderEach(TemplateNode node, Scope scope, StringBuilder sb, int depth)
    {
        var items = scope.Lookup(node.Value) as JsonArray;
        if (items is null || items.Count == 0)
        {
            RenderNodes(node.Else, scope, sb, depth);
            return;
        }
        for (var i = 0; i < items.Count; i++) RenderNodes(node.Children, new Scope(items[i], scope, i), sb, depth);
    }

    private void RenderPartial(string name, Scope scope, StringBuilder sb, int depth)
    {
        if (depth >= MaxPartialDepth) throw new InvalidOperationException($"Partial nesting deeper than {MaxPartialDepth} at '{name}'");
        if (!partials.TryGetValue(name, out var partial)) throw new KeyNotFoundException($"Partial '{name}' is not registered");
        RenderNodes(Parse(partial), scope, sb, depth + 1);
    }

    private static bool IsTruthy(JsonNode? node) => node switch
    {
        null => false,
        JsonArray a => a.Count > 0,
        JsonObject => true,
        JsonValue v when v.TryGetValue<bool>(out var b) => b,
        JsonValue v when v.TryGetValue<string>(out var s) => s.Length > 0,
        JsonValue v when v.TryGetValue<double>(out var d) => d != 0,
        _ => true,
    };

    private static string Stringify(JsonNode? node) => node switch
    {
        null => "",
        JsonValue v when v.TryGetValue<string>(out var s) => s,
        _ => node.ToJsonString(HarnessJson.Text.Options),
    };
}

using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Renders a prompt template (Handlebars subset, C-12) against JSON data.</summary>
public interface ITemplateRenderer
{
    string Render(string template, JsonNode? data);

    /// <summary>Renders with extra partials (an agent's workspace templates) on top of the registered ones.</summary>
    string Render(string template, JsonNode? data, IReadOnlyDictionary<string, string> partials);
}

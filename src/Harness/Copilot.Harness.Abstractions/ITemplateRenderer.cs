using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Renders a prompt template (Handlebars subset, C-12) against JSON data.</summary>
public interface ITemplateRenderer
{
    string Render(string template, JsonNode? data);
}

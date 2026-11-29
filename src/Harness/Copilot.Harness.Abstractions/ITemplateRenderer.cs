using System.Text.Json.Nodes;

namespace Copilot.Harness;

public interface ITemplateRenderer
{
    string Render(string template, JsonNode? data);

    string Render(string template, JsonNode? data, IReadOnlyDictionary<string, string> partials);
}

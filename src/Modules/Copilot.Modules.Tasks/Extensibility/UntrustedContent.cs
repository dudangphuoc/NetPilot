using System.Text.Json.Nodes;

namespace Copilot.Modules.Tasks.Extensibility;

public static class UntrustedContent
{
    public const string Trust = "untrusted";

    private const string OpenTag = "<untrusted_content";
    private const string CloseTag = "</untrusted_content";

    public static JsonObject Wrap(string source, string notice, JsonNode content) => new()
    {
        ["trust"] = Trust, ["source"] = source, ["notice"] = notice, ["content"] = content,
    };

    public static string Tag(string source, string text) => $"{OpenTag} source=\"{source}\">\n{Neutralize(text)}\n{CloseTag}>";

    public static string Neutralize(string text) =>
        text.Replace(CloseTag, "&lt;/untrusted_content", StringComparison.OrdinalIgnoreCase)
            .Replace(OpenTag, "&lt;untrusted_content", StringComparison.OrdinalIgnoreCase);
}

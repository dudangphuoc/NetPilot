using System.Text;
using System.Text.RegularExpressions;
using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Context;

public static partial class ContextRules
{
    public const int MaxContentBytes = 262_144;
    public const int MaxTitle = 200;
    public const int MaxDescription = 2000;
    public const int MaxSummary = 2000;
    public const int MaxItemsPerPack = 5000;
    public const int MaxPacks = 100;
    public const int MaxQuery = 2000;

    public static void RequirePack(string name, string title, string description, string mcpServer)
    {
        var fields = new Dictionary<string, string>();
        if (!ContextUri.IsPackName(name)) fields["name"] = "Lowercase letters, digits and '-', 1-64 characters, starting with a letter or digit";
        if (title.Length > MaxTitle) fields["title"] = $"At most {MaxTitle} characters";
        if (description.Length > MaxDescription) fields["description"] = $"At most {MaxDescription} characters";
        if (mcpServer.Length > 0 && !McpServer().IsMatch(mcpServer)) fields["mcp_server"] = "Empty or an MCP server name: lowercase letters, digits and '-', at most 24 characters";
        if (fields.Count > 0) throw new ValidationException(fields);
    }

    public static void RequireItem(string path, string? kind, string? title, string? summary, string content)
    {
        var fields = new Dictionary<string, string>();
        if (!ContextUri.IsPath(path)) fields["path"] = "1-512 characters, no control characters or '\\', not starting with '/', no '.' or '..' segments";
        if (!string.IsNullOrEmpty(kind) && Array.IndexOf(ContextKinds.All, kind) < 0) fields["kind"] = "One of " + string.Join(", ", ContextKinds.All);
        if (title is { Length: > MaxTitle }) fields["title"] = $"At most {MaxTitle} characters";
        else if (title is not null && title.Any(char.IsControl)) fields["title"] = "One line without control characters";
        if (summary is { Length: > MaxSummary }) fields["summary"] = $"At most {MaxSummary} characters";
        else if (summary is not null && summary.Any(char.IsControl)) fields["summary"] = "One line without control characters";
        if (fields.Count > 0) throw new ValidationException(fields);
        if (Encoding.UTF8.GetByteCount(content) > MaxContentBytes) throw Limit($"content: at most {MaxContentBytes} bytes of UTF-8");
    }

    public static void RequireLayer(string layer)
    {
        if (Array.IndexOf(ContextLayers.All, layer) < 0)
            throw new ValidationException(new Dictionary<string, string> { ["layer"] = "One of " + string.Join(", ", ContextLayers.All) });
    }

    public static void RequireQuery(string query, string field = "query")
    {
        if (query.Length > MaxQuery) throw Invalid(field, $"At most {MaxQuery} characters");
    }

    public static string Flatten(string text) =>
        string.Join(' ', new string([.. text.Select(c => char.IsControl(c) ? ' ' : c)]).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public static int SafeEnd(string text, int end) =>
        end > 0 && end < text.Length && char.IsHighSurrogate(text[end - 1]) && char.IsLowSurrogate(text[end]) ? end - 1 : end;

    public static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string> { [field] = message });

    public static InvalidArgumentException Limit(string message) => new("KNOWLEDGE_CONTEXT_LIMIT", message);

    public static NotFoundException NotFound() => new("KNOWLEDGE_CONTEXT_NOT_FOUND", "No such context pack or item");

    public static ConflictException NameTaken() => new("KNOWLEDGE_CONTEXT_NAME_TAKEN", "Another context pack here already has this name");

    public static ConflictException PathTaken() => new("KNOWLEDGE_CONTEXT_PATH_TAKEN", "Another item in this pack already has this path");

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,23}\\z")]
    private static partial Regex McpServer();
}

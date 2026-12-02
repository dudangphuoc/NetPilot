namespace Copilot.Modules.Knowledge.Context;

public static class ContextSummary
{
    public static ContextDigest Build(string path, string content, int summaryTokens)
    {
        var front = ContextFrontMatter.Parse(content);
        var summary = Field(front, "description") ?? FirstParagraph(front.Body) ?? FirstHeading(front.Body) ?? "";
        var max = Math.Min(Math.Max(1, summaryTokens) * 3, ContextRules.MaxSummary - 1);
        return new(Clip(ContextRules.Flatten(Title(path, front)), ContextRules.MaxTitle), Kind(path, front), Cut(ContextRules.Flatten(summary), max));
    }

    public static string Kind(string path, ContextFrontMatter front)
    {
        if (Field(front, "kind")?.ToLowerInvariant() is { } declared && Array.IndexOf(ContextKinds.All, declared) >= 0) return declared;
        var segments = path.ToLowerInvariant().Split('/');
        var file = segments[^1];
        var dirs = segments[..^1];
        if (file == "skill.md" && Array.IndexOf(segments, "skills") >= 0) return ContextKinds.Skill;
        if (Array.IndexOf(dirs, "agents") >= 0) return ContextKinds.Agent;
        if (Array.IndexOf(dirs, "hooks") >= 0) return ContextKinds.Hook;
        if (Array.IndexOf(dirs, "styles") >= 0 || Array.IndexOf(dirs, "output-styles") >= 0) return ContextKinds.Style;
        if (dirs.Length > 0 && dirs[0] == "tools") return ContextKinds.Tool;
        if (file is "claude.md" or "agents.md" || Array.IndexOf(dirs, "rules") >= 0) return ContextKinds.Rule;
        return ContextKinds.Doc;
    }

    private static string Title(string path, ContextFrontMatter front)
    {
        if (Field(front, "name") is { } name) return name;
        foreach (var line in front.Body.Split('\n'))
            if (line.StartsWith("# ", StringComparison.Ordinal) && line[2..].Trim() is { Length: > 0 } heading) return heading;
        var segments = path.Split('/');
        if (segments.Length > 1 && segments[^1].Equals("SKILL.md", StringComparison.OrdinalIgnoreCase)) return segments[^2];
        var file = segments[^1];
        var dot = file.LastIndexOf('.');
        return dot > 0 ? file[..dot] : file;
    }

    private static string? Field(ContextFrontMatter front, string key) =>
        front.Fields.TryGetValue(key, out var value) && value.Trim().Length > 0 ? value.Trim() : null;

    private static string? FirstParagraph(string body)
    {
        foreach (var block in body.Split("\n\n"))
        {
            var lines = block.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (lines.Count == 0 || lines[0].StartsWith('#') || lines[0].StartsWith("```", StringComparison.Ordinal)) continue;
            return string.Join(' ', lines);
        }
        return null;
    }

    private static string? FirstHeading(string body) =>
        body.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith('#')) is { } line && line.TrimStart('#').Trim() is { Length: > 0 } text ? text : null;

    private static string Cut(string text, int max)
    {
        if (text.Length <= max) return text;
        var cut = text[..ContextRules.SafeEnd(text, max)];
        var space = cut.LastIndexOf(' ');
        return (space > 0 ? cut[..space] : cut).TrimEnd() + "…";
    }

    private static string Clip(string text, int max) => text.Length <= max ? text : text[..ContextRules.SafeEnd(text, max)];
}

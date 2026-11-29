namespace Copilot.CodeGate;

public sealed class RepoFiles(string root)
{
    public string Root { get; } = root;

    public string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    public IEnumerable<string> Under(string directory, string pattern) =>
        Directory.Exists(Path.Combine(Root, directory))
            ? Directory.EnumerateFiles(Path.Combine(Root, directory), pattern, SearchOption.AllDirectories).Where(IsSource).Order(StringComparer.Ordinal)
            : [];

    public IEnumerable<string> HandWrittenCSharp() => [.. Under("src", "*.cs"), .. Under("tools", "*.cs")];

    public IEnumerable<string> AllCSharp() =>
        new[] { "src", "tools", "samples" }.Where(d => Directory.Exists(Path.Combine(Root, d)))
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(Root, d), "*.cs", SearchOption.AllDirectories))
            .Where(p => !p.Contains("/bin/", StringComparison.Ordinal) && !p.Contains("/obj/", StringComparison.Ordinal)
                && !p.Contains("/tools/prototypes/out/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    private static bool IsSource(string path) =>
        !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal)
        && !path.Contains("/node_modules/", StringComparison.Ordinal)
        && !path.Contains("/tools/prototypes/", StringComparison.Ordinal);
}

using System.Diagnostics;
using System.Xml.Linq;

namespace Copilot.CodeGate.Rules;

public static class SolutionRules
{
    private const string Rule = "CPSLN001";
    private const string Solution = "Copilot.slnx";
    private static readonly string[] Excluded = ["tools/prototypes/", ".claude/"];
    private static readonly string[] Generated = ["/bin/", "/obj/", "/node_modules/"];

    public static IEnumerable<Finding> Check(RepoFiles repo)
    {
        var slnx = Path.Combine(repo.Root, Solution);
        if (!File.Exists(slnx))
        {
            yield return new(Rule, Solution, Solution, "solution file is missing");
            yield break;
        }
        var listed = XDocument.Load(slnx).Descendants("Project")
            .Select(p => ((string?)p.Attribute("Path") ?? "").Replace('\\', '/'))
            .Where(p => p.Length > 0).ToHashSet(StringComparer.Ordinal);
        foreach (var path in listed.Order(StringComparer.Ordinal).Where(p => !File.Exists(Path.Combine(repo.Root, p))))
            yield return new(Rule, path, Solution, $"{path} is listed but does not exist");
        foreach (var path in Projects(repo).Where(p => !listed.Contains(p)))
            yield return new(Rule, path, path, $"project is not in {Solution}");
    }

    private static IEnumerable<string> Projects(RepoFiles repo) =>
        (Tracked(repo.Root) ?? Walk(repo))
            .Where(p => !Excluded.Any(e => p.StartsWith(e, StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal);

    private static IEnumerable<string> Walk(RepoFiles repo) =>
        Directory.EnumerateFiles(repo.Root, "*.csproj", SearchOption.AllDirectories)
            .Select(repo.Relative)
            .Where(p => !Generated.Any(g => ("/" + p).Contains(g, StringComparison.Ordinal)));

    private static string[]? Tracked(string root)
    {
        if (!Path.Exists(Path.Combine(root, ".git"))) return null;
        var start = new ProcessStartInfo("git", ["-C", root, "ls-files", "-z", "--", "*.csproj"])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        try
        {
            using var git = Process.Start(start);
            if (git is null) return null;
            var output = git.StandardOutput.ReadToEnd();
            git.WaitForExit();
            return git.ExitCode == 0 ? output.Split('\0', StringSplitOptions.RemoveEmptyEntries) : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}

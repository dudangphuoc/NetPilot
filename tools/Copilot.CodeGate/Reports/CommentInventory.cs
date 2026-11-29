using System.Text;
using Copilot.CodeGate.Comments;

namespace Copilot.CodeGate.Reports;

public static class CommentInventory
{
    public static void Write(RepoFiles repo, string path)
    {
        var csv = new StringBuilder("file,line,placement,documentation,symbol,lines,longest,spec_reference,text\n");
        foreach (var c in CommentScanner.Scan(repo))
            csv.Append($"{c.File},{c.Line},{c.Placement},{c.IsDocumentation},{c.Symbol},{c.LineCount},{c.LongestLine},{c.HasSpecReference},{Quote(c.Text)}\n");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, csv.ToString());
    }

    private static string Quote(string text) => $"\"{text.Replace("\"", "\"\"").Replace("\r", "")}\"";
}

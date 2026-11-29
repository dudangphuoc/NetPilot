using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Copilot.CodeGate.Comments;

public static class CommentStripper
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    public static int StripAll(RepoFiles repo) => repo.AllCSharp().Count(Strip);

    private static bool Strip(string file)
    {
        var bytes = File.ReadAllBytes(file);
        var bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var text = Encoding.UTF8.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
        var root = CSharpSyntaxTree.ParseText(text, ParseOptions, file).GetRoot();
        var spans = root.DescendantTrivia(descendIntoTrivia: false).Where(CommentScanner.IsComment).Select(t => t.FullSpan).ToList();
        if (spans.Count == 0) return false;
        var result = Remove(text, spans);
        var encoding = new UTF8Encoding(bom);
        File.WriteAllBytes(file, [.. encoding.GetPreamble(), .. encoding.GetBytes(result)]);
        return true;
    }

    private static string Remove(string text, List<TextSpan> spans)
    {
        var sb = new StringBuilder(text);
        foreach (var span in spans.OrderByDescending(s => s.Start))
        {
            var (start, end) = Widen(text, span.Start, span.End);
            sb.Remove(start, end - start);
        }
        return sb.ToString().TrimStart('\r', '\n');
    }

    private static (int Start, int End) Widen(string text, int start, int end)
    {
        var lineStart = start;
        while (lineStart > 0 && text[lineStart - 1] is ' ' or '\t') lineStart--;
        var lineEnd = end;
        while (lineEnd < text.Length && text[lineEnd] is ' ' or '\t') lineEnd++;
        var ownLine = (lineStart == 0 || text[lineStart - 1] == '\n') && (lineEnd == text.Length || text[lineEnd] is '\r' or '\n' || text[end - 1] == '\n');
        if (!ownLine) return (lineStart, end);
        if (text[end - 1] == '\n') return (lineStart, end);
        if (lineEnd < text.Length && text[lineEnd] == '\r') lineEnd++;
        if (lineEnd < text.Length && text[lineEnd] == '\n') lineEnd++;
        return (lineStart, lineEnd);
    }
}

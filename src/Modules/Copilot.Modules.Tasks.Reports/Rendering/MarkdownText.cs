using System.Buffers;
using System.Text;

namespace Copilot.Modules.Tasks.Reports.Rendering;

public static class MarkdownText
{
    private static readonly SearchValues<char> Special = SearchValues.Create("\\`*_{}[]()<>#+-.!|~&\"'=:");

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length + 16);
        foreach (var c in value)
        {
            if (c is '\r' or '\n') sb.Append(' ');
            else if (Special.Contains(c)) sb.Append('\\').Append(c);
            else sb.Append(c);
        }
        return sb.ToString();
    }
}

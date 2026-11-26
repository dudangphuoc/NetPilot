using System.Text;

namespace Copilot.Modules.Knowledge.Ingestion;

/// <summary>Splits extracted text into ~MaxChars chunks on paragraph, then sentence boundaries, with an overlap so a
/// fact cut in two still appears whole in one chunk.</summary>
public static class TextChunker
{
    public const int MaxChars = 1800;
    public const int Overlap = 200;

    public static List<string> Split(string text)
    {
        var parts = text.Replace("\r", "", StringComparison.Ordinal).Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(p => p.Length <= MaxChars ? [p] : Sentences(p));
        var chunks = new List<string>();
        var current = new StringBuilder();
        foreach (var part in parts)
        {
            if (current.Length > 0 && current.Length + part.Length + 2 > MaxChars)
            {
                chunks.Add(current.ToString());
                var tail = current.ToString()[Math.Max(0, current.Length - Overlap)..];
                current.Clear().Append(tail).Append("\n\n");
            }
            current.Append(part).Append("\n\n");
        }
        if (current.ToString().Trim().Length > 0) chunks.Add(current.ToString().Trim());
        return [.. chunks.Select(c => c.Trim()).Where(c => c.Length > 0)];
    }

    private static IEnumerable<string> Sentences(string paragraph)
    {
        for (var i = 0; i < paragraph.Length; i += MaxChars - Overlap)
            yield return paragraph[i..Math.Min(paragraph.Length, i + MaxChars)];
    }
}

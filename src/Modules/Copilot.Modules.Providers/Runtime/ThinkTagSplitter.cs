using System.Text;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Streaming state machine: text inside think tags becomes reasoning; a tag split across chunks is held back
/// until the next chunk decides it. ImplicitOpen: template opened it (QwQ, R1); never closed = the answer.</summary>
internal sealed class ThinkTagSplitter(bool implicitOpen = false)
{
    private readonly bool _implicit = implicitOpen;
    private const string Open = "<think>";
    private const string Close = "</think>";
    private readonly StringBuilder _pending = new();
    private bool _inside = implicitOpen;
    private bool _answerStarted;
    private bool _closed;
    private readonly StringBuilder _reasoning = new();

    public IEnumerable<AIContent> Push(string text)
    {
        _pending.Append(text);
        var output = new List<AIContent>();
        while (_pending.Length > 0)
        {
            var buffer = _pending.ToString();
            var tag = _inside ? Close : Open;
            var at = buffer.IndexOf(tag, StringComparison.Ordinal);
            if (at >= 0)
            {
                Emit(output, buffer[..at]);
                _pending.Remove(0, at + tag.Length);
                if (_inside) _closed = true;
                _inside = !_inside;
                continue;
            }
            var keep = PartialTagSuffix(buffer, tag);
            Emit(output, buffer[..^keep]);
            _pending.Remove(0, buffer.Length - keep);
            break;
        }
        return output;
    }

    public IEnumerable<AIContent> Flush()
    {
        var output = new List<AIContent>();
        Emit(output, _pending.ToString());
        _pending.Clear();
        if (_implicit && !_closed && !_answerStarted && _reasoning.Length > 0)
        {
            _inside = false;
            Emit(output, _reasoning.ToString());
        }
        return output;
    }

    private void Emit(List<AIContent> output, string text)
    {
        if (text.Length == 0) return;
        if (_inside)
        {
            if (_implicit && !_closed)
            {
                if (_reasoning.Length == 0 && text.TrimStart().StartsWith(Open, StringComparison.Ordinal)) text = text.TrimStart()[Open.Length..];
                if (text.Length == 0) return;
                _reasoning.Append(text);
            }
            output.Add(new TextReasoningContent(text));
            return;
        }
        if (!_answerStarted) text = text.TrimStart();
        if (text.Length == 0) return;
        _answerStarted = true;
        output.Add(new TextContent(text));
    }

    private static int PartialTagSuffix(string buffer, string tag)
    {
        for (var n = Math.Min(tag.Length - 1, buffer.Length); n > 0; n--)
            if (buffer.EndsWith(tag[..n], StringComparison.Ordinal)) return n;
        return 0;
    }
}

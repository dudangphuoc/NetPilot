using System.Collections.Concurrent;
using System.Threading.Channels;
using Copilot.Contracts.Connector.V1;
using Microsoft.Copilot;

namespace Copilot.Connector;

public sealed class LiveTurn(string id, HashSet<string> tools)
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<string>> _waiting = new();
    private readonly Lock _gate = new();
    private Channel<ChatResponse> _output = Channel.CreateUnbounded<ChatResponse>();
    private int _seq, _expected, _sent;

    public string Id => id;

    public CopilotSession? Session { get; set; }

    public Usage Usage { get; } = new();

    public DateTimeOffset IdleSince { get; private set; } = DateTimeOffset.MaxValue;

    public ChannelReader<ChatResponse> Output { get { lock (_gate) return _output.Reader; } }

    public bool Declares(string name) => tools.Contains(name);

    public void Write(ChatResponse item) { lock (_gate) _output.Writer.TryWrite(item); }

    public void Complete(Exception? error = null) { lock (_gate) _output.Writer.TryComplete(error); }

    public void Expect(int count)
    {
        lock (_gate) { _expected += count; PauseIfReady(); }
    }

    public async Task<string> CallAsync(string name, string argumentsJson, CancellationToken ct)
    {
        var wait = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            var callId = $"{id}/{++_seq}";
            _waiting[callId] = wait;
            _output.Writer.TryWrite(new ChatResponse { ToolCall = new ToolCall { CallId = callId, Name = name, ArgumentsJson = argumentsJson } });
            _sent++;
            PauseIfReady();
        }
        using var reg = ct.Register(() => wait.TrySetCanceled(ct));
        return await wait.Task;
    }

    public void Resume(IEnumerable<ToolResult> results)
    {
        lock (_gate) { _output = Channel.CreateUnbounded<ChatResponse>(); IdleSince = DateTimeOffset.MaxValue; }
        foreach (var r in results)
            if (_waiting.TryRemove(r.CallId, out var wait)) wait.TrySetResult(r.ResultJson.Length > 0 ? r.ResultJson : "null");
    }

    public bool Waits(IEnumerable<ToolResult> results) => results.Any(r => _waiting.ContainsKey(r.CallId));

    public void Abandon()
    {
        foreach (var wait in _waiting.Values) wait.TrySetCanceled();
        _waiting.Clear();
    }

    public void MarkIdle(DateTimeOffset now) => IdleSince = now;

    private void PauseIfReady()
    {
        if (_expected == 0 || _sent < _expected) return;
        _output.Writer.TryWrite(new ChatResponse { Pause = new Pause { ContinuationId = id } });
        _output.Writer.TryComplete();
        _expected = _sent = 0;
    }
}

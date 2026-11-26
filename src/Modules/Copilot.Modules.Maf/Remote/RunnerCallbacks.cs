using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf.Remote;

/// <summary>Per-pass callback tokens: what a runner may call back while one pass of one run executes (that run's
/// governed chat client and its tools, unwrapped from the approval wrapper). Removed when the pass ends.</summary>
public sealed class RunnerCallbacks
{
    private readonly ConcurrentDictionary<string, RunnerCall> _calls = new(StringComparer.Ordinal);

    public string Register(IChatClient chat, IEnumerable<AITool> tools)
    {
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        var map = tools.OfType<AIFunction>().ToDictionary(t => t.Name, t => (AIFunction?)t.GetService<ScopedFunction>() ?? t, StringComparer.Ordinal);
        _calls[token] = new RunnerCall(chat, map);
        return token;
    }

    public RunnerCall? Find(string token) => token.Length > 0 && _calls.TryGetValue(token, out var call) ? call : null;

    public void Remove(string token) => _calls.TryRemove(token, out _);
}

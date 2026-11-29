using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Runs.Threads;

public sealed class ContextWindows(IConfiguration configuration)
{
    private readonly KeyValuePair<string, long>[] _windows = [.. configuration.GetSection("Chat:ContextWindows").AsEnumerable(makePathsRelative: true)
        .Select(c => KeyValuePair.Create(c.Key, long.TryParse(c.Value, out var n) ? n : 0)).Where(p => p.Value > 0).OrderByDescending(p => p.Key.Length)];

    public long Default { get; } = long.TryParse(configuration["Chat:DefaultContextWindow"], out var d) && d > 0 ? d : 32_768;

    public int AutoCompactPercent { get; } = int.TryParse(configuration["Chat:AutoCompactPercent"], out var p) && p is >= 0 and <= 100 ? p : 80;

    public long For(string model)
    {
        foreach (var (prefix, window) in _windows)
            if (model.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return window;
        return Default;
    }

    public bool ShouldCompact(string model, long tokens) => AutoCompactPercent > 0 && tokens * 100 >= For(model) * AutoCompactPercent;
}

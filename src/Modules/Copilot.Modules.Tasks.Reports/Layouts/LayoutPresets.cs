using System.Reflection;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutPresets
{
    private static readonly (string Key, string Name)[] Known = [("weekly-update", "Weekly update"), ("team-workflow", "Team workflow"), ("performance", "Performance")];

    private static readonly Lazy<List<LayoutPreset>> All = new(() => [.. Known.Select(p => new LayoutPreset(p.Key, p.Name, Read(p.Key)))]);

    public static IReadOnlyList<LayoutPreset> List() => All.Value;

    private static string Read(string key)
    {
        using var stream = typeof(LayoutPresets).Assembly.GetManifestResourceStream($"presets/{key}.json")
            ?? throw new InvalidOperationException($"layout preset {key} is not embedded");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorTally
{
    private const int MaxError = 500;
    private readonly List<string> _failures = [];
    private readonly List<string> _notes = [];

    public int Added { get; private set; }
    public int Updated { get; private set; }
    public int Deleted { get; set; }
    public int Skipped { get; private set; }
    public int Failed { get; private set; }
    public bool Partial { get; private set; }

    public int Changed => Added + Updated;

    public void Count(DocumentOutcome outcome)
    {
        switch (outcome)
        {
            case DocumentOutcome.Added: Added++; break;
            case DocumentOutcome.Updated: Updated++; break;
            default: Skipped++; break;
        }
    }

    public void Fail(string externalId, string reason)
    {
        Failed++;
        if (_failures.Count < 3) _failures.Add($"{externalId}: {reason}");
    }

    public void Note(string message)
    {
        Partial = true;
        _notes.Add(message);
    }

    public string Status => Failed > 0 || Partial ? "partial" : "succeeded";

    public string Error(string? fatal = null)
    {
        List<string> parts = [];
        if (fatal is not null) parts.Add(fatal);
        parts.AddRange(_notes);
        if (Failed > 0) parts.Add($"{Failed} documents failed: " + string.Join("; ", _failures));
        var text = string.Join(" | ", parts);
        return text.Length > MaxError ? text[..MaxError] : text;
    }
}

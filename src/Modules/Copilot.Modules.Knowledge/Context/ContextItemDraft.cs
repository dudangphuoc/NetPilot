namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextItemDraft(string Path, string Kind, bool KindManual, string Title, string Summary, bool SummaryManual, string SummarySource,
    string Content, string ContentSha256);

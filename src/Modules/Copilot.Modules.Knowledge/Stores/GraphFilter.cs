namespace Copilot.Modules.Knowledge.Stores;

public sealed record GraphFilter(int Limit, string[] Types, string Query, Guid? SourceId, string Focus);

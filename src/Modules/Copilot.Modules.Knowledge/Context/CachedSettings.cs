namespace Copilot.Modules.Knowledge.Context;

internal sealed record CachedSettings(ContextSettingsValues Values, DateTimeOffset ReadAt);

using Copilot.Modules.Knowledge.Context;

namespace Copilot.Channels.Connect.Mcp;

public sealed record McpContextAccess(IContextReader Reader, ContextScope Scope);

using System.Text.Json;
using Microsoft.Agents.AI;

namespace Copilot.Modules.Maf.Remote;

public sealed class RemoteSession(JsonElement state) : AgentSession
{
    public JsonElement State { get; } = state;
}

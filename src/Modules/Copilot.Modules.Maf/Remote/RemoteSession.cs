using System.Text.Json;
using Microsoft.Agents.AI;

namespace Copilot.Modules.Maf.Remote;

/// <summary>A runner agent's session as JSON; the runner deserializes it with the real agent.</summary>
public sealed class RemoteSession(JsonElement state) : AgentSession
{
    public JsonElement State { get; } = state;
}

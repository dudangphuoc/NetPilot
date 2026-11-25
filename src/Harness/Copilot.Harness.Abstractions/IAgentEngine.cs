namespace Copilot.Harness;

/// <summary>What actually executes agents (AgentLoop, or a router that sends MAF agents to the MAF adapter); the Runs
/// module records around it.</summary>
public interface IAgentEngine : IAgentRunner
{
}

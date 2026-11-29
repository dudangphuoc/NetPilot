using Copilot.Harness;
using Copilot.Maf.Sdk;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Copilot.Server;

public static class SampleAgents
{
    public static IServiceCollection AddSampleAgents(this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue("Agents:Samples", true)) return services;
        services.AddSingleton(new AgentDefinition("hello", 1, "Copilot sample assistant",
            "You are {{agent}}. Answer briefly, in the user's language. For questions about the time or the weather, always use a tool.",
            [], ["get_*"], true, new AgentLimits(MaxSteps: 6)));
        services.AddSingleton(new ToolPlugin("clock-weather", "Giờ và thời tiết", "Current UTC time and weather by city.", ["get_*"],
            ["time", "clock", "weather", "today", "date", "giờ", "mấy giờ", "múi giờ", "thời tiết", "nhiệt độ", "mưa", "nắng", "hôm nay", "ngày mấy", "now"]));
        services.AddCopilotMafAgent("maf-hello", ctx => ctx.ChatClient.AsAIAgent(name: "maf-hello",
            instructions: "You are an assistant built with Microsoft Agent Framework, running inside Copilot. Answer briefly, in the user's language.",
            tools: [.. ctx.Tools]), ["get_*"]);
        return services;
    }
}

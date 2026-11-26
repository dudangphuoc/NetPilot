using Copilot.Maf.Sdk;
using HandlebarsDotNet;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Copilot.MafAgents.Samples;

/// <summary>"briefing": a MAF agent whose instructions are a Handlebars.Net template with custom helpers — the kind of
/// agent that must run in the MAF runner because Handlebars.Net is not AOT-compatible.</summary>
public static class BriefingAgent
{
    private const string Template = """
        You are {{name}}, a briefing writer for {{upper team}}.
        Rules:
        {{#each rules}}
        {{@index}}. {{this}}
        {{/each}}
        Use the tools you have for facts (time, weather); never invent them. Answer in the user's language.
        """;

    private static readonly HandlebarsTemplate<object, object> Render = Compile();

    [CopilotAgent("briefing", Version = 1, Name = "Briefing (MAF runner)", Tools = ["get_*"])]
    public static AIAgent Create(MafAgentContext ctx) =>
        ctx.ChatClient.AsAIAgent(name: "briefing", instructions: Instructions(), tools: [.. ctx.Tools]);

    public static string Instructions() => Render(new
    {
        name = "Briefing",
        team = "operations",
        rules = new[] { "Start with a one-line summary.", "Then at most five bullet points.", "End with the time the briefing was made (call get_utc_now)." },
    });

    private static HandlebarsTemplate<object, object> Compile()
    {
        var handlebars = Handlebars.Create();
        handlebars.RegisterHelper("upper", (writer, _, arguments) => writer.WriteSafeString(arguments[0]?.ToString()?.ToUpperInvariant() ?? ""));
        return handlebars.Compile(Template);
    }
}

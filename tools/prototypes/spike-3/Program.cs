using System.Runtime.CompilerServices;
using System.Text.Json;
using Copilot.Spikes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

// S3: MAF ChatClientAgent + DelegatingAIAgent wrapper + session round-trip in a Native AOT binary.
AIAgent inner = SpikeEnv.CreateChatClient().AsAIAgent(
    name: "weather",
    instructions: "Bạn là trợ lý thời tiết. Luôn dùng tool get_weather.",
    tools: [new WeatherTool()]);
var agent = new CountingAgent(inner);

var session = await agent.CreateSessionAsync();
var first = await agent.RunAsync("Thời tiết Huế?", session);
Console.WriteLine($"[run] calls={WeatherTool.Calls} | {first.Text.Trim()}");

var streamed = 0;
await foreach (var update in agent.RunStreamingAsync("Còn Sài Gòn thì sao?", session))
{
    if (!string.IsNullOrEmpty(update.Text)) streamed++;
    Console.Write(update.Text);
}
Console.WriteLine();

JsonElement saved = await agent.SerializeSessionAsync(session);
var restored = await agent.DeserializeSessionAsync(saved);
var third = await agent.RunAsync("Tôi vừa hỏi những thành phố nào?", restored);
Console.WriteLine($"[restored] {third.Text.Trim()}");
Console.WriteLine($"[summary] calls={WeatherTool.Calls} streamedUpdates={streamed} wrapperRuns={agent.Runs} sessionBytes={saved.GetRawText().Length}");
return WeatherTool.Calls >= 2 && agent.Runs == 3 ? 0 : 1;

/// <summary>Stand-in for GovernanceEnforcingAgent: a DelegatingAIAgent that sees every run.</summary>
sealed class CountingAgent(AIAgent inner) : DelegatingAIAgent(inner)
{
    public int Runs;

    protected override Task<AgentResponse> RunCoreAsync(IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref Runs);
        return base.RunCoreAsync(messages, session, options, cancellationToken);
    }

    protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref Runs);
        await foreach (var u in base.RunCoreStreamingAsync(messages, session, options, cancellationToken)) yield return u;
    }
}

using Copilot.Contracts.V1;
using Copilot.Harness;
using Grpc.Core;
using Microsoft.Extensions.AI;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Copilot.Channels.Connect;

/// <summary>ChatService.Stream: runs the agent and streams AgentEvent (resume over the wire: P1 1.6).</summary>
public sealed class ChatGrpcService(IAgentRunner runner) : ChatService.ChatServiceBase
{
    public override async Task Stream(StreamRequest request, IServerStreamWriter<StreamResponse> responseStream, ServerCallContext context)
    {
        var input = request.Messages.Where(m => m.Role == "user" && m.Text.Length > 0).Select(m => new ChatMessage(ChatRole.User, m.Text)).ToList();
        if (string.IsNullOrWhiteSpace(request.Agent) || input.Count == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "agent and a user message are required"));
        var threadId = request.ThreadId.Length > 0 ? request.ThreadId : Guid.CreateVersion7().ToString();
        var clientTools = request.ClientTools.Select(t => new ClientToolSpec(t.Name, t.Description, t.JsonSchema)).ToList();
        await foreach (var e in runner.RunAsync(new RunRequest(request.Agent, threadId, input, clientTools), context.CancellationToken))
            await responseStream.WriteAsync(new StreamResponse { Event = EventMapper.ToProto(e) }, context.CancellationToken);
    }
}

using System.Security.Cryptography;
using System.Text;
using Copilot.Contracts.Connector.V1;
using Grpc.Core;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;
using AIFunction = Microsoft.Extensions.AI.AIFunction;

namespace Copilot.Connector;

/// <summary>ConnectorService: one SDK session per chat turn with the user's token and our tools as proxies; tool
/// calls pause it until the server continues it; at the end the session is deleted from disk.</summary>
public sealed class ConnectorServiceImpl(CopilotRuntime runtime, LiveTurns turns, ConnectorSettings settings, TimeProvider time)
    : ConnectorService.ConnectorServiceBase
{
    public override async Task Chat(ChatRequest request, IServerStreamWriter<ChatResponse> responseStream, ServerCallContext context)
    {
        Authorize(context);
        var turn = request.ContinuationId.Length > 0 ? Continue(request) : await StartAsync(request, context.CancellationToken);
        await foreach (var item in turn.Output.ReadAllAsync(context.CancellationToken))
        {
            await responseStream.WriteAsync(item, context.CancellationToken);
            if (item.KindCase == ChatResponse.KindOneofCase.Pause) { turn.MarkIdle(time.GetUtcNow()); return; }
        }
        await responseStream.WriteAsync(new ChatResponse { Usage = turn.Usage }, context.CancellationToken);
        await turns.RemoveAsync(turn);
    }

    private async Task<LiveTurn> StartAsync(ChatRequest r, CancellationToken ct)
    {
        if (r.GithubToken.Length == 0 || r.Turns.Count == 0) throw new RpcException(new Status(StatusCode.InvalidArgument, "github_token and turns are required"));
        var turn = new LiveTurn("cx" + Guid.NewGuid().ToString("N")[..20], [.. r.Tools.Select(t => t.Name)]);
        turn.Usage.Model = r.Model;
        turns.Add(turn);
        turn.Session = await runtime.Client.CreateSessionAsync(Options(r, turn), ct);
        turn.Session.On<SessionEvent>(e => OnEvent(e, turn));
        await turn.Session.SendAsync(new MessageOptions { Prompt = Prompt(r) }, ct);
        return turn;
    }

    private LiveTurn Continue(ChatRequest r)
    {
        if (turns.Find(r.ContinuationId) is not { } turn || !turn.Waits(r.ToolResults))
            throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONTINUATION_EXPIRED"));
        turn.Resume(r.ToolResults);
        return turn;
    }

    private static CreateSessionOptions Options(ChatRequest r, LiveTurn turn) => new()
    {
        Model = r.Model.Length > 0 ? r.Model : null,
        SystemMessage = r.System.Length > 0 ? new SystemMessageConfig { Content = r.System } : null,
        Tools = new SessionToolOptions
        {
            AvailableTools = [.. r.Tools.Select(t => t.Name)],
            Definitions = [.. r.Tools.Select(t => (AIFunction)new ProxyTool(t, turn))],
        },
        Permissions = new SessionPermissionOptions { OnRequest = (request, _) => Task.FromResult(Decide(request, turn)) },
        Events = new SessionEventOptions { Streaming = true },
        GitHub = new SessionGitHubOptions { Token = r.GithubToken },
    };

    /// <summary>Only our declared tools run (the server's governance already decides each call); nothing else.</summary>
    private static PermissionDecision Decide(PermissionRequest request, LiveTurn turn) =>
        request is PermissionRequestCustomTool tool && turn.Declares(tool.ToolName) ? PermissionDecision.ApproveOnce() : PermissionDecision.Reject("not allowed in Copilot connector");

    /// <summary>The SDK keeps history itself, so earlier turns of a stateless request travel as a transcript.</summary>
    private static string Prompt(ChatRequest r)
    {
        if (r.Turns.Count == 1) return r.Turns[0].Text;
        var sb = new StringBuilder("Conversation so far:\n");
        foreach (var t in r.Turns.Take(r.Turns.Count - 1))
            sb.Append(t.Role switch { "assistant" => "Assistant: ", "tool" => "Tool result: ", _ => "User: " }).Append(t.Text).Append("\n\n");
        return sb.Append("Continue from the latest message:\n").Append(r.Turns[^1].Text).ToString();
    }

    private static void OnEvent(SessionEvent e, LiveTurn turn)
    {
        switch (e)
        {
            case AssistantMessageDeltaEvent d when d.Data.DeltaContent is { Length: > 0 } text:
                turn.Write(new ChatResponse { Delta = text });
                break;
            case AssistantMessageEvent m when m.Data.ToolRequests is { Length: > 0 } requests:
                turn.Expect(requests.Count(q => turn.Declares(q.Name)));
                break;
            case AssistantUsageEvent u:
                turn.Usage.InputTokens += (long)(u.Data.InputTokens ?? 0);
                turn.Usage.OutputTokens += (long)(u.Data.OutputTokens ?? 0);
                if (u.Data.Model is { Length: > 0 } model) turn.Usage.Model = model;
                break;
            case SessionErrorEvent err:
                turn.Complete(new RpcException(new Status(Code(err.Data.StatusCode), err.Data.Message ?? err.Data.ErrorType ?? "Copilot session error")));
                break;
            case SessionIdleEvent:
                turn.Complete();
                break;
        }
    }

    private static StatusCode Code(int? http) => http switch
    {
        401 => StatusCode.Unauthenticated,
        403 => StatusCode.PermissionDenied,
        404 => StatusCode.NotFound,
        429 => StatusCode.ResourceExhausted,
        400 or 422 => StatusCode.InvalidArgument,
        _ => StatusCode.Unavailable,
    };

    private void Authorize(ServerCallContext context)
    {
        var sent = context.RequestHeaders.GetValue("x-copilot-plugin-token") ?? "";
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(settings.Token)))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "bad plugin token"));
    }
}

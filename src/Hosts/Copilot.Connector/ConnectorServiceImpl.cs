using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Copilot.Contracts.Connector.V1;
using Grpc.Core;
using Microsoft.Copilot;

namespace Copilot.Connector;

/// <summary>ConnectorService: one SDK session per chat turn with the user's token, built-in tools off, streamed text
/// deltas then usage; the session is deleted afterwards so nothing of the conversation stays on disk.</summary>
public sealed class ConnectorServiceImpl(CopilotRuntime runtime, ConnectorSettings settings, ILogger<ConnectorServiceImpl> log) : ConnectorService.ConnectorServiceBase
{
    public override async Task Chat(ChatRequest request, IServerStreamWriter<ChatResponse> responseStream, ServerCallContext context)
    {
        Authorize(context);
        if (request.GithubToken.Length == 0 || request.Turns.Count == 0) throw new RpcException(new Status(StatusCode.InvalidArgument, "github_token and turns are required"));
        var ct = context.CancellationToken;
        var output = Channel.CreateUnbounded<ChatResponse>();
        await using var session = await runtime.Client.CreateSessionAsync(Options(request), ct);
        var usage = new Usage { Model = request.Model };
        using var subscription = session.On<SessionEvent>(e => OnEvent(e, output.Writer, usage));
        try
        {
            await session.SendAsync(new MessageOptions { Prompt = Prompt(request) }, ct);
            await foreach (var item in output.Reader.ReadAllAsync(ct)) await responseStream.WriteAsync(item, ct);
            await responseStream.WriteAsync(new ChatResponse { Usage = usage }, ct);
        }
        finally { await ForgetAsync(session.SessionId); }
    }

    private static CreateSessionOptions Options(ChatRequest r) => new()
    {
        Model = r.Model.Length > 0 ? r.Model : null,
        SystemMessage = r.System.Length > 0 ? new SystemMessageConfig { Content = r.System } : null,
        Tools = new SessionToolOptions { AvailableTools = [] },
        Events = new SessionEventOptions { Streaming = true },
        GitHub = new SessionGitHubOptions { Token = r.GithubToken },
    };

    /// <summary>The SDK keeps history itself, so earlier turns of a stateless request travel as a transcript.</summary>
    private static string Prompt(ChatRequest r)
    {
        if (r.Turns.Count == 1) return r.Turns[0].Text;
        var sb = new StringBuilder("Conversation so far:\n");
        foreach (var t in r.Turns.Take(r.Turns.Count - 1)) sb.Append(t.Role == "assistant" ? "Assistant: " : "User: ").Append(t.Text).Append("\n\n");
        return sb.Append("Answer the user's latest message:\n").Append(r.Turns[^1].Text).ToString();
    }

    private static void OnEvent(SessionEvent e, ChannelWriter<ChatResponse> output, Usage usage)
    {
        switch (e)
        {
            case AssistantMessageDeltaEvent d when d.Data.DeltaContent is { Length: > 0 } text:
                output.TryWrite(new ChatResponse { Delta = text });
                break;
            case AssistantUsageEvent u:
                usage.InputTokens += (long)(u.Data.InputTokens ?? 0);
                usage.OutputTokens += (long)(u.Data.OutputTokens ?? 0);
                if (u.Data.Model is { Length: > 0 } m) usage.Model = m;
                break;
            case SessionErrorEvent err:
                output.TryComplete(new RpcException(new Status(Code(err.Data.StatusCode), err.Data.Message ?? err.Data.ErrorType ?? "Copilot session error")));
                break;
            case SessionIdleEvent:
                output.TryComplete();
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

    private async Task ForgetAsync(string sessionId)
    {
        try { await runtime.Client.DeleteSessionAsync(sessionId, CancellationToken.None); }
        catch (Exception e) { log.LogWarning("Could not delete Copilot session: {Message}", e.Message); }
    }

    private void Authorize(ServerCallContext context)
    {
        var sent = context.RequestHeaders.GetValue("x-copilot-plugin-token") ?? "";
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(settings.Token)))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "bad plugin token"));
    }
}

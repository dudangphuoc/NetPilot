using Microsoft.Copilot;

// S16: start the native runtime in-process; with GITHUB_COPILOT_TOKEN (a user token of an OAuth GitHub App) also open a
// chat-only session (Mode Empty, no tools) and stream one answer.
var token = Environment.GetEnvironmentVariable("GITHUB_COPILOT_TOKEN");
var home = Path.Combine(Path.GetTempPath(), "copilot-s16");
var runtime = RuntimeConnection.ForInProcess();
runtime.BaseDirectory = home;
await using var client = new CopilotClient(new CopilotClientOptions { Mode = CopilotClientMode.Empty, Runtime = runtime });
await client.StartAsync();
Console.WriteLine("runtime started in-process");
if (string.IsNullOrEmpty(token)) { Console.WriteLine("no GITHUB_COPILOT_TOKEN: stop after runtime start"); return; }
await using var session = await client.CreateSessionAsync(new CreateSessionOptions
{
    Tools = new SessionToolOptions { AvailableTools = [] },
    Events = new SessionEventOptions { Streaming = true },
    GitHub = new SessionGitHubOptions { Token = token },
});
var done = new TaskCompletionSource();
session.On<SessionEvent>(e =>
{
    if (e is AssistantMessageDeltaEvent d) Console.Write(d.Data.DeltaContent);
    else if (e is SessionIdleEvent) done.TrySetResult();
});
await session.SendAsync(new MessageOptions { Prompt = "Trả lời đúng một câu: 2 + 2 bằng mấy?" });
await done.Task.WaitAsync(TimeSpan.FromMinutes(2));
Console.WriteLine();

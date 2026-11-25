using System.Text.Json;
using Copilot.Harness;
using Copilot.Modules.Providers.Anthropic;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Decisions;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Providers.Runtime;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class ProviderScenarios
{
    private const string TypeSafeUrl = "https://typesafe.test";

    private static IEnumerable<Scenario> ProtocolScenarios(ProvidersFixture f, ProviderState s)
    {
        yield return new("anthropic_stream_text_tool_usage", () => Anthropic(f));
        yield return new("typesafe_choice_score_noul", () => TypeSafeAnswers(f, s));
        yield return new("typesafe_deadline_uses_heuristic", () => Deadline(f, s));
        yield return new("typesafe_bad_answer_and_errors", () => TypeSafeErrors(f, s));
        yield return new("decision_state_too_large_not_sent", () => StateTooLarge(f, s));
        yield return new("decide_tool_uses_run_scope", () => DecideTool(f));
        yield return new("provider_error_table", () => Task.FromResult(ErrorTable()));
    }

    private static async Task<string?> Anthropic(ProvidersFixture f)
    {
        var client = new AnthropicChatClient(f.Get<ProviderHttp>().Create(TimeSpan.FromSeconds(10)), "https://anthropic.test", "sk-ant-4444", "claude-test");
        List<ChatMessage> history =
        [
            new(ChatRole.System, "Bạn là trợ lý."),
            new(ChatRole.User, "Thời tiết Huế?"),
            new(ChatRole.Assistant, [new FunctionCallContent("toolu_0", "get_weather", new Dictionary<string, object?> { ["city"] = "Đà Nẵng" })]),
            new(ChatRole.Tool, [new FunctionResultContent("toolu_0", "{\"sky\":\"sunny\"}")]),
            new(ChatRole.User, "Còn Huế?"),
        ];
        var tool = AIFunctionFactory.CreateDeclaration("get_weather", "weather", JsonDocument.Parse("""{"type":"object","properties":{"city":{"type":"string"}}}""").RootElement);
        var response = await client.GetResponseAsync(history, new ChatOptions { Tools = [tool] });
        var call = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().SingleOrDefault();
        using var sent = JsonDocument.Parse(f.Stub.Calls.Last(c => c.Host == "anthropic.test").Body);
        var root = sent.RootElement;
        var roles = string.Join(",", root.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()));
        var toolResult = root.GetProperty("messages")[2].GetProperty("content")[0].GetProperty("type").GetString();
        return Expect(response.Text == "Để tôi xem thời tiết.", $"text '{response.Text}'")
            ?? Expect(call?.Name == "get_weather" && call.Arguments?["city"] is JsonElement { ValueKind: JsonValueKind.String } c && c.GetString() == "Huế", "tool call args")
            ?? Expect(response.Usage?.InputTokenCount == 21 && response.Usage?.OutputTokenCount == 17, "usage")
            ?? Expect(response.FinishReason == ChatFinishReason.ToolCalls, $"finish {response.FinishReason}")
            ?? Expect(root.GetProperty("system").GetString() == "Bạn là trợ lý.", "system not separated")
            ?? Expect(roles == "user,assistant,user", $"roles {roles} (tool result must merge into a user turn)")
            ?? Expect(toolResult == "tool_result", $"third turn starts with {toolResult}")
            ?? Expect(root.GetProperty("tools")[0].GetProperty("input_schema").GetProperty("type").GetString() == "object", "tool schema");
    }

    private static DecisionRequest Triage(string state, TimeSpan? deadline = null) => new(state,
    [
        new("department", DecisionKind.Choice, "Bộ phận nào xử lý?", [new("billing", "Thanh toán, hoá đơn"), new("technical", "Lỗi kỹ thuật")]),
        new("urgency", DecisionKind.Score, "Mức khẩn cấp", [new("0", "Không gấp"), new("1", "Gấp"), new("2", "Rất gấp")]),
        new("refund", DecisionKind.Noul, "Khách muốn hoàn tiền", []),
    ], deadline);

    private static DecisionResult Heuristic() => new(new Dictionary<string, DecisionAnswer> { ["department"] = new(DecisionKind.Choice, Choice: "billing") }, "heuristic");

    private static async Task<string?> TypeSafeAnswers(ProvidersFixture f, ProviderState s)
    {
        s.Decision = await Create(f, f.Admin, OwnerKind.Workspace, f.Workspace, "ts-ok-6666", ProviderProtocol.Decision, ProviderType.TypeSafe, TypeSafeUrl, "jev-latest");
        var result = await f.Decisions.DecideAsync(new ProviderScope(f.Workspace, f.Alice), Triage("Ứng dụng báo lỗi 500 khi thanh toán"), Heuristic, default);
        var call = f.Stub.Calls.Last(c => c.Host == "typesafe.test");
        using var sent = JsonDocument.Parse(call.Body);
        var q = sent.RootElement.GetProperty("questions");
        var test = await f.As(f.Admin, m => m.Query(new TestConnectionQuery(s.Decision)).AsTask());
        return Expect(call.Path == "/v1/systemone" && call.Key == "ts-ok-6666", $"{call.Path} key {call.Key}")
            ?? Expect(q.GetProperty("department").GetProperty("criteria").ValueKind == JsonValueKind.Object, "choice criteria must be an object")
            ?? Expect(q.GetProperty("urgency").GetProperty("criteria").GetArrayLength() == 3, "score criteria must be an ordered array")
            ?? Expect(!q.GetProperty("refund").TryGetProperty("criteria", out _), "noul without options sends no criteria")
            ?? Expect(result.DecidedBy == "model:jev-1.14.0" && result.Fallback is null, $"decided by {result.DecidedBy}")
            ?? Expect(result.Answers["department"].Choice == "technical" && result.Answers["department"].Confidence == 0.9, "choice")
            ?? Expect(result.Answers["urgency"].Score == 1.4 && result.Answers["refund"].Value == 0.83 && result.Answers["refund"].Confidence is null, "score / noul")
            ?? Expect(result.Usage?.InputTokenCount == 42, "usage")
            ?? Expect(test.Ok && test.Message.Contains("jev-latest", StringComparison.Ordinal), $"test: {test.Code} {test.Message}");
    }

    private static async Task<string?> Deadline(ProvidersFixture f, ProviderState s)
    {
        await f.As(f.Admin, m => m.Send(new RotateConnectionKeyCommand(s.Decision, "ts-slow")).AsTask());
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var result = await f.Decisions.DecideAsync(new ProviderScope(f.Workspace, f.Alice), Triage("x", TimeSpan.FromMilliseconds(300)), Heuristic, default);
        var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(started);
        var low = await LowConfidence(f, s);
        return Expect(result.DecidedBy == "heuristic" && result.Fallback == "deadline", $"{result.DecidedBy} / {result.Fallback}")
            ?? Expect(elapsed < TimeSpan.FromSeconds(1.5), $"deadline not enforced: {elapsed.TotalMilliseconds:0} ms")
            ?? low;
    }

    private static async Task<string?> LowConfidence(ProvidersFixture f, ProviderState s)
    {
        await f.As(f.Admin, m => m.Send(new RotateConnectionKeyCommand(s.Decision, "ts-ok-6666")).AsTask());
        var request = Triage("x") with { MinConfidence = 0.95 };
        var result = await f.Decisions.DecideAsync(new ProviderScope(f.Workspace, f.Alice), request, Heuristic, default);
        return Expect(result.DecidedBy == "heuristic" && result.Fallback == "low_confidence", $"low confidence: {result.DecidedBy} / {result.Fallback}");
    }

    private static async Task<string?> TypeSafeErrors(ProvidersFixture f, ProviderState s)
    {
        var scope = new ProviderScope(f.Workspace, f.Alice);
        await f.As(f.Admin, m => m.Send(new RotateConnectionKeyCommand(s.Decision, "ts-wrong")).AsTask());
        var wrong = await f.Decisions.DecideAsync(scope, Triage("x"), Heuristic, default);
        var wrongNoHeuristic = await Throws<ProviderException>(() => f.Decisions.DecideAsync(scope, Triage("x"), null, default).AsTask());
        await f.As(f.Admin, m => m.Send(new RotateConnectionKeyCommand(s.Decision, "ts-revoked")).AsTask());
        for (var i = 0; i < 6; i++) await f.Decisions.DecideAsync(scope, Triage("x"), Heuristic, default);
        var keyCalls = f.Stub.CountKey("ts-revoked");
        var key = await Throws<ProviderException>(() => f.Decisions.DecideAsync(scope, Triage("x"), null, default).AsTask());
        await f.As(f.Admin, m => m.Send(new RotateConnectionKeyCommand(s.Decision, "ts-long")).AsTask());
        var tooLong = await Throws<ProviderException>(() => f.Decisions.DecideAsync(scope, Triage("x"), Heuristic, default).AsTask());
        await f.As(f.Admin, m => m.Send(new RotateConnectionKeyCommand(s.Decision, "ts-ok-6666")).AsTask());
        return Expect(wrong.Fallback == ProviderCodes.BadResponse, $"choice outside criteria: {wrong.Fallback}")
            ?? Expect(wrongNoHeuristic?.Code == ProviderCodes.BadResponse, $"without heuristic: {wrongNoHeuristic?.Code}")
            ?? Expect(keyCalls == 6 && key?.Code == ProviderCodes.KeyInvalid, $"bad key must not open the circuit ({keyCalls} calls, {key?.Code})")
            ?? Expect(tooLong?.Code == ProviderCodes.StateTooLarge, $"400 max_tokens_exceeded → {tooLong?.Code} (heuristic must not hide a caller error)");
    }

    private static async Task<string?> StateTooLarge(ProvidersFixture f, ProviderState s)
    {
        await f.As(f.Admin, m => m.Send(new UpsertModelCommand(s.Decision, "jev-latest", "decision", 100, null, true)).AsTask());
        var before = f.Stub.Calls.Count;
        var e = await Throws<ProviderException>(() => f.Decisions.DecideAsync(new ProviderScope(f.Workspace, f.Alice), Triage(new string('a', 1000)), Heuristic, default).AsTask());
        var sent = f.Stub.Calls.Count - before;
        await f.As(f.Admin, m => m.Send(new UpsertModelCommand(s.Decision, "jev-latest", "decision", null, null, true)).AsTask());
        var invalid = await Throws<ProviderException>(() => f.Decisions.DecideAsync(ProviderScope.Instance,
            new DecisionRequest("x", [new("q", DecisionKind.Score, "?", [])]), Heuristic, default).AsTask());
        return Expect(e?.Code == ProviderCodes.StateTooLarge, $"oversized state: {e?.Code}") ?? Expect(sent == 0, "oversized state was sent")
            ?? Expect(invalid?.Code == ProviderErrors.BadRequest, $"score without levels: {invalid?.Code}");
    }

    private static async Task<string?> DecideTool(ProvidersFixture f)
    {
        var tool = f.Get<IEnumerable<AITool>>().OfType<DecideTool>().Single();
        using var options = JsonDocument.Parse("""[{"key":"approve","description":"ok"},{"key":"escalate","description":"cần người"}]""");
        var args = new AIFunctionArguments(new Dictionary<string, object?>
        {
            ["state"] = "Khoản hoàn tiền 50 triệu", ["question"] = "Xử lý thế nào?", ["options"] = options.RootElement.Clone(),
        }) { Context = new Dictionary<object, object?> { [ProviderScope.Key] = new ProviderScope(f.Workspace, f.Alice) } };
        var inWorkspace = ((await tool.InvokeAsync(args))?.ToString() ?? "").Replace(" ", "", StringComparison.Ordinal);
        args.Context = null;
        var outside = (await tool.InvokeAsync(args))?.ToString() ?? "";
        return Expect(inWorkspace.Contains("\"choice\":\"escalate\"", StringComparison.Ordinal) && inWorkspace.Contains("model:jev", StringComparison.Ordinal), inWorkspace)
            ?? Expect(outside.Contains(ProviderCodes.NoEligibleModel, StringComparison.Ordinal), $"no workspace decision key must be a tool error: {outside}");
    }

    private static string? ErrorTable()
    {
        (int Status, string Body, string Code)[] table =
        [
            (401, "", ProviderCodes.KeyInvalid), (403, "", ProviderCodes.KeyInvalid), (429, "", ProviderCodes.RateLimited),
            (413, "", ProviderCodes.StateTooLarge), (400, "{\"detail\":\"max_tokens_exceeded\"}", ProviderCodes.StateTooLarge),
            (404, "", ProviderCodes.ModelNotFound), (422, "{\"detail\":[]}", ProviderErrors.BadRequest), (529, "", ProviderCodes.Unavailable),
            (500, "", ProviderCodes.Unavailable),
        ];
        var wrong = table.Where(t => ProviderErrors.FromStatus(t.Status, t.Body).Code != t.Code).Select(t => t.Status.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        var circuit = table.Where(t => ProviderErrors.FromStatus(t.Status, t.Body).OpensCircuit).Select(t => t.Status).ToList();
        return Expect(wrong.Count == 0, "wrong mapping for " + string.Join(",", wrong)) ?? Expect(circuit.SequenceEqual([529, 500]), "only server errors open the circuit");
    }
}

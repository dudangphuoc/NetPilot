# 20/04 — Agent runtime (lõi Harness)

Quyết định nền: C-05, C-06, C-09, C-12, C-13, C-18, C-19. Clone tính năng từ agentic-assistant ([10/02](../10-khao-sat/02-bo-maf.md)) **trên kiểu dữ liệu của MEAI/MAF** (`IChatClient`, `ChatMessage`, `AIFunction`, `AIAgent`); chỉ tự viết phần hệ sinh thái không có hoặc không chạy AOT.

## 1. Vòng lặp

```
RunAsync(agentRef, input, thread)
 ├─ Hydrate: manifest(key@version) → render prompt → chọn model (tier, budget) → gom tool → policy pack
 ├─ Run middleware (ngoài → trong): Trace · KillSwitch · Budget · ContextProviders(before) · RunGovernance
 └─ Loop (step = 1..MaxSteps)
     ├─ messages = system + context + lịch sử thread + input
     ├─ Model middleware (chuỗi DelegatingChatClient): Trace · Quota · Guardrail(in) · Retry/Fallback · Guardrail(out) → IChatClient (stream)
     ├─ phát TextDelta / ReasoningDelta / ToolCall*
     ├─ không có tool call → kết thúc
     └─ mỗi tool call → Tool middleware: Trace · ValidateArgs · Governance(policy) · Approval · Timeout → invoke
          ├─ allow            → chạy, ghi kết quả, tiếp
          ├─ deny             → trả lỗi có cấu trúc cho model, tiếp
          ├─ require_approval → CHECKPOINT, phát ApprovalRequested, run = awaiting_approval, DỪNG
          └─ client tool      → CHECKPOINT, phát ToolCall* cho client, run = awaiting_client, DỪNG
 └─ ContextProviders(after): ghi memory · lưu thread · phát RunFinished
```

- **Checkpoint sau mỗi step** (messages, tool call dở, chi phí đã dùng) → run **resume được** sau duyệt, sau kết quả tool client, hoặc sau khi server khởi động lại.
- **Giới hạn mặc định:** `MaxSteps=16`, timeout tool 60 s, trần chi phí theo `ModelBinding.MaxCostPerRun`, số tool call song song tối đa 4.
- **Huỷ:** `CancellationToken` xuyên suốt; Chatbox đóng tab không huỷ run (chỉ ngừng stream), `CancelRun` mới huỷ.

## 2. Sự kiện (một nguồn cho mọi kênh)
Union C# 15 trong `Harness.Abstractions`, ánh xạ 1-1 sang `copilot.v1.AgentEvent` (proto `oneof`) — **một định dạng** cho widget, Admin Dashboard, CLI (C-10). Mỗi sự kiện có `seq` tăng dần trong run để client nối lại bằng `after_seq`. `AgentResponseUpdate` của agent MAF được đổi sang cùng bộ sự kiện này:

| Sự kiện | Nội dung |
|---|---|
| `RunStarted` / `RunFinished` / `RunError` | run id, thread id, agent@version, lý do kết thúc, usage |
| `StepStarted` / `StepFinished` | số step, loại (`model`/`tool`) |
| `TextMessageStart` / `TextDelta` / `TextMessageEnd` | id message, đoạn text |
| `ReasoningDelta` | text suy luận (chỉ khi agent bật hiển thị) |
| `ToolCallStart` / `ToolCallArgs` / `ToolCallEnd` / `ToolResult` | id call, tên tool, args stream, kết quả |
| `ApprovalRequested` / `ApprovalResolved` | id approval, tool, args (đã che bí mật), luật khớp, người duyệt |
| `StateSnapshot` / `StateDelta` | trạng thái dùng chung agent ↔ UI (JSON Patch) |
| `Custom` | sự kiện module (vd. `memory.recalled`, `governance.warned`) |

## 3. Manifest agent

```yaml
key: support-triage          # ổn định
version: 3                   # bất biến; sửa = version mới
name: Support triage
description: Phân loại ticket hỗ trợ và đề xuất hành động   # dùng cho router ngữ nghĩa (P2)
prompt:
  template: roles/triage     # Prompts/roles/triage.tpl, partial base/*
  variables: { product: "t-platform" }
model:
  tier: standard
  primary: { connection: openai-main, model: gpt-x }
  fallbacks: [ { connection: local, model: qwen-x } ]
  escalation: { onRetry: true, to: { tier: reasoning } }
  maxCostPerRun: 0.20
  options: { temperature: 0.2, thinking: off }
tools: [ kb_search, ticket_get, ticket_update ]           # theo tên; glob `kb_*` được phép
clientTools: allow            # client (Chatbox) được khai thêm tool phía client
memory: { thread: true, longTerm: { collection: support, topK: 5 } }
policy: support-default       # policy pack (Governance)
limits: { maxSteps: 12, toolTimeoutSec: 30 }
output: { schema: null }      # tuỳ chọn: ép đầu ra theo JSON schema
```
- Lưu: bảng `agents.definitions(key, version, spec jsonb, state draft|published|archived, created_by, created_at)`; `published` là bản mặc định khi gọi `key` không kèm version.
- Nhập/xuất file YAML/JSON (`copilot agent push|pull`) để quản lý bằng Git.
- Agent viết **trong code** thì viết bằng MAF (`AIAgent`) và đưa vào qua Maf adapter (§10) — không có loại agent code thứ ba.

## 4. Tool
```csharp
public static partial class TicketTools
{
    [AgentTool("ticket_update", "Cập nhật trạng thái ticket", SideEffect = true)]
    public static async ValueTask<TicketDto> UpdateAsync(
        ToolContext ctx,
        [Description("Mã ticket")] string ticketId,
        TicketStatus status,
        string? note = null,
        CancellationToken ct = default) { … }
}
```
- Generator sinh **lớp con `AIFunction`** (kiểu MEAI — agent MAF dùng được ngay): JSON Schema tham số (record lồng, enum, nullable, `[Description]`, `[Range]`…), `JsonTypeInfo`, `InvokeCoreAsync` không reflection, kèm `ToolDescriptor { key, description, sideEffect, schema, timeout }` trong `AdditionalProperties`.
- `ToolContext` cho tool: run id, user, workspace, `IServiceProvider` có scope, logger, cách phát `Custom` event.
- Nguồn tool hợp nhất qua `IToolSource`: nội bộ (generator), MCP (plugin), client (Chatbox khai lúc mở phiên), agent-as-tool (gọi agent khác như một tool — P2).

## 5. Model và BYOK
- Abstraction là **`IChatClient` của MEAI** (C-06). Client: OpenAI-compatible dùng `Microsoft.Extensions.AI.OpenAI` (spike S1 đạt); Anthropic dùng `IChatClient` tự viết trên HTTP + STJ source-gen (spike S4: SDK chính thức hỏng trong AOT; mẫu `AiProviders` t-platform). P1: **OpenAI-compatible** (OpenAI, DeepSeek, Gemini OAI-compat, vLLM, Ollama…) + **Anthropic Messages**.
- **BYOK (C-18):** connection có **chủ** (`instance` | `workspace` | `user`). Khi chạy, key được phân giải theo `RunContext.user`: key của người dùng → key của workspace → key mặc định instance (nếu policy workspace cho phép rơi xuống). Agent manifest khai **tier/model mong muốn**, không khai key; nếu chủ key không có model phù hợp → `PROVIDER_NO_ELIGIBLE_MODEL`.
- Chi phí, quota, circuit tính **theo connection** (tức theo chủ key); trace ghi `connection_id` + chủ, không bao giờ ghi key.
- Router: tier → connection khả dụng của chủ key (circuit) → quota TPM/RPM → ngân sách; retry → escalation; 429/5xx → fallback **trong cùng phạm vi key**.
- Đếm token: lấy từ `UsageDetails` của provider; ước lượng heuristic khi stream bị cắt.

## 6. Prompt template
Cú pháp con của Handlebars (C-12): `{{var}}`, `{{#if}}`, `{{#each}}`, `{{> partial}}`, `{{{raw}}}`; dữ liệu là `JsonNode`. Template là file trong `Prompts/` (đóng kèm) **hoặc** bản ghi DB có version (sửa từ Admin Dashboard). Biến hệ thống: `{{now}}`, `{{user.name}}`, `{{context.memory}}`, `{{tools}}`.

## 7. Governance & HITL
- Policy pack: danh sách luật `{ name, condition, action, priority, approvers? }`; điều kiện trên `tool_name`, `agent_key`, `args.*`, `user.role`, `env`; action `allow | deny | require_approval | warn | log`.
- Mặc định: tool `side_effect=true` → `require_approval` (trừ khi pack ghi đè); `deny` cho tool không có trong manifest.
- Kill-switch: theo agent, theo tool, toàn cục; có hiệu lực ở lần gọi model/tool kế tiếp.
- Approval: lưu `gov.approvals(id, run_id, tool, args_redacted, rule, state, decided_by, decided_at, expires_at)`; hết hạn → `rejected`; người duyệt có thể **sửa args** trước khi duyệt (ghi audit).
- Chống SSRF cho tool mạng: allowlist host theo policy (như `url_in_allowlist` của agentic-assistant).

## 8. Memory (P2)
`IContextProvider` trước run trả về đoạn ngữ cảnh (có trích nguồn), sau run nhận transcript để ghi:
- L1 thread: **đã có từ C-32** dưới dạng compact — xem §8a.
- L3 vector: `pgvector`, collection theo workspace/agent, embedding qua Providers; trả kèm `source_id` để trích dẫn.
- L2 graph: hoãn P3 (bảng cạnh trong Postgres trước, Memgraph tuỳ chọn).

## 8a. Context và compact (C-32)
- **Đo:** mỗi lần gọi model, `StepFinished` mang `system_chars`, `summary_chars`, `tool_chars`, `message_chars` của yêu cầu (`ContextSize`). Token vào do provider báo được chia theo tỉ lệ ký tự → phần tách system / tool / tóm tắt / tin nhắn; câu trả lời cộng vào tin nhắn.
- **Cửa sổ:** `Chat:ContextWindows` (tiền tố tên model dài nhất thắng, tên có `:` được giữ), mặc định `Chat:DefaultContextWindow`. Với Ollama phải khớp `OLLAMA_CONTEXT_LENGTH` của infra (16384), vì Ollama cắt prompt theo giá trị này chứ không theo cửa sổ huấn luyện.
- **Compact:** `runs.compactions`. Có ba cách kích hoạt:
  - `CompactThread` (nút "Tóm tắt ngay" hoặc `/compact [hướng dẫn]`);
  - tự động: `ThreadWriter` xếp một bản `auto` khi lần gọi cuối dùng ≥ `Chat:AutoCompactPercent` (mặc định 80) cửa sổ;
  - `CompactionWorker` (`SKIP LOCKED`) gọi `ThreadSummarizer` bằng model của người yêu cầu (BYOK, `/no_think`, `reasoning_effort=none`).
- **Lịch sử:** `ThreadTree.History` tìm compact `done` mới nhất nằm trên nhánh. Nội dung gửi = system prompt + `system: bản tóm tắt` + các tin nhắn sau điểm đó. Compact kế tiếp tóm tắt bản trước cộng phần mới. Nhánh rẽ trước điểm compact vẫn gửi nguyên văn.
- **Chatbox:** `GetThreadInsights` trả usage từng lượt, suy luận và tool call (lưu lại sau khi trả lời), các compact. UI có vòng context, bảng Context và mốc compact giữa hội thoại; tin nhắn đã bị tóm tắt hiện mờ.

## 9. Workflow (P2)
Đồ thị có trạng thái: node = agent | tool | điều kiện | người duyệt | song song/gộp; cạnh có điều kiện; trạng thái chung JSON. Mỗi node chạy như một run con (trace lồng nhau). Ưu tiên dùng **MAF Workflows** (qua adapter) thay vì tự viết engine, nếu chạy được trong tiến trình hoặc MAF runner. Mẫu đầu tiên: pipeline phần mềm Planner → Breakdown → Test Writer → Coder → Test Runner từ agentic-assistant.

## 10. MAF adapter (C-19)
Mục tiêu: **agent viết sẵn bằng MAF chạy được trong Copilot mà không sửa code**, đồng thời được hưởng lưu trữ, trace, governance, kênh proto, Admin Dashboard của Copilot.

| Hướng | Cách |
|---|---|
| MAF → Copilot | Dev MAF đăng ký factory bằng `services.AddCopilotMafAgent(key, ctx => …AIAgent, toolPatterns)` (gói `Copilot.Maf.Sdk`, không quét assembly — AOT). `MafEngine` đưa agent MAF sang `MafLoop`, còn lại sang `AgentLoop`. Run: gọi `RunStreamingAsync`, đổi `AgentResponseUpdate` → cùng bộ `RunEvent`. **Lịch sử hội thoại nằm trong checkpoint của Copilot**; mỗi lượt MAF chạy với session mới + toàn bộ lịch sử (không serialize `AgentSession`: MAF 1.19 để kiểu không có metadata AOT trong `AdditionalProperties`, và context JSON của nó là internal) |
| Copilot → MAF | Agent MAF nhận `IChatClient` của Copilot gắn `ProviderScope` (BYOK, quota, usage) và tool Copilot bọc **`ApprovalRequiredAIFunction`**: function-invoking client của MAF biến **mọi** tool call thành yêu cầu duyệt MEAI, governance Copilot trả lời — allow → tự duyệt, deny → từ chối kèm `GOV_DENIED`, require_approval → run treo chờ người (sửa args được: ghi vào yêu cầu trong lịch sử) |
| Governance | Bọc `AIAgent` bằng `DelegatingAIAgent` (kill-switch, run-level policy) giống `GovernanceEnforcingAgent` của agentic-assistant; tool-level qua function middleware |
| Chạy ở đâu | **Trong tiến trình** nếu spike S3 đạt AOT (cờ `maf.in_process`). Nếu không: **MAF runner** (`Copilot.MafRunner`, .NET JIT) nạp assembly agent MAF, nói `copilot.plugin.v1` (gRPC): server gửi `RunAgent`, runner stream sự kiện về; model call và tool call của agent trong runner **đi ngược về server** (`CallHostModel`, `CallHostTool`) để BYOK + governance + trace vẫn ở một chỗ |
| Đóng gói | Gói `Copilot.Maf.Sdk`: dev MAF đánh dấu `[CopilotAgent("key")]` trên factory trả `AIAgent`; runner đọc danh sách lúc khởi động |
| Kiểm chứng | Chạy lại agent MAF của agentic-assistant (vd. `DynamicPipelineAgent`) qua Copilot, trace đầy đủ, tool side-effect bị chặn chờ duyệt |

## 11. Decision model (C-21, C-22)
Họ provider thứ hai bên cạnh LLM chat: **model quyết định có kiểu** — TypeSafe (`https://api.typesafe.ai`, model `jev`) và server tự host cùng giao thức "System One". Không trả lời chat; nhận **trạng thái** + **câu hỏi có kiểu**, trả **đáp án có cấu trúc + độ tin cậy**. Giao thức lấy từ bản đã chạy trong t-platform (`AiProviders.DecideAsync`); khi làm sẽ đối chiếu lại tài liệu chính thức của TypeSafe.

### 11.1 Giao thức (đã đối chiếu docs.typesafe.ai, 2026-11-25)
```
POST {root}/v1/systemone          Authorization: Bearer <key BYOK>   (root chấp nhận có/không "/v1")
{ "model": "jev-latest",
  "state": "<văn bản trạng thái>",                 // string | object | array
  "questions": {
    "route":  { "type": "choice", "instructions": "Agent nào xử lý?", "criteria": { "billing": "…", "tech": "…" } },
    "risk":   { "type": "score",  "instructions": "Mức rủi ro", "criteria": ["thấp", "vừa", "cao"] },
    "refund": { "type": "noul",   "instructions": "Khách muốn hoàn tiền" } } }
→ { "model": "jev-1.14.0",
    "answers": { "route":  { "type": "choice", "choice": "tech", "confidence": 0.91, "probabilities": {…} },
                 "risk":   { "type": "score", "score": 0.4, "confidence": 0.8, "legend": {…}, "probabilities": {"0":…} },
                 "refund": { "type": "noul", "noul": 0.83 } },
    "usage": { "input_tokens": …, "output_tokens": … } }       // chỉ input tính tiền
GET {root}/v1/models  → { "models": [ { "name", "description", "release_date" } ] }  (hiện chỉ liệt kê alias)
```
- `choice`: `criteria` = object {tên lựa chọn: mô tả | null}, 1–255 lựa chọn; trả lựa chọn xác suất cao nhất + `confidence` 0–1.
- `score`: `criteria` = mảng mức theo thứ tự (mức 0, 1, …), 1–10 mức (văn bản tài liệu nói "ít nhất 2", schema cho 1); `score` = kỳ vọng theo xác suất, nằm giữa các mức.
- `noul`: câu yes/no → `noul` = xác suất "đúng" 0–1, **không có confidence**; `criteria` tuỳ chọn `{"true": …, "false": …}`. Ngưỡng gợi ý của TypeSafe 0,7 / 0,3 (khuyến nghị, không phải hành vi API).
- Context `jev-1.14.0` / `jev-1.13.0`: **64k token mỗi request, 32k mỗi câu hỏi** (state + một câu); header `TypeSafe-Danger-Zone-Long-Context: true` nâng lên 262k (chậm, kém chính xác hơn). Body ≤ 32 MiB. Alias `jev-latest`, `jev-preview` → `jev-1.14.0`.
- Đáp án `choice` không nằm trong `criteria` → `PROVIDER_BAD_RESPONSE`, không chấp nhận.

### 11.2 Trong Harness
```csharp
public interface IDecisionClient  { ValueTask<DecisionResult> DecideAsync(DecisionRequest request, CancellationToken ct); }   // wire (TypeSafe)
public interface IDecisionService { ValueTask<DecisionResult> DecideAsync(ProviderScope scope, DecisionRequest request,
                                                                          Func<DecisionResult>? heuristic, CancellationToken ct); } // BYOK + hạn chót
public sealed record DecisionRequest(string State, IReadOnlyList<DecisionQuestion> Questions, TimeSpan? Deadline = null, double? MinConfidence = null, string? Model = null);
public sealed record DecisionQuestion(string Id, DecisionKind Kind, string Instructions, IReadOnlyList<DecisionOption> Options);
public sealed record DecisionAnswer(DecisionKind Kind, string? Choice, double? Score, double? Value, double? Confidence, IReadOnlyDictionary<string, double>? Probabilities);
public sealed record DecisionResult(IReadOnlyDictionary<string, DecisionAnswer> Answers, string DecidedBy, UsageDetails? Usage, string? Fallback);
```
- Đi qua cùng pipeline với model chat: BYOK (key của user → workspace → instance), quota, circuit, trace (`span: decision`, ghi state rút gọn, câu hỏi, đáp án, confidence, `decided_by`).
- **Hạn chót cứng** mặc định 1,5 s; hết hạn / lỗi / confidence dưới ngưỡng → **heuristic dự phòng** do nơi gọi cung cấp; nếu không có heuristic → lỗi có mã. `decided_by` = `model:<id>` hoặc `heuristic`.

### 11.3 Ai dùng
| Nơi dùng | Câu hỏi | Dự phòng | Phase |
|---|---|---|---|
| Tool dựng sẵn `decide` | Agent LLM tự đặt câu hỏi có kiểu khi cần chọn chắc chắn | — (trả lỗi cho model) | P1 |
| Governance — đánh giá rủi ro tool call | `risk: score`, `action: choice{allow, require_approval, deny}` → chỉ được **siết** policy (không nới) | Luật policy tĩnh | P1 |
| Guardrail đầu vào | `injection: choice{safe, suspicious, attack}` | Bộ mẫu regex (như M15 t-platform) | P1 |
| Router agent | `route: choice{<agent keys>}` theo capability description | Agent mặc định | P2 |
| Triage tín hiệu (clone agentic-assistant) | `class: choice{noise, informational, actionable}` | Luật từ khoá | P3 |
| Eval | `pass: choice{yes, no}` hoặc `score` theo tiêu chí — thay/kèm LLM-as-judge | Tiêu chí xác định | P1 tối thiểu |
| Workflow — node điều kiện | Cạnh đi theo `choice` | Cạnh mặc định | P2 |

Manifest agent khai decision model riêng:
```yaml
decision:
  connection: typesafe-main      # hoặc tier: decision
  model: jev
  minConfidence: 0.7
  deadlineMs: 1500
```

### 11.4 Đối chiếu với tài liệu TypeSafe (xong 2026-11-25, đầu đợt P1 1.3)

Nguồn: docs.typesafe.ai (công khai). Mã t-platform đúng phần lớn; khác ở các điểm dưới, Copilot làm theo tài liệu.

| Điểm | t-platform | Tài liệu TypeSafe | Copilot |
|---|---|---|---|
| `noul` | Số thực, nghĩa chưa rõ | Xác suất câu yes/no là đúng, 0–1, không có confidence | `DecisionKind.Noul` → `DecisionAnswer.Value`, `Confidence = null`; chưa nơi nào trong Harness dùng |
| Giới hạn state | `jev` 32 000 token viết cứng, ký tự/3 | 64k/request, 32k/câu hỏi; tokenizer **không công bố** | Kiểm trước khi gửi: (state + câu hỏi dài nhất) / **2,5 ký tự/token** ≤ `llm.models.max_state_tokens` (mặc định 32 000); hệ số là cấu hình `Providers:Decision:CharsPerToken` |
| Rate limit | Không có | Theo **tổ chức**, token/s và request/s; số cụ thể trong console; không có `X-RateLimit-*`, SDK đọc `Retry-After` | RPM theo model (`rpm_limit`) trong tiến trình; đọc `Retry-After` vào `ProviderException.RetryAfter`; hạn chót 1,5 s vẫn thắng → heuristic |
| `nimble`, model khác | Có trong mã | Không có trong tài liệu | Không viết cứng tên model |

Bảng ánh xạ lỗi (chính thức, một chỗ: `ProviderErrors`):

| Lớp lỗi | Nhận biết | Mã Copilot | Circuit breaker | Hành động |
|---|---|---|---|---|
| Key sai / bị thu hồi | 401 (403 theo SDK) | `PROVIDER_KEY_INVALID` | **Không** mở | Báo chủ key; **không** rơi sang key khác |
| Hết hạn mức | 429 (+ `Retry-After` nếu có) | `RATE_LIMITED` | Không mở | Chat: key được phép kế tiếp; decision: heuristic |
| State quá dài | 400 có `max_tokens_exceeded`, 413 | `PROVIDER_STATE_TOO_LARGE` | Không mở | Lỗi của người gọi, không thử lại, **không** bị heuristic che |
| Request sai | 400 khác, 422 (`detail[]` kiểu FastAPI) | `PROVIDER_BAD_REQUEST` | Không mở | Như trên |
| Model không tồn tại | _404 — tài liệu không nói, tạm theo SDK_ | `PROVIDER_MODEL_NOT_FOUND` | Không mở | Báo admin |
| Server lỗi / quá tải / không kết nối | 5xx, **529**, timeout, lỗi mạng | `PROVIDER_UNAVAILABLE` | Mở (5 lỗi liên tiếp → 30 s) | Heuristic / key kế tiếp |
| Đáp án sai định dạng | Thiếu field, `choice` ngoài `criteria` | `PROVIDER_BAD_RESPONSE` | Mở | Heuristic |

Còn hỏi TypeSafe (không chặn): mã lỗi khi model không tồn tại; tokenizer để đếm chính xác; con số rate limit của tổ chức.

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
Union C# 15 trong `Harness.Abstractions`, ánh xạ 1-1 sang `copilot.v1.AgentEvent` (proto `oneof`) — **một định dạng** cho widget, DevTools, CLI (C-10). Mỗi sự kiện có `seq` tăng dần trong run để client nối lại bằng `after_seq`. `AgentResponseUpdate` của agent MAF được đổi sang cùng bộ sự kiện này:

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
Cú pháp con của Handlebars (C-12): `{{var}}`, `{{#if}}`, `{{#each}}`, `{{> partial}}`, `{{{raw}}}`; dữ liệu là `JsonNode`. Template là file trong `Prompts/` (đóng kèm) **hoặc** bản ghi DB có version (sửa từ DevTools). Biến hệ thống: `{{now}}`, `{{user.name}}`, `{{context.memory}}`, `{{tools}}`.

## 7. Governance & HITL
- Policy pack: danh sách luật `{ name, condition, action, priority, approvers? }`; điều kiện trên `tool_name`, `agent_key`, `args.*`, `user.role`, `env`; action `allow | deny | require_approval | warn | log`.
- Mặc định: tool `side_effect=true` → `require_approval` (trừ khi pack ghi đè); `deny` cho tool không có trong manifest.
- Kill-switch: theo agent, theo tool, toàn cục; có hiệu lực ở lần gọi model/tool kế tiếp.
- Approval: lưu `gov.approvals(id, run_id, tool, args_redacted, rule, state, decided_by, decided_at, expires_at)`; hết hạn → `rejected`; người duyệt có thể **sửa args** trước khi duyệt (ghi audit).
- Chống SSRF cho tool mạng: allowlist host theo policy (như `url_in_allowlist` của agentic-assistant).

## 8. Memory (P2)
`IContextProvider` trước run trả về đoạn ngữ cảnh (có trích nguồn), sau run nhận transcript để ghi:
- L1 thread: N lượt gần nhất + tóm tắt cuộn khi vượt ngân sách token.
- L3 vector: `pgvector`, collection theo workspace/agent, embedding qua Providers; trả kèm `source_id` để trích dẫn.
- L2 graph: hoãn P3 (bảng cạnh trong Postgres trước, Memgraph tuỳ chọn).

## 9. Workflow (P2)
Đồ thị có trạng thái: node = agent | tool | điều kiện | người duyệt | song song/gộp; cạnh có điều kiện; trạng thái chung JSON. Mỗi node chạy như một run con (trace lồng nhau). Ưu tiên dùng **MAF Workflows** (qua adapter) thay vì tự viết engine, nếu chạy được trong tiến trình hoặc MAF runner. Mẫu đầu tiên: pipeline phần mềm Planner → Breakdown → Test Writer → Coder → Test Runner từ agentic-assistant.

## 10. MAF adapter (C-19)
Mục tiêu: **agent viết sẵn bằng MAF chạy được trong Copilot mà không sửa code**, đồng thời được hưởng lưu trữ, trace, governance, kênh proto, DevTools của Copilot.

| Hướng | Cách |
|---|---|
| MAF → Copilot | `IAgentSource` của module Maf đăng ký `AIAgent` (từ code trong tiến trình, hoặc từ MAF runner) vào catalog với `kind = maf`, key + version. Run: gọi `RunStreamingAsync`, đổi `AgentResponseUpdate` → `AgentEvent`; `AgentSession` được serialize vào checkpoint của Copilot |
| Copilot → MAF | Agent MAF nhận `IChatClient` đã bọc middleware Copilot (trace, quota, BYOK) và tool `AIFunction` của Copilot đã bọc governance — nên mọi model call / tool call của agent MAF vẫn hiện trong trace và vẫn bị policy chặn/xin duyệt |
| Governance | Bọc `AIAgent` bằng `DelegatingAIAgent` (kill-switch, run-level policy) giống `GovernanceEnforcingAgent` của agentic-assistant; tool-level qua function middleware |
| Chạy ở đâu | **Trong tiến trình** nếu spike S3 đạt AOT (cờ `maf.in_process`). Nếu không: **MAF runner** (`Copilot.MafRunner`, .NET JIT) nạp assembly agent MAF, nói `copilot.plugin.v1` (gRPC): server gửi `RunAgent`, runner stream sự kiện về; model call và tool call của agent trong runner **đi ngược về server** (`CallHostModel`, `CallHostTool`) để BYOK + governance + trace vẫn ở một chỗ |
| Đóng gói | Gói `Copilot.Maf.Sdk`: dev MAF đánh dấu `[CopilotAgent("key")]` trên factory trả `AIAgent`; runner đọc danh sách lúc khởi động |
| Kiểm chứng | Chạy lại agent MAF của agentic-assistant (vd. `DynamicPipelineAgent`) qua Copilot, trace đầy đủ, tool side-effect bị chặn chờ duyệt |

## 11. Decision model (C-21, C-22)
Họ provider thứ hai bên cạnh LLM chat: **model quyết định có kiểu** — TypeSafe (`https://api.typesafe.ai`, model `jev`) và server tự host cùng giao thức "System One". Không trả lời chat; nhận **trạng thái** + **câu hỏi có kiểu**, trả **đáp án có cấu trúc + độ tin cậy**. Giao thức lấy từ bản đã chạy trong t-platform (`AiProviders.DecideAsync`); khi làm sẽ đối chiếu lại tài liệu chính thức của TypeSafe.

### 11.1 Giao thức
```
POST {root}/v1/systemone          Authorization: Bearer <key BYOK>   (root chấp nhận có/không "/v1")
{ "model": "jev",
  "state": "<văn bản trạng thái>",
  "questions": {
    "route":  { "type": "choice", "instructions": "Agent nào xử lý?", "criteria": { "billing": "…", "tech": "…" } },
    "risk":   { "type": "score",  "instructions": "Mức rủi ro của hành động", "criteria": ["…", "…"] } } }
→ { "answers": { "route": { "choice": "tech", "confidence": 0.91, "probabilities": {…} },
                 "risk":  { "score": 0.2, "confidence": 0.8 } },
    "usage": { "input_tokens": …, "output_tokens": … } }
GET {root}/v1/models               danh sách model
```
- Loại câu hỏi: `choice` (chọn một key trong `criteria`), `score` (điểm theo danh sách tiêu chí), `noul` (giá trị số — như t-platform; nghĩa chính xác cần xác nhận với TypeSafe). — xem §11.4.
- Giới hạn `state` theo model, lấy từ `llm.models.max_state_tokens` (mặc định ban đầu theo t-platform: `jev` 32 000 token, `nimble` 8 192, khác 2 000; ước lượng ký tự/3 — chưa xác minh, §11.4) → vượt thì **từ chối trước khi gửi** (`PROVIDER_STATE_TOO_LARGE`), không tự cắt.
- Đáp án `choice` không nằm trong `criteria` → lỗi `bad-response`, không chấp nhận.

### 11.2 Trong Harness
```csharp
public interface IDecisionClient   // không có tương đương trong MEAI/MAF → tự định nghĩa (C-05)
{
    ValueTask<DecisionResult> DecideAsync(DecisionRequest request, CancellationToken ct);
}
public sealed record DecisionRequest(string State, IReadOnlyList<DecisionQuestion> Questions, TimeSpan? Deadline = null);
public sealed record DecisionQuestion(string Id, DecisionKind Kind, string Instructions, IReadOnlyList<DecisionOption> Options);
public sealed record DecisionResult(IReadOnlyDictionary<string, DecisionAnswer> Answers, string DecidedBy, double? MinConfidence, UsageDetails? Usage);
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

### 11.4 Điểm chưa xác minh với tài liệu TypeSafe
Giao thức ở §11.1 chép từ **mã t-platform**, chưa đối chiếu tài liệu chính thức của TypeSafe. Bốn điểm dưới chưa chắc; thiết kế **không viết cứng** chúng, để sửa sau chỉ là đổi cấu hình/bảng ánh xạ.

| Điểm | t-platform đang làm | Chưa rõ | Ảnh hưởng nếu sai | Copilot thiết kế để chịu được |
|---|---|---|---|---|
| Loại câu hỏi `noul` | Trả một số thực trong field `noul`; gửi `criteria` dạng object nếu có option | Nghĩa của con số, khoảng giá trị, cách gửi `criteria` | Đặt sai chỗ dùng (risk, guardrail, eval); kiểu `DecisionKind` sai | P1 chỉ dùng `choice` và `score`; `noul` có trong kiểu nhưng **không nơi nào trong Harness dùng** cho tới khi xác minh |
| Giới hạn state của `jev` | Viết cứng 32 000 token (`nimble` 8 192, khác 2 000), ước lượng ký tự/3 — spike S12 đo tiếng Việt ≈ 2,65 ký tự/token (o200k), tức ký tự/3 đếm thiếu ~13 % | Giới hạn thật; cách TypeSafe đếm token (tiếng Việt có dấu tốn nhiều token hơn) | Giới hạn thấp hơn thật → từ chối oan; cao hơn thật → gửi rồi mới lỗi, tốn hạn chót 1,5 s | Giới hạn là cột `llm.models.max_state_tokens` (admin sửa được), hệ số ước lượng là cấu hình; giá trị t-platform chỉ là mặc định ban đầu |
| Mã lỗi | Gom thô 4 nhóm: `timeout`, `unreachable`, `rejected`, `bad-response` | HTTP status + body lỗi cho từng trường hợp | Circuit breaker ngắt cả connection vì một người nhập key sai | Bảng ánh xạ lỗi theo `provider_type` (dưới), đặt ở một chỗ trong Providers |
| Rate limit | Không có gì riêng | Đơn vị (request hay token / phút), theo key hay tài khoản, header `Retry-After` / `X-RateLimit-*` | Đốt hết hạn mức của người dùng; chờ sai thời gian | Quota RPM/TPM theo connection (C-18) là cột cấu hình; đọc `Retry-After` nếu có, nhưng hạn chót 1,5 s thắng → chuyển heuristic |

Bảng ánh xạ lỗi mục tiêu (cột "Nhận biết" điền sau khi đối chiếu):

| Lớp lỗi | Nhận biết | Mã Copilot | Circuit breaker | Hành động |
|---|---|---|---|---|
| Key sai / bị thu hồi | _(chờ xác minh — tạm: 401/403)_ | `PROVIDER_KEY_INVALID` | **Không** mở | Báo chủ key; không thử key khác trừ khi policy BYOK cho phép rơi về key workspace/instance |
| Hết hạn mức | _(tạm: 429)_ | `RATE_LIMITED` | Không mở | Chờ nếu còn trong hạn chót, không thì heuristic |
| State quá dài | _(tạm: 400/413 kèm thông điệp)_ | `PROVIDER_STATE_TOO_LARGE` | Không mở | Lỗi của người gọi, không thử lại |
| Model không tồn tại | _(tạm: 404 / 400)_ | `PROVIDER_MODEL_NOT_FOUND` | Không mở | Báo admin, đánh dấu model `unavailable` |
| Server lỗi / quá chậm / không kết nối được | 5xx, timeout, lỗi mạng | `PROVIDER_UNAVAILABLE` | Mở | Heuristic; connection khác cùng chủ key nếu có |
| Đáp án sai định dạng | Thiếu field, `choice` ngoài `criteria` | `PROVIDER_BAD_RESPONSE` | Đếm như lỗi server | Heuristic |

**Khi nào đối chiếu:** đầu đợt **P1 1.3**, trước khi viết `IDecisionClient` ([50/01](../50-lo-trinh/01-lo-trinh.md)). Không chặn P0. Nguồn: tài liệu công khai của TypeSafe; phần nằm sau đăng nhập (`console.typesafe.ai`) cần người dùng cung cấp. Kết quả: điền bảng trên, sửa §11.1, chuyển các ô "tạm" thành chính thức, xoá mục ở [50/02 §4](../50-lo-trinh/02-p0-nen-tang.md).

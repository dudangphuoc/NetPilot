# 10/02 — Khảo sát bộ MAF (agentic-assistant, tetheron)

> Tham khảo. Nguồn: `../agentic-assistant` (trợ lý AI nội bộ) và `../tetheron` (chat/call + cùng nền AI). Cả hai dùng **Microsoft Agent Framework** (`Microsoft.Agents.AI` 1.13) trên .NET 10, EF Core, DispatchR, MVC. Agent runtime port từ `maestro-agent`.

## 1. Gói đang dùng và mức rủi ro AOT

| Gói | Dùng cho | AOT | Copilot |
|---|---|---|---|
| `Microsoft.Agents.AI` (+ Abstractions, OpenAI) 1.13 | `AIAgent`, `ChatClientAgent`, `DelegatingAIAgent`, session | **Đạt AOT** (S3 bản 1.19, S15 bản 1.28) — trừ serialize session sau luồng duyệt (lỗi ở cả 1.19, 1.28 → C-25) | **Giữ làm adapter** (C-19), chạy trong tiến trình (1.7); **repo dùng 1.28** (MEAI 10.11) |
| `Microsoft.Agents.AI.Harness` 1.28 (mới) | `HarnessAgent`: pipeline có sẵn (function invocation, lưu lịch sử, compaction, auto-approval, loop evaluator) | **Đạt AOT** (S15) | Đáng xem lại khi làm compaction/loop: có thể dùng thay phần tự viết |
| `Microsoft.Agents.AI.Workflows` 1.28 | Workflow agent tuần tự/song song, checkpoint | **Đạt AOT** (S15, sequential in-process) | Ứng viên cho module Workflows (P2, 20/04 §9) |
| `Microsoft.Agents.AI.Declarative` 1.28-rc1 / `Workflows.Declarative` | Agent/workflow từ YAML (PowerFx) | Chạy được nhưng 88 cảnh báo reflection (S15); Workflows.Declarative chưa thử | Không dùng mặc định; manifest Copilot tự quản (1.4) |
| `Microsoft.Agents.AI.Anthropic` 1.28 | Agent trên SDK Anthropic | **Không đạt** (S15, như S4) | Dùng `AnthropicChatClient` tự viết (C-21) |
| `Microsoft.Agents.AI.A2A`, `.Mcp`, `.Tools.Shell` 1.28 | Agent A2A từ xa, MCP skill, tool shell (bọc approval) | Đạt AOT ở phần đã gọi (S15); chưa chạy với server thật | A2A/MCP cho P2; shell tool chỉ sau governance + sandbox |
| `Microsoft.Extensions.AI.OpenAI` 10.7 | `IChatClient`, `AITool`, function invocation | **Đạt AOT** (spike S1, S2, S2b — kể cả `AIFunctionFactory` khi có serializer source-gen) | **Abstraction lõi** (C-06); tool sinh bằng generator |
| `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore` (preview) | Endpoint `/ag-ui` | — | Không dùng: kênh chat là proto (C-10) |
| `A2A`, `A2A.AspNetCore` 0.3.1-preview | `/a2a` + agent card | Cần spike | Dùng nếu đạt AOT (P2) |
| `Microsoft.AgentGovernance` 4.0 (+ Extensions) | Policy YAML, chặn tool, kill-switch | Cần spike (S13) | Dùng nếu đạt; không thì engine tự viết cùng định dạng (C-13) |
| `Handlebars.Net` | Template prompt | Reflection | Renderer tự viết (C-12) |
| EF Core + Npgsql EF, `Infrastructure.EFCore`, DataProtection.EF | Lưu trữ | **Không AOT** | `.sql` + generator (C-02) |
| `DispatchR.Mediator`, `Scrutor` | CQRS, quét DI | Quét assembly | CQRS sinh mã của t-platform |
| MVC, Asp.Versioning, Swashbuckle | REST | Không AOT | Connect/gRPC + minimal API |
| `StackExchange.Redis`, `RabbitMQ.Client`, `Neo4j.Driver`, `Qdrant.Client` | L1, bus, L2, L3 | Tuỳ | Hoãn; Postgres + pgvector (C-11) |
| `Microsoft.Playwright`, `Octokit`, `SlackNet`, WikiClient | Tool web, GitHub, Slack, Wikipedia | Nặng / reflection | Đưa ra **MCP server ngoài** (C-08) |

## 2. Tính năng cần clone

| Tính năng (nơi ở trong agentic-assistant) | Mô tả | Module Copilot | Phase |
|---|---|---|---|
| Manifest agent (`Domain/Agents/AgentDefinitionRecord`, `IAgentDefinition`) | Agent là **dữ liệu**: key, version bất biến, capability description, prompt template key, retrieval policy, tool bindings, model binding; thêm agent = thêm dòng, không thêm class | Agents | P1 |
| Hydrator (`Dynamic/Runtime/ManifestHydrator`) | Nạp manifest → render prompt → chọn model → dựng `IChatClient` → gắn tool → bọc governance → agent tạm | Runtime | P1 |
| Prompt builder (`PromptBuilding/*`, `Prompts/**`, `template-registry.json`) | Template `base/domain/roles`, partial, pack có owner + version, chèn ngữ cảnh truy hồi | Agents | P1 |
| Model routing (`ModelRouting/ModelRouter`, `ModelCatalog`, `CapabilityTier`, `ModelBinding`) | Tier `cheap/standard/reasoning`, primary + fallbacks, escalation khi retry, trần chi phí mỗi run | Providers | P1 |
| Quota (`Quota/QuotaEnforcingChatClient`, `RedisQuotaGuard`, `HeuristicTokenCounter`) | TPM/RPM theo provider, đếm token ước lượng, 429 → fallback | Providers | P1 (Postgres/in-proc) |
| BYOK (`Domain/Providers/ProviderConfig`, `ProviderConfigCache`, `ProtectedSecret`) | Key mã hoá at-rest, giải mã trong bộ nhớ lúc gọi, không bao giờ trả ra DTO/log | Providers | P1 |
| `DisableThinkingModePolicy` | Tắt thinking cho model/tier không cần | Providers | P1 |
| Tool registry (`Tools/IToolRegistry`, `ToolCatalog`, `IAgentToolProvider`) | Tra tool theo key, mô tả, loại trừ | Tools | P1 |
| Plugins (`Plugins/*`) | WebReader, WebBrowser (Playwright), Wikipedia, SourceControl, KnowledgeGraph, CodebaseContext, WorkspaceQuery, `HitlActionTool` | Tools / MCP ngoài | P2 |
| Governance (`Governance/*`, `policies/*.yaml`) | Policy chế độ AuditOnly/Enforce, `GovernanceEnforcingAgent`, `GovernanceBlockMarker`, kill-switch, allowlist URL (chống SSRF), DID `did:mesh:…` | Governance | P1 (bản tối thiểu) → P2 |
| HITL (`Domain/Hitl/PendingAction`, `/hitl/pending|approve|reject`) | Hành động đổi trạng thái chờ duyệt | Governance/HITL | P1 |
| Chat history (`Domain/Chat`, `ChatHistoryWriter`) | Session + message | Runs (thread) | P1 |
| Memory 3 tầng (`IShortTermMemory`, `IKnowledgeGraph`, `IVectorMemory`) | L1 Redis, L2 Memgraph, L3 vector | Memory | P2 (L1, L3 pgvector) · P3 (L2) |
| Semantic router (`Discovery/SemanticAgentRouter`, `AgentIndexingService`, `ToolIndexingService`) | Chọn agent/tool theo ngữ nghĩa câu hỏi | Agents/Tools | P2 |
| `ChatQueryRouter` | Phân loại câu hỏi để định tuyến | Runtime | P2 |
| Dispatch (`Dispatch/*`: RabbitMQ queue, `AgentProcessor`, `AgentIdempotencyGuard`, `IAgentResultBus`) | Chạy agent bất đồng bộ, chống chạy trùng theo event hash | Runtime (hàng đợi Postgres `SKIP LOCKED`) | P2 |
| Observability (`ActivityLog`, `ActivityEvent`, `AgentActivitySource`) | Span `agent.model_select`, sự kiện hoạt động | Observability | P1 |
| Host AG-UI + A2A (`SelfHosted/AgentHost.cs`) | `/ag-ui`, `/ag-ui/info`, `/a2a` + well-known agent card | Channels: chat bằng proto (thay AG-UI) · A2A | P1 (chat proto) · P2 (A2A) |
| Agent MAF viết sẵn (`DynamicPipelineAgent`, `MaestroAgentFactory`, `IngestionAgentFactory`) | `AIAgent` dựng bằng code | **Maf adapter** — chạy nguyên trạng | P1 |
| Auth Zitadel JWT | Xác thực người dùng | Identity | P2 (tuỳ chọn OIDC) |
| Ingestion Slack/Jira, Incident triage | Hứng tín hiệu, lọc nhiễu, gom sự cố | Connectors (module mẫu) | P3 |
| Pipeline phần mềm (Planner → Task Breakdown → Test Writer → Coder → Test Runner) | Pack prompt `core` | Workflows (ví dụ) | P2 |

## 3. Tetheron khác gì
Cùng lõi AI như agentic-assistant (Providers, Agents, HITL, memory), thêm miền **chat người↔người, gọi P2P/SFU, identity/contacts, feed**, realtime **SignalR + MessagePack**, app **Flutter**. Với Copilot: chỉ lấy lõi AI; phần realtime/calling không thuộc harness. Ý tưởng đáng giữ: kênh realtime cho thông báo HITL tới thiết bị di động (P3).

## 4. Bài học
- Đặt cả runtime trong một assembly Infrastructure cho nhanh đã làm **vỡ ranh giới tầng** (namespace `Application.*` nằm trong Infrastructure) → Copilot tách module rõ, gate kiểm.
- Nhiều phần là **stub/NoOp** khi thiếu backend (Qdrant, RabbitMQ, Memgraph) → Copilot nên có **một backend thật mặc định** (Postgres) cho mỗi contract, không chỉ stub.
- Manifest lưu JSON dạng chuỗi trong cột → Copilot dùng `jsonb` + kiểu có `JsonTypeInfo`, kiểm schema khi ghi.
- Governance chạy chế độ `AuditOnly` mặc định → Copilot mặc định **require_approval cho tool side-effect**, AuditOnly chỉ ở môi trường dev.

# 40 — Danh mục module

Mỗi module một file theo [template](_template.md); spec chi tiết viết khi tới phase của module. Tầng và phụ thuộc theo [20/03](../20-kien-truc/03-mo-hinh-module.md).

| Mã | Module | Tầng | Phase | Clone từ (bộ MAF / t-platform) | Phạm vi P1 |
|---|---|---|---|---|---|
| H00 | **Harness** (thư viện lõi, không phải module) | — | P1 | MEAI `IChatClient`/`AIFunction`, MAF `AIAgent`, `ManifestHydrator` | Vòng lặp trên kiểu MEAI, pipeline, sự kiện, checkpoint, generator `AIFunction`, renderer template |
| H01 | Identity | Kernel | P1 | t-platform M01 (rút gọn) | User, workspace, vai trò, API key, embed key, token phiên |
| H02 | Observability | Kernel | P1 | `ActivityLog`, OTel t-platform | Span run/model/tool, lưu `runs.spans`, usage token/chi phí |
| H03 | Providers (BYOK) | Foundation | P1 | `ProviderConfig`, `ModelRouter`, `ModelCatalog`, `Quota*`, t-platform `AiProviders/AiCircuits/AiLimiter` | **BYOK** chủ key user/workspace/instance, xoay/kiểm key, model + tier, router + fallback + escalation, quota, circuit; **LLM chat** (OpenAI-compat + Anthropic) và **decision model** (TypeSafe `jev` / System One) + tool `decide` |
| H04 | Tools | Foundation | P1 | `IToolRegistry`, `ToolCatalog`, `Plugins/*` | Catalog hợp nhất (generator, MCP HTTP, client), thử tool, ghi đè cấu hình |
| H05 | Governance & HITL | Foundation | P1 | `MaestroGovernance`, `GovernanceEnforcingAgent`, kill-switch, `PendingAction`, `policies/*.yaml` | Policy pack, require_approval mặc định cho side-effect, approval (sửa args), kill-switch, audit |
| H06 | Agents | Foundation | P1 | `AgentDefinitionRecord`, `PromptBuilderService`, `template-registry.json` | Manifest có version (draft/published), template prompt có version, import/export YAML |
| H07 | Runs & Threads | Core | P1 | `ChatSession`, `ChatHistoryWriter`, `AgentProcessor`, `AgentIdempotencyGuard` | Lưu thread/run/step, checkpoint + resume, hàng đợi run nền, replay |
| H08 | Memory | Core | P2 | `IShortTermMemory/IKnowledgeGraph/IVectorMemory`, `PostgresVectorMemory` | (P1 chỉ lịch sử thread + tóm tắt cuộn) |
| H09 | Evals | Products | P1 tối thiểu | t-platform M15 (eval theo tiêu chí) | Bộ case, tiêu chí xác định (contains/regex/schema), chạy với model thật hoặc kịch bản, so sánh version |
| H10 | Workflows | Products | P2 | Pipeline Planner→…→Test Runner (chưa port ở agentic-assistant) | — |
| H11 | Knowledge (RAG ingest) | Products | P2 | `Ingestion`, `reindex-jira` | — |
| H12 | Connectors (Slack, Jira, GitHub…) | Products | P3 | `SlackNet`, Jira ingestion, `SourceControlTool`, triage → Incident | — (dạng plugin MCP) |
| H13 | Channel Connect (proto) | Channels | P1 | t-platform gRPC; thay `MapAGUI` | `ChatService` (stream `AgentEvent`, tool client, nối lại) + mọi service quản trị cho widget/Admin Dashboard/CLI/SDK |
| H14 | Maf adapter | Products | P1 | Agent MAF của agentic-assistant (`DynamicPipelineAgent`, factories) | Đăng ký `AIAgent` vào catalog, chạy qua pipeline Copilot; trong tiến trình hoặc MAF runner (plugin gRPC) |
| H15 | Channel MCP server | Channels | P2 | t-platform `McpServer` | — |
| H16 | Channel A2A | Channels | P2 | `MapA2A`, agent card | — |
| H17 | Adapter AG-UI / OpenAI-compatible | Channels | P3 (nếu cần) | `MapAGUI` | — |

Sản phẩm (không phải module backend): **Admin Dashboard** ([30/01](../30-ui/01-admin-dashboard.md)), **Chatbox UI** ([30/02](../30-ui/02-chatbox.md)), **CLI** (`copilot db|agent|eval|plugin`), **SDK** .NET/JS.

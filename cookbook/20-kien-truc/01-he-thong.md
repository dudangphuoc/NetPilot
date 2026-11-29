# 20/01 — Kiến trúc hệ thống

Quyết định nền: C-01, C-03, C-05, C-07, C-08, C-10, C-11, C-17, C-18, C-19 ([sổ quyết định](../00-tong-quan/03-quyet-dinh.md)).

## 1. Thành phần

```
                    ┌──────────────────────────── COPILOT SERVER (1 binary AOT) ─────────────────────────────┐
 Chatbox UI ───────►│ Channels                                                                               │
 Admin Dashboard ─────────►│  ├─ Connect / gRPC-Web (proto)   ChatService (stream AgentEvent) + API quản trị        │
 CLI / SDK ────────►│  ├─ /mcp                          MCP server (P2)                                       │
 Agent khác ───────►│  └─ /a2a/{agent}                  A2A + agent card (P2)                                 │
                    │ Harness runtime: vòng lặp agent trên kiểu MEAI/MAF · pipeline middleware · run nền    │
                    │ Modules: Providers(BYOK) · Agents · Tools · Governance · Runs · Memory · Evals · Maf  │
                    │ Kernel: CQRS sinh mã · Data (.sql) · Outbox · IClock · SecretBox · OTel              │
                    └──────┬──────────────────────┬────────────────────────────┬─────────────────────────────┘
                           │                      │                            │ gRPC copilot.plugin.v1 / MCP
                  PostgreSQL + pgvector   LLM providers (HTTP)          Plugin tiến trình ngoài
                  (schema theo module)    key BYOK của user/workspace   ├─ MAF runner (.NET JIT, agent MAF)
                                                                         ├─ MCP server (browser, github…)
                                                                         └─ connector (P3)
```

| Thành phần | Vai trò | Giữ sự thật về |
|---|---|---|
| `copilot-server` | Host AOT duy nhất ráp toàn bộ module + channel (C-17: chưa có chế độ nhúng) | — |
| PostgreSQL | Kho duy nhất (C-11) | Manifest, run, thread, checkpoint, approval, trace, memory, policy, key BYOK (mã hoá), usage |
| LLM provider | Bên ngoài, gọi bằng key của chủ key | — |
| MAF runner | Plugin tiến trình .NET JIT chứa agent MAF không chạy được AOT (C-19, tuỳ spike S3) | — |
| Plugin MCP | Tiến trình ngoài, host quản lý vòng đời (stdio) hoặc trỏ URL (HTTP) | Tool ngoài |
| `devtools` (web tĩnh) | SPA phục vụ bởi server hoặc Nginx | — |
| `chat` (web tĩnh) | Chatbox UI tại `/` (C-23) | Trạng thái UI phiên chat |

Lõi `Copilot.Harness` vẫn **không phụ thuộc DB/ASP.NET** (store qua interface) — không để phát hành bản nhúng, mà để giữ ranh giới sạch và cho plugin nhúng sau này dùng lại.

## 2. Luồng chính

| Luồng | Đường đi |
|---|---|
| Chat qua Chatbox / Playground | Client → `ChatService.Stream(StreamRequest)` (server streaming) → Runtime → Provider (key BYOK) → (tool) → `AgentEvent` stream về |
| Tool phía client | Runtime phát `ToolCallStart/Args/End` cho tool client khai trong request → run `awaiting_client` → client gọi `ChatService.SubmitToolResult` → Runtime resume từ checkpoint, client mở lại stream với `after_seq` |
| Duyệt HITL | Tool `require_approval` → run `awaiting_approval`, phát `ApprovalRequested` → người duyệt (Chatbox hoặc Admin Dashboard) → `GovernanceService.Approve` → outbox → Runtime resume |
| Agent MAF | Run có `agent.kind = maf` → Maf adapter: trong tiến trình gọi `AIAgent.RunStreamingAsync`; hoặc gửi sang MAF runner qua gRPC, nhận `AgentResponseUpdate` → đổi thành `AgentEvent`; tool của Copilot mà agent MAF gọi đi ngược về server qua governance |
| Admin Dashboard xem trace | `RunService.WatchRun` (server stream); run cũ đọc từ `runs.steps` / `runs.spans` |
| Agent gọi tool MCP | Runtime → Tools module → MCP client → plugin → kết quả (qua governance) |
| Run nền / theo lịch | Hàng đợi Postgres `FOR UPDATE SKIP LOCKED` → worker trong tiến trình → Runtime |

## 3. Khi một phần hỏng
| Sự cố | Hệ thống làm gì |
|---|---|
| Provider lỗi / 429 / key BYOK sai | Circuit breaker theo connection; fallback model theo `ModelBinding` **trong phạm vi key người dùng được phép dùng**; key sai → `PROVIDER_KEY_INVALID`, báo chủ key |
| Server khởi động lại giữa run | Checkpoint sau mỗi step; run `running` quá hạn heartbeat → `interrupted`, resume được (trừ khi step cuối là tool side-effect chưa xác nhận) |
| MAF runner / plugin MCP chết | Host khởi động lại theo backoff; run đang chạy trên runner → `interrupted`; tool của plugin báo `unavailable` cho model |
| Client mất stream | Run vẫn chạy tới hết; client mở lại stream với `after_seq` để nhận phần còn thiếu |

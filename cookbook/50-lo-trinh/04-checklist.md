# 50/04 — Checklist tiến độ

> Rà soát 2026-11-25, đối chiếu [lộ trình](01-lo-trinh.md) với mã trong repo. ✅ xong · 🟡 một phần · ⬜ chưa · ⏸ hoãn có lý do. Chi tiết từng đợt: [P0](02-p0-nen-tang.md), [nhật ký P1](03-p1-nhat-ky.md).

## Tổng

| Phase | Tiến độ |
|---|---|
| P0 Nền tảng & spike | ✅ 7/8 việc (DocGen ⬜) |
| P1 Harness MVP + DevTools + Chatbox UI | 🟡 3/11 đợt xong, 2 đợt một phần · cổng nghiệm thu 0/9 (2 mục một phần) |
| P2, P3 | ⬜ |

## P0

| # | Việc | | Ghi chú |
|---|---|---|---|
| P0-1 | Khung repo | ✅ | slnx, props, BannedSymbols, `CLAUDE.md` |
| P0-2 | Framework từ t-platform | ✅ | Cqrs, Data, Security (+ generators); `Copilot.Hosting` chưa tách — gộp trong Channels/Server |
| P0-3 | Gate | 🟡 | CodeGate ✅ · DocGen ⬜ (bản t-platform gắn chặt ControlPlane) |
| P0-4 | Mô hình module | ✅ | `modules.json`, `[HarnessModule]`, generator, gate bắt phụ thuộc ngược |
| P0-5 | Spike S1–S14 | ✅ | S1–S13 có kết luận · S14 ⏸ (MAF chạy được trong tiến trình) |
| P0-6 | Hello-harness | ✅ | |
| P0-7 | Chốt ADR theo spike | ✅ | C-06, C-08, C-09, C-12, C-13, C-19, C-21 |
| P0-8 | Proto khung | ✅ | `common`, `events`, `chat`, `identity`, `plugin` |

## P1 — theo đợt

| Đợt | | Đã có | Còn thiếu |
|---|---|---|---|
| 1.1 Lõi | ✅ | AgentLoop tự điều khiển tool, duyệt, tool client, checkpoint/resume, max steps, timeout, renderer template, `ScriptedChatClient`, 16 kịch bản | Tool call song song thật; `IContextProvider` (P2) |
| 1.2 Dữ liệu & danh tính | ✅ | Schema `platform`/`iam`, vai trò, API key, embed key, mediator chung, `IdentityService`, CLI `db`/`admin bootstrap`, 16 kịch bản DB + gRPC | Dispatcher outbox |
| 1.2b Đăng nhập phiên | ✅ | Mật khẩu PBKDF2, khoá sau 5 lần sai, session cookie `HttpOnly`+`SameSite=Strict`, chặn cookie khác origin, đăng xuất, đổi mật khẩu (đăng xuất phiên khác), `AuthService`, 9 kịch bản | OIDC (P2); trang đăng nhập (làm cùng 2 UI) |
| 1.3 Provider + BYOK + decision | ⬜ | Chỉ một connection tĩnh từ cấu hình + middleware `reasoning_effort` | Connection có chủ, SecretBox, phân giải key, router/fallback, quota, circuit, usage; Anthropic `IChatClient` tự viết; TypeSafe `IDecisionClient`, tool `decide`; đối chiếu tài liệu TypeSafe |
| 1.4 Agent & tool | ⬜ | Catalog agent/tool trong bộ nhớ | Manifest lưu DB có version (draft/published), template DB, MCP client, thử tool, `AgentService`/`ToolService` |
| 1.5 Governance & run | ⬜ | Giao diện `IToolMiddleware`/`IRunMiddleware`; checkpoint trong bộ nhớ | Engine policy YAML, kill-switch, audit, **lưu thread/run/step/span vào Postgres**, hàng đợi run nền, replay |
| 1.6 Kênh chat proto | 🟡 | `ChatService.Stream` | `Resume`, `SubmitToolResult`, `Cancel`, `OpenSession`, heartbeat, siết xác thực; `ThreadService`; duyệt từ UI |
| 1.7 MAF adapter | ⬜ | Spike S3 chứng minh khả thi | Module `Maf`, `Copilot.Maf.Sdk` |
| 1.8 DevTools | ⬜ | — | Toàn bộ ([30/01](../30-ui/01-devtools.md)) |
| 1.9 Chatbox UI | ⬜ | Trang thử `wwwroot/index.html` (không phải sản phẩm) | Toàn bộ ([30/02](../30-ui/02-chatbox.md)) |
| 1.10 Eval tối thiểu | 🟡 | `ScriptedChatClient`, `tools/Copilot.Scenarios` (32 kịch bản) | Bộ eval theo agent (`EvalService`), chạy trong CI |

## Cổng nghiệm thu P1

| # | Hành trình | | Chặn bởi |
|---|---|---|---|
| 1 | Admin thêm connection, người dùng thêm key riêng, test, usage đúng chủ | ⬜ | 1.3, 1.8 |
| 2 | TypeSafe trả `choice` + confidence; ngắt mạng → heuristic | ⬜ | 1.3 |
| 3 | Builder tạo agent trong DevTools, gắn tool nội bộ + MCP + client, thử, xem trace | ⬜ | 1.4, 1.5, 1.8 |
| 4 | 10 case eval, đạt ≥ 8, publish | ⬜ | 1.4, 1.10 |
| 5 | Người dùng chat trên **Chatbox UI** bằng key của mình; thẻ duyệt → tool chạy | ⬜ | 1.3, 1.5, 1.6, 1.9 |
| 6 | Agent MAF có sẵn chạy từ Chatbox và Playground, bị chặn chờ duyệt | ⬜ | 1.7 |
| 7 | Thu hồi key giữa chừng → `PROVIDER_KEY_INVALID` | ⬜ | 1.3 |
| 8 | Khởi động lại server khi đang chờ duyệt → duyệt → chạy tiếp; UI nối lại | 🟡 | Lõi đã đạt (kịch bản `resume_after_restart_from_checkpoint`); còn 1.5 (lưu DB), 1.6 |
| 9 | Server AOT 0 cảnh báo, khởi động < 300 ms | 🟡 | 0 cảnh báo ✅ · ~30 ms khi chưa có DB; chưa đo lại từ khi có Postgres |

## Việc tồn đọng ngoài đợt
- ⬜ Đối chiếu giao thức TypeSafe với tài liệu chính thức ([20/04 §11.4](../20-kien-truc/04-agent-runtime.md)).
- ⬜ Ghim bản vá `Microsoft.Bcl.Memory` khi đưa tokenizer vào (NU1903).
- ⬜ Thử stream qua Nginx/TLS (spike S5 mới thử trực tiếp).
- ⬜ Xoá `tools/prototypes/out` (633 MB, đã gitignore) khi không cần nữa.

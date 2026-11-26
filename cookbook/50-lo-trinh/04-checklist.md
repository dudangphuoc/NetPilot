# 50/04 — Checklist tiến độ

> Rà soát 2026-11-25, đối chiếu [lộ trình](01-lo-trinh.md) với mã trong repo. ✅ xong · 🟡 một phần · ⬜ chưa · ⏸ hoãn có lý do. Chi tiết từng đợt: [P0](02-p0-nen-tang.md), [nhật ký P1](03-p1-nhat-ky.md).

## Tổng

| Phase | Tiến độ |
|---|---|
| P0 Nền tảng & spike | ✅ 7/8 việc (DocGen ⬜) |
| P1 Harness MVP + DevTools + Chatbox UI | 🟡 7/11 đợt xong, 4 đợt một phần · cổng nghiệm thu 2/9 (3 mục một phần) |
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
| 1.3 Provider + BYOK + decision | ✅ | Connection có chủ, SecretBox, phân giải key theo policy, fallback, circuit, RPM, usage; Anthropic `IChatClient` tự viết; TypeSafe + hạn chót + heuristic; tool `decide`; `ProviderService`; 24 kịch bản | Escalation theo tier, trần chi phí; thử với key thật |
| 1.4 Agent & tool | ✅ | Manifest DB có version (draft/published, ghim version khi run), template partial, catalog DB + built-in, MCP HTTP (`server__tool`, chặn SSRF, side effect mặc định), `TestTool`, `AgentService`/`ToolService`; 14 kịch bản | Import/export YAML, archive, ghi đè cấu hình tool, MCP stdio |
| 1.5 Governance & run | 🟡 | Engine policy YAML, kill switch, audit, run/sự kiện/approval trong Postgres, duyệt sửa args + resume nền, huỷ, `interrupted`, `RunService`/`GovernanceService`; 12 kịch bản | Hàng đợi `SKIP LOCKED`, replay, span, ép `approvers`, `WatchRuns` |
| 1.6 Kênh chat proto | ✅ | Lượt chat chạy nền + nối lại `after_seq`, heartbeat 20 s, bắt buộc đăng nhập, `Stream/Regenerate/Resume/SubmitToolResult/Cancel`, thread cây (sửa câu hỏi, regenerate), `ThreadService`; 10 kịch bản | `OpenSession` (P3), tiêu đề bằng model, huỷ xuyên tiến trình |
| 1.7 MAF adapter | ✅ | `Copilot.Maf.Sdk`, module `Maf` (engine router, governance qua MEAI tool approval, BYOK scope), agent mẫu `maf-hello`; 7 kịch bản + chạy thật AOT | MAF runner (S14), chạy agent của agentic-assistant |
| 1.8 DevTools | 🟡 | `web/` (client, ui, devtools), 13/17 màn hình, `ListApprovals`/`ListMembers`, phục vụ tại admin.copilot.hexbox.vn | S-06 môi trường, S-13 evals, S-15 trace, S-16 usage tổng, ⌘K, `WatchRuns` (đang làm mới định kỳ); kiểm UI sau đăng nhập |
| 1.9 Chatbox UI | 🟡 | App chat tại copilot.hexbox.vn: hội thoại (tìm, nhóm, ghim, đổi tên, xoá), stream, markdown an toàn, sửa câu hỏi → nhánh `‹i/n›`, tạo lại, thẻ duyệt, dừng, tự nối lại, mở lại run dở, sáng/tối | Đính kèm, 👍/👎, chọn model, tiêu đề bằng model, chấm chờ duyệt, ⌘K, ảo hoá, EN, shiki, tool client; kiểm UI sau đăng nhập |
| 1.10 Eval tối thiểu | 🟡 | `ScriptedChatClient`, `tools/Copilot.Scenarios` (104 kịch bản) | Bộ eval theo agent (`EvalService`), chạy trong CI |

## Cổng nghiệm thu P1

| # | Hành trình | | Chặn bởi |
|---|---|---|---|
| 1 | Admin thêm connection, người dùng thêm key riêng, test, usage đúng chủ | 🟡 | Backend + gRPC đạt (1.3); còn màn DevTools (1.8) |
| 2 | TypeSafe trả `choice` + confidence; ngắt mạng → heuristic | ✅ | Kịch bản endpoint giả; chưa thử key thật |
| 3 | Builder tạo agent trong DevTools, gắn tool nội bộ + MCP + client, thử, xem trace | ⬜ | 1.4, 1.5, 1.8 |
| 4 | 10 case eval, đạt ≥ 8, publish | ⬜ | 1.4, 1.10 |
| 5 | Người dùng chat trên **Chatbox UI** bằng key của mình; thẻ duyệt → tool chạy | ⬜ | 1.3, 1.5, 1.6, 1.9 |
| 6 | Agent MAF có sẵn chạy từ Chatbox và Playground, bị chặn chờ duyệt | 🟡 | Backend + kênh chat đạt; còn UI (1.8, 1.9) và agent của agentic-assistant (cần MAF runner) |
| 7 | Thu hồi key giữa chừng → `PROVIDER_KEY_INVALID` | ✅ | `revoked_key_is_key_invalid_no_fallback` |
| 8 | Khởi động lại server khi đang chờ duyệt → duyệt → chạy tiếp; UI nối lại | 🟡 | Backend đạt: checkpoint + approval trong Postgres, duyệt → resume nền; còn UI nối lại (1.6, 1.9) |
| 9 | Server AOT 0 cảnh báo, khởi động < 300 ms | 🟡 | 0 cảnh báo ✅ · ~30 ms khi chưa có DB; chưa đo lại từ khi có Postgres |

## Việc tồn đọng ngoài đợt
- ✅ Đối chiếu giao thức TypeSafe với tài liệu chính thức ([20/04 §11.4](../20-kien-truc/04-agent-runtime.md)) — còn hỏi TypeSafe: mã lỗi model không tồn tại, tokenizer.
- ⬜ Ghim bản vá `Microsoft.Bcl.Memory` khi đưa tokenizer vào (NU1903).
- ⬜ Thử stream qua Nginx/TLS (spike S5 mới thử trực tiếp).
- ⬜ Xoá `tools/prototypes/out` (633 MB, đã gitignore) khi không cần nữa.

# 50/03 — Nhật ký P1

> Kế hoạch đợt ở [50/01](01-lo-trinh.md). Mỗi đợt xong ghi: làm gì, kiểm chứng bằng gì, lệch gì so với thiết kế.

## Trạng thái đợt

| Đợt | Trạng thái |
|---|---|
| 1.1 Lõi | **Xong** (2026-11-25) |
| 1.2 Dữ liệu & danh tính | Chưa |
| 1.3 Provider + BYOK + decision model | Chưa |
| 1.4 Agent & tool | Chưa |
| 1.5 Governance & run | Chưa |
| 1.6 Kênh chat proto | Một phần: `ChatService.Stream` chạy; `Resume`, `SubmitToolResult`, `Cancel`, `OpenSession` chưa |
| 1.7 MAF adapter | Chưa |
| 1.8 DevTools | Chưa |
| 1.9 Widget chuẩn bị sẵn | Chưa (có trang thử `wwwroot/index.html`) |
| 1.10 Eval tối thiểu | Một phần: `ScriptedChatClient` + `tools/Copilot.Scenarios` |

## 1.1 Lõi — 2026-11-25

**Làm:**
- `Copilot.Harness.Abstractions`: sự kiện run (`RunStarted`, `StepStarted`, `TextDelta`, `ToolCallStarted/Arguments/Completed`, `ApprovalRequested/Resolved`, `ClientToolRequested`, `RunSuspended`, `RunFinished`, `RunFailed`); `RunRequest`/`ResumeRequest` (`ApprovalDecision` cho phép sửa args, `ClientToolResult`); `IToolMiddleware` (quyết định `Allow/Deny/RequireApproval`, cái đầu tiên khác Allow theo `Order` thắng); `IRunMiddleware` (chặn trước run); `RunCheckpoint` + `IRunStore`; `AgentDefinition` + `IAgentCatalog`; `ITemplateRenderer`; `ToolMetadata` (`copilot.side_effect` trong `AIFunction.AdditionalProperties`).
- `Copilot.Harness`: `AgentLoop` **tự điều khiển vòng gọi tool** (không dùng `FunctionInvokingChatClient` — cần dừng giữa chừng): stream model → gom tool call → middleware quyết định → chạy / từ chối / chờ duyệt / chờ client → checkpoint → tiếp hoặc dừng; `ResumeAsync` áp quyết định duyệt + kết quả tool client rồi chạy tiếp; giới hạn `MaxSteps`, timeout tool; kết quả mọi tool call của một bước gộp vào **một** message `tool`. `CheckpointJson` (source-gen + resolver của MEAI cho `ChatMessage`/`AIContent`), `InMemoryRunStore` lưu dạng JSON (mỗi lần lưu là một lần thử serialize), `InMemoryAgentCatalog` (`key` / `key@version`), `ToolCatalog` (tên hoặc glob `prefix_*`), `TemplateRenderer` (C-12).
- `Copilot.Harness.Testing`: `ScriptedChatClient`. `tools/Copilot.Scenarios`: 16 kịch bản nghiệm thu, publish AOT được.
- Server: provider bỏ `UseFunctionInvocation`; đăng ký `AgentLoop`; proto thêm `RunSuspended` (thay đổi bổ sung, `buf breaking` đạt); `EventMapper` map đủ sự kiện mới.

**Kiểm chứng:**
- `copilot-scenarios` **16/16** cả JIT lẫn **bản AOT**: chỉ chữ, tool đọc, duyệt → chạy, từ chối → không chạy, người duyệt sửa args, tool bị cấm, tool client khứ hồi, 2 tool song song → 1 message tool, **resume bằng một `AgentLoop` mới từ checkpoint JSON** (mô phỏng khởi động lại), `max_steps`, timeout tool (< 3 s với giới hạn 1 s), lỗi provider, agent không tồn tại, resume run không chờ, cú pháp template, **render đủ 23 template của agentic-assistant** (kèm partial `base/*`, `domain/*`).
- Server AOT 0 cảnh báo; trang thử với Ollama: 2 tool chạy qua vòng lặp mới, kết thúc `completed`.
- Gate 0 vi phạm.

**Lỗi bắt được nhờ kịch bản:** checkpoint lưu **trước** khi tăng `Seq` cho sự kiện dừng/kết thúc → sau resume số thứ tự bị trùng (7 → 7). Đã sửa ở `SuspendAsync`, `FinishAsync`, `FailAsync`.

**Lệch so với thiết kế (đã sửa tài liệu):**
- Tên tool không được có dấu chấm (OpenAI chỉ nhận `^[a-zA-Z0-9_-]+$`) → quy ước `ticket_update`, glob `ticket_*`, tool plugin `<plugin>__<tool>` ([20/07](../20-kien-truc/07-quy-uoc.md)).
- Renderer không escape HTML (Handlebars mặc định có) — đầu ra là prompt, không phải markup.
- Mục "Tool pack" ở 20/03 còn ví dụ `Copilot.Tools.*` chưa tồn tại — giữ làm hướng, chưa tạo.

**Chưa làm trong 1.1 (chuyển đợt sau):** tool call song song thật (hiện chạy tuần tự), `IContextProvider` (memory, P2), kill-switch thật (1.5), `ValidateOnBuild` DI lúc khởi động (1.2).

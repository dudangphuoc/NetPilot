# 30/02 — Chatbot plugin

Khung chat **chuẩn bị sẵn để nhúng** vào app bất kỳ, nói chuyện với agent của Copilot bằng **proto qua Connect / gRPC-Web** (`ChatService`, [20/05 §2](../20-kien-truc/05-giao-thuc.md)). P1 **chưa nhúng vào app cụ thể nào** (C-20): nghiệm thu trên trang demo do server phục vụ và trong DevTools (S-13).

## 1. Gói

| Gói | Dạng | Dùng khi |
|---|---|---|
| `@copilot/client` | TS thuần: client sinh từ proto (protoc-gen-es) + Connect-ES; quản lý stream, nối lại `after_seq`, tool client, approval, token phiên | Tự làm UI |
| `@copilot/chat-widget` | **Web Component** `<copilot-chat>` + bản `<script>` một file (self-host từ server: `/widget.js`) | App bất kỳ (kể cả không React) |
| `@copilot/react` | `<CopilotChat/>`, `useCopilotTool()`, `useCopilotState()`, `useCopilotContext()` | App React |

## 2. Nhúng (khi có app chủ)
```html
<script src="https://copilot.example.com/widget.js" defer></script>
<copilot-chat agent="support-triage" embed-key="cpe_…" mode="bubble" lang="vi"></copilot-chat>
```
`mode`: `bubble` (nút nổi) · `panel` (cạnh phải) · `inline` (trong khung chỉ định).

## 3. App chủ khai tool phía client
```ts
chat.registerTool({
  name: "navigate",
  description: "Mở một trang trong app",
  parameters: { type: "object", properties: { path: { type: "string" } }, required: ["path"] },
  handler: async ({ path }) => { router.navigate(path); return { ok: true }; },
});
chat.setContext("current_page", { path: location.pathname });   // gửi kèm StreamRequest.context
```
- Tool client đi trong `StreamRequest.client_tools` (schema JSON trong field string); kết quả gửi bằng `SubmitToolResult`.
- Agent chỉ thấy tool client nếu manifest có `clientTools: allow`; governance vẫn áp.
- `useCopilotState()` đồng bộ trạng thái hai chiều qua `StateSnapshot/StateDelta`.

## 4. Tính năng
| Tính năng | P1 | P2 |
|---|---|---|
| Stream text, markdown, code block, bảng | ✔ | |
| Hiển thị tool đang chạy (tên, trạng thái) | ✔ | |
| Thẻ duyệt HITL (`ApprovalRequested`): xem args, duyệt/từ chối, sửa args nếu được phép | ✔ | |
| Lịch sử thread theo người dùng (khi app chủ ký user token) | ✔ | |
| Nối lại sau mất mạng (`Resume` + `after_seq`) | ✔ | |
| Theme bằng CSS variables, i18n vi/en | ✔ | |
| Người dùng dùng **key LLM riêng** (BYOK) khi app chủ cho phép — chọn trong menu widget | ✔ | |
| Đính kèm file/ảnh | | ✔ |
| Generative UI: tool trả về "card" render bằng component app chủ đăng ký | | ✔ |
| Gợi ý câu hỏi, phản hồi 👍/👎 (đổ về Evals) | | ✔ |

## 5. Bảo mật
- Widget chỉ giữ `cpe_` (công khai) → `OpenSession` đổi `cps_` ngắn hạn; server kiểm `Origin` khớp embed key.
- Danh tính người dùng cuối do **app chủ ký** (`userToken`), không tin dữ liệu người dùng tự khai.
- Shadow DOM cô lập CSS; không `eval`; CSP-friendly.
- Kích thước mục tiêu bản script: < 120 KB gzip (gồm runtime protobuf-es) — đo ở spike S5.

## 6. "Chuẩn bị sẵn" gồm những gì (P1)
1. Ba gói trên build + phát hành nội bộ (registry npm riêng hoặc file từ server).
2. Trang demo `/demo/chat?agent=…` do server phục vụ, có tool client mẫu (`navigate`, `show_toast`) và đủ luồng duyệt.
3. Tài liệu nhúng + đoạn mã sinh sẵn trong DevTools S-13.
4. Kịch bản nghiệm thu chạy trên trang demo (không cần app chủ thật).

Ứng viên tích hợp sau này: web t-platform (trợ lý gọi MCP server của t-platform).

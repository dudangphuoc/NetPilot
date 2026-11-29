# 30/02 — Chatbox UI

Ứng dụng chat **đầy đủ cho người dùng cuối**, trải nghiệm tương đương các chatbox hiện đại (ChatGPT, Gemini, Claude): danh sách hội thoại, stream câu trả lời, markdown/code, đính kèm, tạo lại, sửa câu hỏi, thẻ duyệt hành động. Nói với server bằng **proto qua Connect / gRPC-Web** (C-10). Quyết định: C-23.

Khác Admin Dashboard: Chatbox là nơi **dùng** agent; Admin Dashboard là nơi **cấu hình và giám sát** ([30/01](01-admin-dashboard.md)). Hai app dùng chung gói giao diện và client.

## 1. Bố cục

```
┌───────────────┬──────────────────────────────────────────────────────────┐
│ + Cuộc trò    │  [Agent: Trợ lý hỗ trợ ▾]  [Model: standard ▾]     ⋯  ☾ │
│   chuyện mới  │──────────────────────────────────────────────────────────│
│ 🔍 Tìm        │                                                          │
│               │   Bạn: Đóng ticket T-12 giúp tôi                          │
│ Hôm nay       │                                                          │
│  ● Ticket T-12│   Trợ lý: ▸ Đã dùng ticket_get (0,4 s)                    │
│  · Báo cáo Q3 │           ┌ Cần bạn duyệt ─────────────────────────┐      │
│ 7 ngày qua    │           │ ticket_close  id=T-12  note="xong"      │      │
│  · …          │           │ [Sửa] [Từ chối] [Duyệt]                 │      │
│ 📌 Đã ghim    │           └─────────────────────────────────────────┘      │
│               │                                                          │
│───────────────│ ┌──────────────────────────────────────────────────────┐ │
│ 👤 An  ⚙      │ │ Nhập tin nhắn…                          📎  🎤   ➤ / ■ │ │
└───────────────┴─┴──────────────────────────────────────────────────────┴─┘
```

| Vùng | Nội dung |
|---|---|
| Thanh bên | Nút cuộc trò chuyện mới; tìm theo tiêu đề và nội dung; nhóm theo thời gian (Hôm nay, 7 ngày, 30 ngày, cũ hơn); ghim; đổi tên, xoá, lưu trữ qua menu từng dòng; thu gọn được; ở mobile là ngăn kéo |
| Đầu khung | Chọn **agent** (những agent người dùng được phép), chọn **model/tier** nếu agent cho phép; menu hội thoại (đổi tên, xuất Markdown, xoá); chuyển sáng/tối |
| Khung hội thoại | Tin nhắn người dùng và trợ lý; stream từng token; cuộn tự động có nút "về cuối" khi người dùng cuộn lên |
| Ô soạn | Nhiều dòng, Enter gửi / Shift+Enter xuống dòng; đính kèm file/ảnh (kéo-thả, dán); nút **Dừng** khi đang chạy; gợi ý lệnh `/`; giữ bản nháp theo hội thoại |
| Góc người dùng | Tên, **Key của tôi** (BYOK, C-18), ngôn ngữ, giao diện, đăng xuất |

## 2. Tin nhắn trợ lý

| Thành phần | Hành vi | Sự kiện proto |
|---|---|---|
| Văn bản | Markdown (bảng, danh sách, trích dẫn), code có tô màu + nút sao chép, công thức (tuỳ chọn) | `TextDelta` |
| Suy luận | Khối "Đang suy nghĩ…" thu gọn được, chỉ hiện khi agent bật | `ReasoningDelta` |
| Tool call | Dòng gọn "Đã dùng `tên` (thời gian)"; mở ra xem tham số và kết quả (che bí mật) | `ToolCallStart/Args`, `ToolResult` |
| **Thẻ duyệt** | Tool, tham số (sửa được nếu policy cho phép), luật đã khớp; **Duyệt / Từ chối / Sửa**; sau khi quyết định thẻ khoá lại và ghi ai duyệt | `ApprovalRequested/Resolved` |
| Tool phía client | Chạy trong trình duyệt khi app khai (vd. mở trang, tải file), hiện như tool call | `ToolCallStart(client_side)` |
| Trích nguồn | Chip nguồn dưới câu trả lời (memory/knowledge, P2) | `Custom` |
| Lỗi | Thẻ lỗi có mã (`PROVIDER_KEY_INVALID`…) và hành động gợi ý (đổi key, thử lại) | `RunError` |
| Hành động | Sao chép · **Tạo lại** (cùng câu hỏi, có thể đổi model) · 👍/👎 kèm lý do (đổ về Evals) | — |

Tin nhắn người dùng: **sửa và gửi lại** tạo nhánh mới từ điểm đó (giữ nhánh cũ, có nút ‹ 1/2 › để xem); sao chép.

## 3. Hành vi phiên

| Tình huống | Cách xử lý |
|---|---|
| Mất mạng giữa chừng | Tự nối lại bằng `ChatService.Resume(after_seq)`; run trên server không dừng |
| Đóng tab khi đang chạy | Run chạy tiếp; mở lại hội thoại thấy kết quả |
| Run chờ duyệt | Hội thoại có chấm vàng ở thanh bên; thẻ duyệt còn đó khi mở lại; người có quyền `gov.approve` khác cũng duyệt được từ Admin Dashboard |
| Nhiều tab cùng hội thoại | Tab sau ở chế độ xem, stream cùng sự kiện |
| Bấm Dừng | `ChatService.Cancel`; câu trả lời dở được giữ, đánh dấu "đã dừng" |
| Tiêu đề | Tự đặt sau lượt đầu (một lời gọi model rẻ, tier `cheap`); người dùng đổi được |

## 4. Yêu cầu khác
- Tiếng Việt và tiếng Anh; sáng/tối; responsive tới 360 px; phím tắt (Ctrl/⌘+K tìm, Ctrl/⌘+Shift+O hội thoại mới, Esc dừng).
- Trợ năng: điều hướng bàn phím, `aria-live` cho vùng stream, tương phản đạt WCAG AA.
- Hiệu năng: mở hội thoại 200 tin nhắn < 300 ms (ảo hoá danh sách); token đầu hiện < 100 ms sau khi server nhận.
- Bảo mật: render Markdown không cho HTML thô, không chạy script; link ngoài mở tab mới với `rel="noopener"`.
- Xác thực: đăng nhập phiên (cookie) — cần làm trong đợt 1.2b ([checklist](../50-lo-trinh/04-checklist.md)).

## 5. Backend cần có

| Năng lực | Ở đâu | Đợt |
|---|---|---|
| Lưu thread + message + run vào Postgres | Module Runs (H07) | 1.5 |
| `ThreadService`: `ListThreads` (phân trang, tìm), `GetThread` (message theo nhánh), `RenameThread`, `PinThread`, `ArchiveThread`, `DeleteThread` | Channel Connect | 1.6 |
| `ChatService.Stream` nhận `parent_message_id` (sửa và gửi lại → nhánh), `Regenerate(message_id, model?)` | Channel + Runs | 1.6 |
| Đặt tiêu đề tự động | Runs (việc nền sau lượt đầu) | 1.6 |
| Đính kèm: upload → lưu (Postgres `bytea` ≤ 10 MB ở P1, S3 sau) → `DataContent` của MEAI | Runs | 1.9 |
| Phản hồi 👍/👎 | Evals (H09) | 1.10 |
| Danh sách agent người dùng được dùng | Agents (H06) | 1.4 |

## 6. Kỹ thuật
- `web/apps/chat` (React 19, Vite, TanStack Router/Query, Tailwind 4) + `web/packages/ui` (dùng chung với Admin Dashboard) + `web/packages/client` (Connect-ES, quản lý stream/nối lại/duyệt).
- Markdown: `react-markdown` + `rehype-sanitize`; code: `shiki` nạp lười theo ngôn ngữ.
- Server phục vụ bản build tĩnh tại `/` (Chatbox) và `/admin-dashboard` (Admin Dashboard).

## 7. Nhúng vào app khác (sau)
Widget nhúng (`<copilot-chat>`, embed key, origin) **không làm ở P1** — dựng lại ở P3 từ chính các component của Chatbox (C-23). Bảng `iam.embed_keys` và lệnh embed key đã có sẵn từ 1.2.

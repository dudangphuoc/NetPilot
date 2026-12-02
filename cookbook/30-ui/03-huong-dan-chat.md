# 30/03 — Hướng dẫn dùng Chat

Bài này dành cho **người dùng**: mở Chat, hỏi, đính kèm file, duyệt hành động và dùng key của riêng bạn. Trang giới
thiệu hiển thị đúng bài này ở `/guide`, nên sửa ở đây là trang web đổi theo.

## 1. Bắt đầu

1. Mở trang chủ, bấm **Bắt đầu chat** (hoặc vào thẳng `/chat/`).
2. Đăng nhập bằng email và mật khẩu. Chưa có tài khoản: bấm **Tạo tài khoản** (nếu máy chủ mở đăng ký) — bạn có
   ngay một workspace riêng.
3. Gõ câu hỏi và nhấn **Enter** (Shift+Enter để xuống dòng).

Mặc định bạn nói chuyện với **trợ lý tự chọn chuyên gia**: tuỳ câu hỏi, nó tự nạp đúng nhóm công cụ (đọc file, tạo báo
cáo, xử lý ảnh, tra kho tri thức, giờ và thời tiết…) rồi trả lời.

## 2. Hỏi và đính kèm

- **Đính kèm file** bằng nút 📎, kéo-thả hoặc dán: PDF, Word, Excel, PowerPoint, CSV, ảnh, file nén. Trợ lý đọc được nội
  dung, lập bảng, vẽ biểu đồ, tạo báo cáo (docx, pdf, xlsx…) và trả lại file để tải.
- **Kho tri thức** của workspace: câu trả lời dựa trên tài liệu nội bộ có **chip nguồn** `[1]` — bấm để xem đoạn trích.
- **Chọn model** ở chip model cạnh ô soạn (model của hệ thống, của workspace, hoặc key riêng của bạn).
- **Dừng** bất cứ lúc nào bằng nút ■ (hoặc Esc); phần đã trả lời được giữ.

## 3. Xem trợ lý đang làm gì

| Bạn thấy | Nghĩa là |
|---|---|
| "Đã dùng `tên tool` (0,4 s)" | Trợ lý vừa gọi một công cụ; mở ra để xem tham số và kết quả |
| "Đang suy nghĩ…" | Phần suy luận của model (thu gọn được) |
| **Thẻ duyệt** | Hành động có tác động (gửi, xoá, đóng ticket…) cần bạn **Duyệt / Từ chối / Sửa** trước khi chạy |
| Thẻ lỗi có mã | Ví dụ `PROVIDER_KEY_INVALID`: key hết hạn — đổi key rồi bấm thử lại |

Đóng tab khi trợ lý đang chạy cũng không sao: việc vẫn chạy trên máy chủ, mở lại hội thoại là thấy kết quả. Hội thoại
đang chờ bạn duyệt có **chấm vàng** ở thanh bên.

## 4. Sửa, tạo lại, đánh giá

- **Sửa câu hỏi** rồi gửi lại: tạo nhánh mới, nhánh cũ vẫn giữ (‹ 1/2 › để chuyển).
- **Tạo lại** câu trả lời, có thể đổi model.
- 👍 / 👎 kèm lý do: giúp đội vận hành cải thiện trợ lý.
- Thanh bên: tìm, ghim, đổi tên, lưu trữ hội thoại. **Ctrl/⌘+K** để tìm nhanh.

## 5. Dùng key hoặc gói của riêng bạn

Vào **Tài khoản → Key của tôi**:

- **Thêm API key** (OpenAI, Anthropic, DeepSeek, Gemini, OpenRouter…): key của bạn được dùng trước key của workspace và
  hệ thống, được mã hoá và chỉ hiện 4 ký tự cuối.
- **Kết nối GitHub Copilot**: dùng gói Copilot của chính bạn (kể cả bản Free) thay cho API key — khi máy chủ bật
  connector.
- Claude Pro/Max, Antigravity, Codex: hãng không cho dùng đăng nhập gói ở dịch vụ khác, nên hãy dùng **API key**.

## 6. Dùng Copilot từ Claude Code, Codex, Antigravity

Bạn đã quen Claude Code hay Codex? Cho chúng dùng **công cụ và tri thức của workspace** qua MCP:

1. **Key của tôi → Dùng Copilot từ Claude Code, Codex, Antigravity** → chọn app → **Tạo key**.
2. Chép cấu hình hiện ra (chỉ hiện một lần) vào app. Ví dụ Claude Code:
   `claude mcp add --transport http copilot https://api.<tên miền>/mcp --header "Authorization: Bearer cpk_…"`
3. Model chạy trong app của bạn, bằng gói của bạn; Copilot cung cấp công cụ, áp quy tắc và ghi lại mọi lời gọi.

- **Claude Desktop** không cần key: Settings → Connectors → Add custom connector, dán `https://api.<tên miền>/mcp`, đăng
  nhập Copilot và chọn workspace khi được hỏi.
- Hành động cần duyệt: một **thẻ duyệt** hiện ở góc phải Chat; duyệt trong ~2 phút thì app chạy tiếp, không thì nó nhận lỗi.
- Hỏi tài liệu nội bộ: app gọi tool `ask_agent` (chuyên gia của workspace trả lời, có trích nguồn).
- Muốn lưu cả câu hỏi / trả lời: chép thêm cấu hình hook (Claude Code, Codex) hiện cùng key.
- **Ngữ cảnh chung của nhóm** (luật, kỹ năng, quy ước) có sẵn trong app, không cần chép từng máy:
  - Tài nguyên `context://…`: đính kèm một luật hay kỹ năng vào cuộc trò chuyện.
  - Prompt theo kỹ năng: mỗi kỹ năng là một prompt, có ô `task` để nêu việc cần làm.
  - Tool `context_search`, `context_get`: app tự tìm và đọc đúng mục khi cần.
  Bạn chỉ thấy ngữ cảnh chung, của workspace gắn với key, và của riêng bạn.

## 7. Câu hỏi thường gặp

| Hỏi | Đáp |
|---|---|
| Dữ liệu của tôi nằm ở đâu? | Trên máy chủ Copilot của tổ chức bạn (cơ sở dữ liệu và kho file riêng), không gửi cho bên thứ ba ngoài model bạn chọn. |
| Ai thấy hội thoại của tôi? | Chỉ bạn. Quản trị viên xem được nhật ký vận hành (run, lời gọi công cụ) để hỗ trợ và kiểm soát. |
| Vì sao trợ lý hỏi duyệt? | Quy tắc của workspace yêu cầu người xác nhận trước các hành động có tác động. |
| Trả lời chậm? | Model nội bộ chạy trên GPU riêng; chọn model khác ở chip model nếu cần nhanh hơn. |

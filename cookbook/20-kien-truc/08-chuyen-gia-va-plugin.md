# Chuyên gia động, plugin và file (C-28)

## Vì sao bỏ "chọn agent"
Người dùng không nên phải biết agent nào làm được việc gì. Mặc định mọi lượt chat chạy agent **`auto`**: không có persona
hay danh sách tool cố định. Nó tự đóng vai chuyên gia phù hợp nhất với yêu cầu, file đính kèm và hội thoại. Agent cấu hình
sẵn (Admin Dashboard → Agents) vẫn dùng được qua API (`StreamRequest.agent`), nhưng Chatbox không còn ô chọn agent.

## Vòng lặp
```
tin nhắn + 📎 file ──▶ preload: plugin có từ khoá khớp tin nhắn ──▶ system prompt (danh sách plugin, plugin đã nạp)
                                                                       │
            ┌──────────────── model ◀───────────────────────────────────┘
            │  thiếu khả năng? tool_search("đọc pdf") → tool_load(["files"]) → bước sau có file_*
            └▶ tool thật (governance/duyệt như mọi tool) ──▶ kết quả ──▶ model … ──▶ trả lời (link file đã tạo)
```
- `AgentDefinition.Dynamic = true`; tool đã nạp nằm trong `RunCheckpoint.LoadedTools` (tối đa 32) nên duyệt/resume giữ nguyên.
- `tool_search` / `tool_load` là meta tool do harness tự xử lý, không qua governance (không có tác dụng phụ). Tool được nạp
  vẫn qua governance như cũ.
- Chỉ ghép từ catalog: tool có sẵn, plugin, MCP của workspace. **Không** cho model sinh mã tool mới (người dùng chốt).

## Plugin
`ToolPlugin(Key, Name, Description, Tools[], Keywords[])` đăng ký qua DI; `ToolCatalog.Plugins`.

| Plugin | Tool | Chạy ở |
|---|---|---|
| `files` | `file_read`, `file_table`, `file_unzip`, `file_convert` | sandbox |
| `reports` | `report_create` (docx/pdf/xlsx/html/md), `chart_create` (png) | sandbox |
| `vision` | `vision_describe`, `vision_ocr`, `vision_detect` (bbox) | `qwen2.5vl:7b` trên GPU infra (`Vision:*`, sau này model cloud) |
| `clock-weather` | `get_*` | trong node |

## File
- Module `files` (schema `files`): file thuộc **user** (tuỳ chọn workspace), nội dung trong Postgres (≤ 25 MB/file).
- Upload: `FilesService.Upload` (proto). Gửi kèm tin nhắn bằng `StreamRequest.file_ids` (≤ 20); server ghi thêm vào tin nhắn
  dòng `📎 tên · media type · N B · file:<id>` để lịch sử, tạo lại và tool đều thấy.
- Tải: `GET /files/{id}` (cookie hoặc API key) — **ngoại lệ có chủ ý của C-10** vì trình duyệt cần một URL để tải. Chỉ ảnh
  raster hiển thị inline; còn lại luôn tải về, kèm `nosniff` + CSP `sandbox` để HTML/SVG tải lên không chạy trên origin.
- File do tool tạo (`source = generated`) cũng thuộc user, tool trả `{file_id, name, url}`; chuyên gia được dặn chèn link.

## Sandbox (infra)
Container `copilot-sandbox` (Python, FastAPI) ở `172.31.91.30:8090` trên mạng Docker **internal** (không ra Internet), chỉ
hub WireGuard cùng mạng để node đi vào. Chỉ có thao tác cố định (`/ops/extract_text`, `table_preview`, `unzip`, `report`,
`chart`, `convert`), không có endpoint chạy mã. Read-only, non-root, `cap_drop: ALL`, 1 CPU, 1 GB, 128 pids; unzip chặn
zip-slip, tối đa 200 file / 100 MB.

## DeepSeek
`ProviderType.DeepSeek` dùng adapter riêng (`DeepSeekChatClient`): khi request có tools, DeepSeek bắt gửi lại mọi
`reasoning_content` cũ (thiếu → 400), SDK OpenAI bỏ trường này. Suy luận về dạng `TextReasoningContent` (không hiện, không
lưu vào thread). Model: `deepseek-flash` (có vision), `deepseek-v4-pro`; endpoint `https://api.deepseek.com`.

## Chưa làm
Nghiên cứu web (người dùng hoãn), model vision cloud qua BYOK, object store cho file lớn, xoá file, hạn mức dung lượng theo user.

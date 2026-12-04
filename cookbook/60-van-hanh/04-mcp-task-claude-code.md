# Nối Claude Code vào task qua MCP

Dùng khi muốn Claude Code (hoặc Codex, app MCP khác) đọc và sửa task của Copilot. Danh sách tool và luật quyền:
[20/10 §5d](../20-kien-truc/10-connector-tai-khoan.md#5d-project-và-task-qua-mcp-c-71).

1. Tạo API key cá nhân ở Chat → **Key của tôi**. Muốn giới hạn vào một project thì chọn workspace của project đó khi tạo key;
   key không gắn workspace thấy mọi project mình là thành viên.
2. Thêm server:
   ```bash
   claude mcp add --transport http copilot https://api.<tên miền>/mcp --header "Authorization: Bearer cpk_…"
   ```
   Hoặc dùng OAuth: bỏ `--header`, Claude Code mở trang đồng ý `<tên miền>/chat/connect`.
3. Kiểm: trong Claude Code gõ `/mcp` → server `copilot` có `list_projects`, `list_tasks`, `get_task`, `create_task`, `update_task`,
   `add_comment`, `log_time`, `link_pr`, `pull_jira_issue`, `delete_tasks`.
4. Ví dụ yêu cầu: "liệt kê task của tôi trong project ABC ở iteration hiện tại", "chuyển ABC-12 sang In Progress, ước lượng 90 phút",
   "gắn PR org/repo#45 vào ABC-12".

Lưu ý:
- Tool ghi (tạo, sửa, bình luận, log time, gắn PR, kéo Jira, xoá) cần duyệt theo governance; thẻ duyệt hiện ở Chatbox, lời gọi chờ tối đa 110 giây.
  Muốn bỏ duyệt cho một tool thì thêm luật allow trong policy của workspace ở Admin Dashboard.
- Quyền là quyền của chủ key trong project: vai trò `read` chỉ đọc được.
- Key bị thu hồi hoặc người bị gỡ khỏi project thì lời gọi sau đó báo lỗi ngay.

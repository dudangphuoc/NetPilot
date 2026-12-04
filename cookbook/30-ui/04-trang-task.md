# 30/04 — Trang Task

App web `/projects/` (mã ở `web/apps/tasks/src`) là nơi người dùng làm việc với project: item, view, PR, lịch sử, insights,
release, BOT, template, thống kê và cài đặt. Đọc trang này khi sửa giao diện task. Kiến trúc phía server:
[20/13](../20-kien-truc/13-quan-ly-task.md); quyết định: C-63 ở [sổ quyết định](../00-tong-quan/03-quyet-dinh.md).

Không còn bộ chọn workspace, không còn trang Cài đặt chung `/projects/settings` và không còn mục Task ở Admin Dashboard: mọi cấu
hình nằm trong Settings của từng project. App Chat luôn có link "Task" ở thanh bên.

## 1. Bố cục

```
┌──────────────────────┬──────────────────────────────────────┬──────────────────────────┐
│ Logo  Task           │ [Backlog][Team board][Roadmap][+]    │ Chi tiết item            │
│ ← Tất cả project     │ [filter: status:Todo assignee:@me]   │ KEY-12 · v3   Tiêu đề    │
│ Task                 │ Bảng / Board / Lộ trình              │ Trường, PR, nhật ký,     │
│ PR · Lịch sử         │                                      │ release, Jira, sự kiện   │
│ Insights · Release   │                                      │ Chat về task (thu gọn)   │
│ BOT · Template       │                                      │                          │
│ Thống kê · Cài đặt   │                                      │                          │
└──────────────────────┴──────────────────────────────────────┴──────────────────────────┘
```

Đầu thanh bên luôn có nút "Trang chủ dự án" (cả khi thu gọn, chỉ còn icon) về danh sách project; trong một project, ngay dưới là
thẻ project hiện tại (`ProjectSwitcher.tsx`: avatar màu theo id, tên, key) mở menu đổi project (tìm theo tên/key, Gần đây,
Tất cả dự án). Trang chủ (`ProjectList.tsx`) là thẻ lớn: avatar, key, tên, mô tả ngắn, thanh tiến độ xong/tổng, tối đa năm
avatar thành viên, hoạt động gần nhất, nút sao ghim lên đầu. Sao và danh sách gần đây lưu localStorage theo trình duyệt
(`projectPrefs.ts`: `copilot.projects.favorites`, `copilot.projects.recent`), không đồng bộ giữa máy (C-69).

Thanh bên (`Shell.tsx`, danh sách mục ở `features.ts`) chỉ hiện các mục project khi đang ở trong một project; mục "Cài đặt"
chỉ hiện với `owner`/`admin`. Mở item: view thu về bên trái, item mở ở khung phải; dưới `xl` chỉ hiện item.

## 2. Route (D32)

Router có `basepath: "/projects"` (C-69; trước là `/tasks`, server trả 301 `/tasks[/…]` → `/projects[/…]` giữ query). Route thật dùng id project, giao diện hiển thị key.

| Đường dẫn | File | Nội dung |
|---|---|---|
| `/` | `ProjectList.tsx`, `CreateProjectDialog.tsx` | Project người dùng được chia sẻ, nút "Tạo project" |
| `/p/$projectId` | `TasksPage.tsx` | Mở view nhớ gần nhất (localStorage `copilot.tasks.view.<project>`), không có thì view đầu |
| `/p/$projectId/v/$viewId` | `TasksPage.tsx`, `ViewTabs.tsx`, `ViewTable.tsx`, `ViewBoard.tsx`, `RoadmapView.tsx` | Một view |
| `/p/$projectId/i/$itemId` | `TasksPage.tsx`, `TaskDetail.tsx` | View bên trái + chi tiết item |
| `/p/$projectId/prs` | `PrsPage.tsx` | PR của các repo đã gắn |
| `/p/$projectId/history` | `HistoryPage.tsx` | Dòng thời gian, mục tay |
| `/p/$projectId/insights` | `InsightsPage.tsx`, `InsightsBurnup.tsx`, `ReportExportDialog.tsx` | Burn-up, tiến độ iteration, phân bổ, CSV, PDF |
| `/p/$projectId/releases`, `/releases/$releaseId` | `ReleasesPage.tsx`, `ReleasePage.tsx`, `ReleaseDocuments.tsx` | Release của project và ba tài liệu |
| `/p/$projectId/bot` | `BotPage.tsx` | Việc của BOT, lượt chạy, chat trực tiếp |
| `/p/$projectId/templates` | `TemplatesPage.tsx` | Template DOCX → PDF |
| `/p/$projectId/stats` | `StatsPage.tsx` | Chỉ số chất lượng |
| `/p/$projectId/settings/$section` | `ProjectSettings*.tsx` | Settings (mục 9) |

Link cũ `/i/$itemId`, `/releases…` chuyển sang project mở gần nhất (localStorage `copilot.task-project`), chưa có thì về `/`.
Trang trong project đặt workspace ẩn vào session bằng `WorkspaceScope` (`@copilot/ui`) và suy quyền từ vai project
(`permissionsOf` trong `features.ts`); server vẫn kiểm lại.

## 3. Tạo project

"Tạo project" mở hộp thoại: tên, key (tiền tố task, ví dụ `WEB`), mô tả ngắn, rồi chọn mẫu.

1. Khối **Bắt đầu từ mẫu**: Team planning, Kanban, Feature release, Bug tracker.
2. Khối **Trống**: Table, Board, Roadmap.

Trường, view, workflow của từng mẫu: [20/13 §7](../20-kien-truc/13-quan-ly-task.md#7-mẫu-project).

## 4. View

1. **Tab view** (`ViewTabs.tsx`): chuyển view; `admin` tạo view mới (Bảng / Bảng tính / Lộ trình), đổi tên, xoá (chỉ xoá
   cách hiển thị, item giữ nguyên).
2. **Bộ lọc** (`ViewFilterBar.tsx`): `admin` sửa và lưu bộ lọc vào view (rpc không nhận lọc tạm). Vai khác chỉ tìm cục bộ
   theo key/tiêu đề trong dữ liệu đã tải. Cú pháp lọc: [20/13 §5](../20-kien-truc/13-quan-ly-task.md#5-view-table-board-roadmap).
3. **Tuỳ chọn view** (`ViewOptions.tsx`, `admin`): kiểu hiển thị, nhóm theo / cột theo, sắp xếp, trường hiển thị, trường
   ngày bắt đầu/kết thúc, thu phóng tháng/quý/năm.
4. **Table** (`ViewTable.tsx`, `ViewFieldCell.tsx`): mỗi cột một trường, sửa giá trị tại ô.
5. **Board** (`ViewBoard.tsx`, `BoardColumn.tsx`, `BoardCard.tsx`): kéo thẻ ghi `SetItemFieldValue` trên trường cột (cột rỗng
   = xoá giá trị); cột theo người ghi `UpdateTaskItem.assignee_person_id`.
6. **Roadmap** (`RoadmapView.tsx`): kéo đầu thanh chỉ khi cả hai trường là `date`; roadmap theo iteration chỉ đọc.
7. **Iteration** (`SprintBar.tsx`, `SprintSheet.tsx`): thêm iteration (`AddIteration`), sửa, đóng.

## 5. Chi tiết item

`TaskDetail.tsx` gồm:

1. **Form** (`TaskForm.tsx`, `SprintSelect.tsx`): tiêu đề, mô tả Markdown, status, người làm, iteration (chỉ iteration của
   trường Iteration), độ ưu tiên, hạn, ước lượng, story point, nhãn.
2. **Trường project** (`TaskFields.tsx`): giá trị các trường, task cha/con (chọn từ 200 item đầu của project).
3. **Jira** (`TaskJira.tsx`, `TaskConflicts.tsx`): key + link, trạng thái Jira cạnh status board, kéo/đẩy trạng thái, chọn
   giá trị khi xung đột.
4. **Pull request** (`TaskPrs.tsx`, `PrCard.tsx`): PR đã gắn, gắn/bỏ gắn tay, check, review, nút merge cho người có `tasks.merge`.
5. **Nhật ký** (`TaskJournal.tsx`, `TaskComments.tsx`, `TaskWorklogs.tsx`): bình luận và worklog.
6. **Release** (`TaskReleases.tsx`) và **sự kiện** (`TaskEvents.tsx`, kèm nguồn `copilot`, `jira`, `github`).
7. **Chat về task** (`ChatWidget.tsx`, `useTaskChat.ts`): mỗi task một thread; tool có side effect hiện Đồng ý / Từ chối.
   Mặc định mở ở `xl`, nhỏ hơn thì thu thành nút "Hỏi Copilot".

## 6. Insights

Chọn khoảng ngày; burn-up vẽ bằng SVG React từ `points`; bảng tiến độ iteration; phân bổ theo trạng thái, người được giao
hoặc trường. "Xuất CSV" tải thẳng từ `content` của rpc. "Xuất PDF" mở `ReportExportDialog.tsx`: loại `sprint | roadmap |
insights`, template DOCX của project, iteration (sprint), view (roadmap), nhãn.

## 7. Release

1. `ReleasesPage.tsx`: release của project hiện tại, tạo release mới (phiên bản, khoảng ngày, ghi chú tay).
2. `ReleasePage.tsx`: ba tab `changes`, `user_guide`, `cheat_sheet` (`ReleaseDocuments.tsx`), mỗi tab sửa bằng `MarkdownEditor`
   và lưu bằng `SaveTaskReleaseDocument`. "Copilot soạn" một tab hoặc cả ba (gọi `DraftTaskRelease` lần lượt theo `kind`).
3. "Publish cả ba" (`admin`): một lần `PublishTaskRelease`. Bản publish không sửa được.

## 8. BOT

`BotPage.tsx`: danh sách việc của BOT (theo lịch hoặc chưa bật lịch), "Chạy ngay" (`write`), lượt chạy gần đây kèm câu
trả lời (`ListProjectBotRuns.answer`, vì thread BOT thuộc user BOT nên người dùng không đọc bằng `GetThread`). Chat trực
tiếp với BOT là `BotChat` trong `ChatWidget.tsx`: thread của chính người dùng trong workspace ẩn, chuyên gia `auto` với plugin
task; thread nhớ ở localStorage `copilot.tasks.bot.<projectId>`.

## 9. Settings của project

Chỉ `owner`/`admin`. Mục (`settingsSections` trong `features.ts`):

| Mục | File | Nội dung |
|---|---|---|
| `general` (Chung) | `ProjectSettingsGeneral.tsx` | Tên, mô tả ngắn, README, repo mặc định, đóng/xoá project |
| `access` (Quyền truy cập) | `ProjectSettingsAccess.tsx` | Mời theo email tài khoản, vai Đọc/Ghi/Quản trị, gỡ, chuyển chủ sở hữu |
| `fields` (Trường) | `ProjectSettingsFields.tsx` | Thêm, sửa, xoá trường và lựa chọn |
| `workflows` (Workflow) | `ProjectSettingsWorkflows.tsx` | Bật/tắt từng trigger và giá trị đặt |
| `integrations` (Jira và GitHub) | `ProjectSettingsIntegrations.tsx`, `SettingsJira*.tsx`, `SettingsGitHub*.tsx`, `SettingsWebhookGuide.tsx` | Kết nối Jira, chế độ GitHub (token hoặc App của project), repo, hướng dẫn webhook |
| `ai` (Provider AI) | `ProjectSettingsAi.tsx` | Thêm/thử/xoá kết nối của project, chọn kết nối và model |
| `bot` (BOT) | `ProjectSettingsBot.tsx` | Job theo lịch: cron, múi giờ, cài đặt JSON, chạy ngay |
| `knowledge` (Tri thức) | `ProjectSettingsKnowledge.tsx` | Bật/tắt connector `tasks-project`, chọn kho vector, tài liệu mới nhất, thử tìm |
| `mcp` (MCP) | `ProjectSettingsMcp.tsx` | URL `/mcp`, tạo/thu hồi API key của project, đoạn cấu hình Claude Code/Codex, MCP server ngoài cho BOT |

## 10. Template và thống kê

- **Template**: tải DOCX, sandbox tách section; sửa HTML từng section, xem trước trong iframe sandbox; chọn task rồi "Xuất PDF".
- **Thống kê**: khoảng tháng (mặc định 6 tháng), mỗi ô kèm cỡ mẫu, không có điểm tổng. Người không có `tasks.quality.read`
  chỉ thấy hàng của mình; "Tính lại" cần `tasks.admin`; "Xuất PDF" in bảng đang xem.

## 11. Agent ngoài qua MCP

Tạo API key ở Settings → MCP rồi cấu hình Claude Code hoặc Codex theo đoạn mẫu trên trang. Agent thấy plugin task (`task_*`,
`project_*`), tri thức của project và tool PR (`pr_list`, `pr_get`, `pr_review_submit`). `pr_review_submit` có side effect
nên mặc định cần duyệt; review lưu nguồn `site` kèm tên client và hiện trong thẻ PR. Danh sách tool:
[20/13 §14](../20-kien-truc/13-quan-ly-task.md#14-tool-task-và-mcp).

## 12. Ba ngữ cảnh, sidebar và chuẩn bố cục

- **Ba ngữ cảnh** thay sidebar, không lồng nhau: *Tổng quan* (Project, Task, Thành viên, Hiệu suất, Chất lượng, Báo cáo hợp nhất, Mẫu, Kết nối), *Project* (Task với các view, PR, Insights, Release, BOT, Báo cáo; Cài đặt ở chân sidebar, chỉ admin/owner), *Báo cáo* (Layout báo cáo, Lịch sử). Cá nhân (`/me/…`: Giao diện, Bố cục, GitHub, Lời mời) và Cài đặt project là hai ngữ cảnh phụ có nút quay lại.
- Sidebar kéo được rộng 160–480 px, thu gọn còn icon. Key localStorage (mọi lần đọc/ghi bọc try/catch): `copilot.tasks.sidebar.width`, `copilot.tasks.sidebar.collapsed`, `copilot.tasks.detail.width`, `copilot.tasks.chat.open`, `copilot.tasks.more.open`, `copilot.tasks.projects.layout` (lưới/danh sách), `copilot.tasks.roadmap.name.width`.
- **Chuẩn trang (D1–D3):** khung `page` + `page-body` (`p-4`, `gap-4`); header một hàng `min-h-9`, tiêu đề `text-lg`, nút chính góc phải; giải thích không nằm trong vùng làm việc mà trong `InfoTip` cạnh tiêu đề (hoặc `Sheet help`); lọc là `filter-row`, form là `form-row`/`form-grid`; bảng và card chiếm hết chiều ngang; rỗng dùng `Empty`. Gác: `web/scripts/tasks-layout-check.mjs`.
- Nút Jira (Nhập từ Jira, Kéo trạng thái Jira) và "Sync ngay" nằm ở hàng header của view, chỉ admin project.
- **Xoá task** (C-70): menu `…` ở đầu chi tiết task (`task/TaskMenu.tsx`) và chọn nhiều ở view Bảng tính (`BulkDeleteBar.tsx`), luôn có hộp xác nhận; role `write`. Cài đặt Jira của project có thẻ "Xoá task Jira ngoài phạm vi" (`connections/JiraCleanup.tsx`) khi phạm vi là "Chỉ issue đã kéo theo key".
- **Chi tiết task** hai cột: trái tiêu đề, mô tả (rich text, dán ảnh), Đính kèm, Bình luận (sửa/xoá realtime), Lịch sử hoạt động; phải là lưới thuộc tính lưu ngay khi đổi, không có nút Lưu chung. Role `read` thấy giá trị ở control bị khoá, không có nút ghi.
- **Tạo task**: gõ tiêu đề + Enter, ô giữ focus.
- **Editor báo cáo**: danh sách block kéo đổi chỗ bên trái, preview HTML (iframe không `allow-same-origin`) bên phải, bấm block trong preview chọn block; header: kỳ, Lưu, Xuất PDF, Ghi snapshot, Lưu thành mẫu. Tạo từ preset (Weekly update, Team workflow, Performance), từ mẫu, nhập từ PDF/DOCX, hoặc trống.
- **Trang công khai** `/projects/public/<slug>`: ngoài session, không sidebar, header một hàng, tab Tasks / Insights / Reports; không hiện email, worklog, kết nối, BOT.

### Bảng setting (T1–T29, rút gọn)

| Ở đâu | Setting |
|---|---|
| Toàn cục › Kết nối (quản trị tích hợp) | Kết nối Jira, GitHub App, MCP; token chỉ nhập ở đây |
| Toàn cục › Mẫu | Mẫu project (tĩnh + của tôi), mẫu layout báo cáo |
| Project › Cài đặt | Thông tin chung (công khai, nhân bản, lưu thành mẫu, vùng nguy hiểm), Thành viên (mời, yêu cầu tham gia, mã tham gia, nhật ký), Trường, Workflow, Jira (chọn kết nối + JQL), GitHub (chọn repo), Provider AI, BOT, Tri thức, MCP |
| Project › Báo cáo | Layout báo cáo và snapshot |
| Cá nhân | Giao diện, bố cục, token GitHub cá nhân, lời mời của tôi |

# 30/04 — Trang Task

App web `/tasks` (mã ở `web/apps/tasks/src`) là nơi người dùng làm việc với task, PR, lịch sử, release, template và thống kê.
Mọi tính năng bật sẵn cho mọi workspace (D37): người dùng vào `/tasks/` là tạo được sprint và task, không qua Admin. Quản trị task của workspace (`tasks.admin`) bật/tắt từng tính năng, nối Jira, GitHub và gắn repo ở trang Cài đặt `/tasks/settings` (D34). App Chat có mục "Task" ở thanh bên khi `tasks` không bị tắt (D35). Kiến trúc phía server: [20/13](../20-kien-truc/13-quan-ly-task.md).

## 1. Bố cục

```
┌──────────────┬───────────────────────────┬──────────────────────────────┬──────────────┐
│ Logo  Task   │ [Sprint ▾] [+] [✎] [Đóng] │ Chi tiết task                │ Chat về task │
│ [workspace▾] │ 2026-12-01 → 12-14 · chạy │ KEY-12 · v3   Tiêu đề        │ (thu gọn     │
│ Task         │ [Task mới…]               │ Xung đột Jira (nếu có)       │  được)       │
│ PR           │ [tìm] [dự án▾] [người▾]   │ Form thông tin (có ô Sprint) │              │
│ Lịch sử      │ CẦN LÀM  [thẻ][thẻ]       │ Pull request                 │              │
│ Release      │ ĐANG LÀM [thẻ]            │ Lịch sử thay đổi             │              │
│ Template     │ XONG     [thẻ]            │                              │              │
│ Thống kê     │ [Tải thêm]                │                              │              │
│ Cài đặt      │                           │                              │              │
└──────────────┴───────────────────────────┴──────────────────────────────┴──────────────┘
```

Chưa mở task: board chiếm hết chiều ngang, ba cột đứng cạnh nhau (từ `md`). Đã mở task: board thu thành cột hẹp bên
trái (`lg:w-80`, `xl:w-96`), ba cột xếp chồng; chi tiết luôn là `flex-1` (đo: 1024px → board 320, chi tiết 480;
1440px → board 384, chi tiết 832 gồm cả chat). Dưới `lg` chỉ hiện một bên (board hoặc chi tiết).

Mỗi mục ở thanh bên hiện khi `tasks` **và** feature tương ứng không bị tắt (`features.ts`; feature thiếu trong
phản hồi coi như bật); mục "Cài đặt" cần quyền `tasks.admin` (trường `permission` của `Section`) và luôn hiện với người có
quyền đó, kể cả khi `tasks` tắt (trường `always`).
Khi `tasks` tắt, cả app hiện "Quản lý task đang tắt cho workspace này" (`Shell.tsx`): người có `tasks.admin` thấy nút
**Bật quản lý task** ngay tại chỗ và link Cài đặt, vẫn mở được `/tasks/settings`; người khác thấy "Quản trị task của
workspace đã tắt tính năng này.". Mở thẳng một trang của feature đang tắt thì thấy "Tính năng này đang tắt. Quản trị task
của workspace bật lại ở Cài đặt.".

## 2. Các trang

| Đường dẫn | File | Feature | Nội dung |
|---|---|---|---|
| `/`, `/i/<id>` | `TasksPage.tsx`, `TaskList.tsx`, `Board*.tsx`, `Sprint*.tsx`, `TaskDetail.tsx` | `tasks` | Board theo sprint, lọc theo dự án, người làm, tìm theo key/tiêu đề; chi tiết task |
| `/`, `/i/<id>` | `TasksPage.tsx`, `TaskList.tsx`, `TaskDetail.tsx`, `JiraImport.tsx` | `tasks` | Danh sách lọc theo dự án, người làm, nhóm trạng thái, tìm theo key/tiêu đề; chi tiết task. Đầu cột danh sách, chỉ `tasks.admin` khi bật `tasks-jira`: "Nhập từ Jira" (chọn kết nối, JQL tuỳ chọn, chạy ngay, hiện số tạo/cập nhật/lỗi) và "Kéo trạng thái Jira" (mọi task đã nối hoặc một dự án) |
| `/prs` | `PrsPage.tsx`, `PrCard.tsx` | `tasks-github` | PR của mọi repo đã gắn, lọc trạng thái, tìm; nút nối tài khoản GitHub |
| `/history` | `HistoryPage.tsx` | `tasks-history` | Dòng thời gian theo dự án/task/loại, tìm toàn văn, thêm và sửa kế hoạch, quyết định, ghi chú |
| `/releases`, `/releases/<id>` | `ReleasesPage.tsx`, `ReleasePage.tsx` | `tasks-history` | Danh sách release, tạo release mới, sửa nháp, publish, lịch sử sửa |
| `/templates` | `TemplatesPage.tsx` | `tasks-reports` | Tải DOCX, sửa section, xem trước, chọn task rồi xuất PDF |
| `/stats` | `StatsPage.tsx` | `tasks-quality` | Bảng chỉ số theo người và tháng, tính lại, xuất PDF |
| `/settings` | `SettingsPage.tsx`, `Settings*.tsx` | `tasks` + quyền `tasks.admin` | Cấu hình Jira, GitHub, repo của workspace (mục 4) |

### Board theo sprint (D30)

1. **Thanh sprint** (`SprintBar.tsx`): chọn sprint hoặc "Backlog" (task chưa gán sprint). Mặc định là sprint `active`
   đầu danh sách (bắt đầu muộn nhất); không có sprint đang chạy thì là Backlog. Lựa chọn lưu ở `localStorage`
   `copilot.tasks.sprint.<workspace>`. Người có `tasks.write` thấy "+" (sprint mới), bút (sửa) và "Đóng sprint".
2. **Sprint mới / sửa** (`SprintSheet.tsx`): tên, dự án (trống = cả workspace; không đổi được sau khi tạo), ngày bắt đầu,
   ngày kết thúc, trạng thái `planned` hoặc `active`. Sprint đã đóng không sửa được.
3. **Đóng sprint**: hỏi xác nhận; task chưa xong vẫn nằm trong sprint đã đóng, người dùng tự chuyển sang sprint khác hoặc Backlog.
4. **Cột** (`BoardColumn.tsx`) theo trạng thái board `status_category`: Cần làm, Đang làm, Xong. Kéo thẻ sang cột khác
   hoặc mở menu "⋯" của thẻ → "Chuyển cột": gọi `UpdateTaskItem` với `status_category` mới và `status` mặc định của cột
   (`To Do`, `In Progress`, `Done`) kèm `expected_version`. Task vừa bị sửa nơi khác thì báo và bảng tải lại.
5. **Gán sprint trên thẻ** (`BoardCard.tsx`, menu "⋯" → Sprint): chọn sprint đang mở (của cả workspace hoặc cùng dự án
   với task) hoặc Backlog. "Task mới" tạo thẳng vào sprint đang xem (và dự án của sprint nếu có).

### Chi tiết task

1. **Xung đột Jira** (`TaskConflicts.tsx`, khi bật `tasks-jira`): mỗi trường bị sửa ở cả hai phía hiện giá trị trước đó,
   giá trị Copilot, giá trị Jira; bấm "Giữ giá trị Copilot" hoặc "Giữ giá trị Jira". Trạng thái không còn là trường
   xung đột (D29).
2. **Khối Jira** (`TaskJira.tsx`, khi bật `tasks-jira` và task có issue Jira): key + link mở issue, tên kết nối, trạng thái
   Jira (chỉ đọc, kèm nhóm và lúc đổi trên Jira) đặt cạnh trạng thái board để thấy hai giá trị độc lập, lúc đọc từ Jira lần
   cuối. `tasks.admin` có nút "Kéo trạng thái Jira" (đọc lại issue ngay). `tasks.write` có "Đẩy trạng thái lên Jira": mở danh
   sách transition Jira đang cho phép, chọn rồi "Đẩy lên Jira"; trạng thái board giữ nguyên; Jira từ chối thì hiện thông
   điệp của Jira.
3. **Form** (`TaskForm.tsx`): tiêu đề, mô tả Markdown, trạng thái, nhóm trạng thái, dự án, người làm, sprint
   (`SprintSelect.tsx`: Backlog hoặc sprint đang mở hợp dự án; đổi dự án thì task rời sprint của dự án cũ), độ ưu tiên, hạn,
   ước lượng, story point, nhãn. Task vừa bị sửa nơi khác thì báo và cho tải lại.
4. **Pull request** (`TaskPrs.tsx`, khi bật `tasks-github`): PR đã gắn (tự động hoặc tay), gắn tay theo repo + số PR, bỏ gắn.
   Mỗi thẻ PR (`PrCard.tsx`) có trạng thái check, review (nguồn GitHub hoặc site) và nút **Đồng ý merge** cho người có
   `tasks.merge`: chọn Merge commit / Squash and merge / Rebase and merge trong các cách repo cho phép. PR vừa có commit
   mới thì không merge, danh sách tải lại để xem lại.
5. **Release** (`TaskReleases.tsx`, khi bật `tasks-history`, D31): các release (nháp và đã publish) có task trong tập task
   đã gom (`item_refs`), mới sửa trước, tối đa 100; mỗi dòng có phiên bản, nhãn "Đã publish · bản n" hoặc "Nháp", tiêu đề,
   ngày publish (nháp: ngày sửa) và link tới `/tasks/releases/<id>`. RPC `ListTaskItemReleases` (`tasks.read`) lọc theo
   workspace và trả rỗng (không lỗi) khi `tasks-history` tắt. Task chỉ vào release qua lần gom lúc lưu nháp: task sửa sau
   lần lưu nháp cuối chưa hiện trong nháp đó cho tới khi lưu lại.
6. **Lịch sử thay đổi** (`TaskEvents.tsx`): mọi sự kiện của task kèm nguồn `copilot`, `jira`, `github`.
7. **Chat về task** (`ChatWidget.tsx`): widget bên phải, mỗi task một thread. Tin đầu tiên (và khi task đổi phiên bản)
   kèm khối ngữ cảnh gồm key, tiêu đề, trạng thái, mô tả. Tool có side effect hiện nút Đồng ý / Từ chối ngay trong widget.

Bình luận và worklog nằm trong khối nhật ký (`TaskJournal.tsx`). Khung chat mặc định mở ở màn rộng (`xl`), dưới `xl` mặc định
thu gọn thành nút "Hỏi Copilot" để không che chi tiết; lựa chọn của người dùng được nhớ.

### Release

1. "Release mới": chọn dự án, phiên bản, khoảng ngày (trống = sau release trước tới hôm nay), ghi chú tay.
2. "Gom dữ liệu" lấy PR đã merge, task, quyết định trong khoảng; "Nhờ Copilot soạn" viết nội dung Markdown, hoặc "Tạo nháp trống".
3. Sửa nháp rồi "Publish" (cần `tasks.admin`). Bản đã publish không sửa được; "Sửa (tạo bản sửa mới)" tạo nháp cùng phiên bản.

### Template và PDF

1. "Tải DOCX lên": sandbox tách template thành section (header, block, table, signature, footer).
2. Sửa HTML của từng section (biến `{{…}}`, CSS trong `<style>`); xem trước dùng bản đã lưu, hiển thị trong iframe sandbox.
3. Chọn task, "Xuất PDF"; file tải về qua `/files/<id>`.

### Thống kê

Chọn khoảng tháng (mặc định 6 tháng gần nhất). Mỗi ô có cỡ mẫu; không có điểm tổng. Người không có `tasks.quality.read`
chỉ thấy hàng của mình. "Tính lại" (cần `tasks.admin`) tính lại tháng "Đến tháng". "Xuất PDF" in bảng đang xem.

## 3. Review PR bằng agent ngoài qua MCP

Claude Code, Codex hoặc Antigravity nối vào `/mcp` bằng API key cá nhân (cách cấu hình: [20/10 §5a](../20-kien-truc/10-connector-tai-khoan.md#5a-đã-làm-mcp-0102-2026-11-27)).
Khi workspace bật `tasks-github`, agent thấy các tool:

| Tool | Việc |
|---|---|
| `pr_list` | PR gắn với một task (theo key như `ABC-12` hoặc id) |
| `pr_get` | Mô tả, file đổi, diff (cắt ở 200 KB), review đã lưu |
| `pr_review_submit` | Gửi kết luận `approve` / `changes` / `comment`, nội dung Markdown, phát hiện theo file:line; tuỳ chọn đăng lên GitHub |

`pr_review_submit` có side effect nên mặc định cần duyệt (ở Chatbox hoặc Admin Dashboard). Review được lưu với nguồn `site`
và tên client (ví dụ `claude-code`), hiện trong thẻ PR và dòng thời gian. Ví dụ câu lệnh cho agent: "Review các PR của task ABC-12 rồi gửi kết quả".

## 4. Trang Cài đặt `/tasks/settings` (D34)

Chỉ `tasks.admin` của workspace thấy mục "Cài đặt" và mở được trang (người khác thấy "Chỉ quản trị task của workspace mở
được trang Cài đặt."); không cần quyền quản trị workspace hay Admin Dashboard. Mọi RPC trang dùng đòi `tasks.admin` (đọc:
`tasks.read`), kịch bản `tasks_w11_settings_*`. Khối nào cần feature đang tắt thì hiện "Tính năng X đang tắt. Bật ở khối
Tính năng phía trên." (`SettingsFeatureOff.tsx`). Bố cục một cột `max-w-4xl`; đo không tràn ngang ở 1024px và 375px.

| Khối | File | Nội dung |
|---|---|---|
| Tính năng | `SettingsFeatures.tsx` (hook `useSetPolicy` ở `features.ts`) | Đầu trang. Bật/tắt `tasks` và năm feature (D37; ngoại lệ có chủ đích của luật 9); mọi mục bật sẵn. Tắt `tasks` hỏi xác nhận; feature con ghi "Chưa có hiệu lực" khi `tasks` tắt. Gợi ý dưới `tasks-history`: muốn nạp dòng thời gian vào Tri thức thì tạo ở Admin → Tri thức một connector loại **API đẩy** (`push`), phạm vi workspace, tên đúng `tasks-history`; không có connector thì không nạp gì (chỉ cảnh báo ở log máy chủ). Mỗi dự án × tháng là một tài liệu `tasks-history/<KEY>/<yyyy-MM>.md` (task không dự án: `workspace`); mọi thành viên đọc tri thức thấy được (C-59) |
| Chính sách xung đột Jira | `SettingsJiraConflict.tsx` | Thủ công (người dùng chọn trong task), Jira thắng, Copilot thắng (`settings.conflict` của policy `tasks-jira`) |
| Kết nối Jira | `SettingsJiraConnections.tsx`, `SettingsJiraForm.tsx`, `SettingsJiraRuns.tsx` | Thêm/sửa kết nối: địa chỉ `https://<site>.atlassian.net`, email tài khoản dịch vụ, API token, JQL, loại issue khi tạo từ Copilot, trường story point, lịch cron + múi giờ, webhook secret. Thử kết nối, "Chạy nhập ngay", xem các lần đồng bộ, Webhook URL từng kết nối |
| Cách kết nối GitHub | `SettingsGitHubMode.tsx`, `SettingsGitHubTest.tsx` | Chế độ của workspace: **GitHub App** (App của máy chủ) hoặc **Personal access token** (token + webhook secret); nút Thử kết nối. Chế độ token ẩn nút "Nối GitHub" ở `/tasks/` |
| Repo GitHub của workspace | `SettingsGitHubRepos.tsx`, `SettingsGitHubAppRepo.tsx`, `SettingsGitHubTokenRepo.tsx` | Chế độ App: tài khoản GitHub của bạn (nối qua device flow), chọn installation + `owner/repo`; báo khi App máy chủ chưa cấu hình. Chế độ token: `owner/repo`. Mỗi repo hiện lần đối soát cuối |
| Đăng ký webhook | `SettingsWebhookGuide.tsx` | Webhook Jira; token: URL `/hooks/github?workspace=<id>` và các bước tạo token/webhook; App: cài App vào tổ chức rồi gắn repo |

## 5. Admin Dashboard → Task

Trang `/tasks` của Admin Dashboard (`web/apps/admin-dashboard/src/pages/Tasks.tsx`, `TasksGitHub.tsx`), cần `tasks.admin`.
Không còn bật/tắt feature ở đây (D37).

| Phần | Nội dung |
|---|---|
| Tính năng, Jira, GitHub và repo | Link "Mở Cài đặt ở trang Task" tới `/tasks/settings`; link mở trang Task ở đầu trang |
| GitHub App của máy chủ | Trạng thái App; quản trị viên hệ thống nhập App ID, Client ID, private key, webhook secret, client secret (chỉ ghi) và xem hướng dẫn tạo App (Webhook URL `/hooks/github`) |

Token, khoá và secret không bao giờ hiện lại sau khi lưu; để trống khi sửa là giữ giá trị cũ.

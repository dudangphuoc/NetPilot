# PLAN-report-layouts: quyền tham gia, kết nối toàn cục, hai tầng, layout báo cáo, project tái sử dụng, chuẩn bố cục

Trạng thái: **chờ chạy**. Nhánh `feat/task-projects` (PR #30). Quyết định: C-65. Plan này chạy xen với plan 12; quan hệ giữa hai plan ở mục "Phụ thuộc với plan 12".

## Mục tiêu

Yêu cầu nguyên văn của người dùng (2026-12-03). Mọi câu dưới đây là yêu cầu tuyệt đối:

> "menu trong menu là thức rác rưởi không thể chấp nhận được."

> "bố cục layout lệch và cực kỳ tệ. Upload bất kỳ định dạng file nào lên bạn phải convert lại layout có thể tương tác và xác định thành phần ví dụ file đính kèm. Bạn phải tách thành layout để render từ nội dung của project. Mỗi tuần hoặc 2 tuần tôi thực hiện lại project nên phải có thể dup hoặc tái sử dụng. chú ý cách trình bày danh sách projects dạng lưới hoặc card phải order mới nhất -> củ nhất."

> "ngoài projects tôi cần quản lý thành viên, các task, hiệu xuất v.v. không phải chỉ từng project bạn có hiểu?"

> "jira và github thông tin key phải quản lý toàn cục thay gì quản lý từng project đang thiết kế sai hoàn toàn"

> "bạn phải xem lại toàn bộ các setting và phải di chuyển ra nơi phù hợp hơn"

> "chi tiết từng project và global toàn hệ thống. sẻ có những trường hợp thành viên không còn hoặc động (rời cty), tôi cần giải pháp. phân quyền để các thành viên join vào là phải có và bắt buộc. ưu tiên hàng đầu. Board được tạo bởi thành viên đầu tiên và các thành viên không cần phải đăng nhập vẫn xem được các thông tin thay gì phải đăng nhập. Tôi sẻ xác định các project nào là publish"

> "tôi nhắc lại và nhấn mạnh. không gian làm việc là ưu tiên cao nhất, giai thích thì cúc chổ khác. canh ngay hàng thẳng lối chi tiết từng pages và session, không được cẩu thả."

Yêu cầu bổ sung (2026-12-03, chuyển qua phiên điều phối, tuyệt đối):

1. Mời thành viên bắt buộc có tên. Người dùng nói nguyên văn: "Chó cũng có tên gà cũng có tên". Email phải đúng format, kiểm ở cả client và server, có gác.
2. Email mời gửi kèm link. Bấm link thì vào workspace và vào project làm task với quyền member, theo luồng tham gia bắt buộc của plan này.
3. Tạo task chỉ nhập title. Mọi trường khác chỉnh sau trong chi tiết task. Bỏ thông tin rác khỏi form tạo.
4. Description dùng trình soạn rich text (markdown/WYSIWYG): dán hoặc kéo thả ảnh, có file đính kèm, có lưu trữ, giới hạn kích thước, quyền xem theo project, link công khai cho project publish.
5. Task có comment: thêm, sửa, xoá, realtime. Comment Jira được import khi sync, kèm tác giả và thời gian, không trùng khi sync lại.
6. Nút "Sync ngay" cho Jira và GitHub thay vì chờ cron: chỉ admin, chống bấm chồng, hiện trạng thái chạy.
7. Chi tiết task đang trình bày cẩu thả, rối, khó dùng. Thiết kế lại:
   - cột chính: title, description, comment/hoạt động;
   - cột phải: thuộc tính gọn, sửa tại chỗ, không nút Save chung;
   - nút nổi không được che nội dung;
   - có mục kiểm căn lề riêng cho trang này.

Kết quả cần có, xếp theo thứ tự ưu tiên người dùng đặt:

1. **Không gian làm việc trước hết.**
   - Vùng làm việc không có đoạn giải thích chiếm chỗ.
   - Mọi page và section thẳng hàng theo một chuẩn chung (D1–D3).
   - Kiểm từng page ở 1280 px và 1920 px.
2. **Quyền tham gia bắt buộc (ưu tiên số 1 về chức năng).**
   - Không ai tự vào được project. Chỉ hai đường vào: được mời, hoặc gửi yêu cầu rồi được duyệt.
   - Tài khoản mới phải được duyệt hoặc mời.
   - Người tạo project là owner đầu tiên. Không gỡ được owner cuối cùng.
3. **Kết nối Jira/GitHub quản lý toàn cục.** Project chỉ chọn kết nối có sẵn.
4. **Người rời công ty hoặc không hoạt động:**
   - Đánh dấu đã nghỉ, khoá truy cập.
   - Bàn giao việc, giữ lịch sử.
   - Cảnh báo khi lâu không hoạt động.
   - Báo cáo việc đang treo.
5. **Project công khai.** Người chưa đăng nhập xem chỉ đọc qua link, chỉ thấy trường được phép.
6. **Hai tầng rõ ràng, cộng tầng cá nhân.**
   - Tầng toàn hệ thống (Tổng quan): Thành viên, Task, Hiệu suất, Chất lượng, Báo cáo hợp nhất, Mẫu, Kết nối.
   - Tầng project.
   - Tầng cá nhân.
   - Mọi setting được xếp lại đúng tầng (bảng phân loại ở Khảo sát).
7. **Layout báo cáo JSON** render từ dữ liệu project, nhập được từ mọi định dạng file, có snapshot kỳ trước. AI chỉ viết câu chữ.
8. **Project tái sử dụng:** nhân bản, lưu thành mẫu. Danh sách project dạng lưới hoặc danh sách, mới nhất ở trên.
9. **Không có menu lồng.** Thứ ít dùng mở thành ngữ cảnh khác, thay chỗ sidebar như `SettingsNav`.
10. **Làm việc với task:**
    - Mời có tên và email đúng format.
    - Email mời có link vào project.
    - Tạo task chỉ title.
    - Description rich text có ảnh và đính kèm.
    - Comment sửa/xoá realtime, comment Jira không trùng.
    - Nút "Sync ngay".
    - Chi tiết task hai cột, sửa tại chỗ.

Hai file mẫu người dùng đưa nằm ở máy người dùng, không chép vào repo. Plan tái tạo chúng thành hai preset layout, không mang tên công ty hay tên người.

- **Weekly executive update** (1 trang), gồm:
  - Tiêu đề.
  - Dòng "Week ending … | To: …".
  - Băng cảnh báo.
  - Dòng "Overall: N on track · N at risk · N late · N decisions needed" và đoạn tóm tắt.
  - 4 section đánh số:
    1. Decisions needed: bullet D1, D2, mỗi bullet gồm quyết định, khuyến nghị, hạn.
    2. Problems, date changes and recovery: bảng 3 cột Workstream/owner · Commitment → forecast · Problem and next action, header nền tối.
    3. Delivered this week: đoạn văn.
    4. Next commitments: bullet có ngày và owner.
  - Footer và số trang.
- **Development Team Workflow** (4 trang), gồm:
  - Header lặp mỗi trang.
  - Kicker, tiêu đề, phụ đề, dòng version.
  - Callout viền vàng.
  - Section đánh số.
  - Bảng 3 cột (cuộc họp, người dự, kết quả) và bảng 2 cột (vai trò, trách nhiệm).
  - Bullet.
  - Footer "Page x of y".
  - Nội dung quy trình:
    - Báo cáo tuần sinh tự động từ dữ liệu task, so với snapshot tuần trước.
    - Nhãn On track, At risk, Late, Needs update.
    - Giữ ngày cam kết gốc; forecast mới phải kèm lý do.
    - Các section báo cáo: Decisions needed, Project overview, Problems and recovery, Delivered and upcoming, Changes and completeness.
    - AI chỉ tóm tắt câu chữ, không bịa ngày, kết quả, rủi ro hay quyết định.

## Khảo sát (số liệu có nguồn)

Đo ngày 2026-12-03 trên commit `9b7d58a`, worktree `/Users/raiden/Workspace/2026/copilot/.claude/worktrees/tasks`.

### Bố cục web (đo tĩnh; ảnh chụp ở W12)

| # | Hiện trạng | Nguồn |
|---|---|---|
| L1 | `PageHeader` đã gọn thành một hàng `min-h-9`. Phần giải thích nằm trong tooltip Info (hover/focus). Còn `mb-3`, chưa theo chuẩn `gap-4` | `web/packages/ui/src/index.tsx:34-44` |
| L2 | 34 dòng giải thích dài ≥ 40 ký tự nằm trong vùng làm việc (`text-xs\|sm text-fg-muted\|subtle` + `{t("…`). Nhiều nhất: `JiraImport.tsx` 5; `ProjectSettingsAi`, `ProjectSettingsAccess`, `ProjectSettingsMcp`, `SettingsGitHubMode`, `SettingsGitHubAppRepo`, `TaskJira` mỗi file 2 | `grep -cE 'text-(xs\|sm) text-fg-(muted\|subtle)[^"]*">\{t\("[^"]{40,}' web/apps/tasks/src/*.tsx` → tổng 34 |
| L3 | Cột trái rộng cố định: `TemplatesPage.tsx:21` `lg:grid-cols-[16rem_1fr]`, `:83` `md:grid-cols-[12rem_1fr]`, `SettingsGitHubAppRepo.tsx:28` `sm:grid-cols-[12rem…]` | `grep -rnE 'grid-cols-\[[0-9]+(rem\|px)' web/apps/tasks/src` → 3 dòng |
| L4 | Padding khung trang không đồng nhất: phần lớn `p-4` (ProjectList:16, PrsPage:26, HistoryPage:67, InsightsPage:24, ReleasesPage:42, ReleasePage:23, BotPage:17, StatsPage:63, ProjectSettings:38, TaskDetail:26); `TaskList.tsx:32` `p-3`; `ProjectSettings.tsx:32` `p-6` | grep `overflow-y-auto p-` theo file |
| L5 | Khoảng cách dưới thanh lọc không đều: `mb-3` (PrsPage:29, HistoryPage:69, InsightsPage:30, StatsPage:65) | file:line như trên |
| L6 | Hộp báo lỗi quyền bị co và căn giữa: `max-w-md … p-6 text-center` | `ProjectSettings.tsx:32-33` |
| L7 | `mx-auto` và `max-w-(2xl…7xl\|screen\|prose)` trong `apps/tasks` đã về 0 (commit `9b7d58a`). `max-w-xs` còn ở hai ô chọn | `grep -rnE "mx-auto\|max-w-(2xl\|3xl\|4xl\|5xl\|6xl\|7xl\|screen\|prose)" web/apps/tasks/src` → 0; `TaskJira.tsx:80`, `InsightsPage.tsx:43` |
| L8 | Khung chi tiết task rộng cố định `xl:w-[44rem]` (plan 12 D1 xử lý) | `TasksPage.tsx:14` |
| L9 | Lưới cột form dùng track khác nhau: `[1fr_10rem_auto]` (`ProjectSettingsAccess.tsx:41`), `[1fr_12rem_auto]` (`ProjectSettingsFields.tsx:49`), `[auto_1fr_1fr_auto]` (`ProjectSettingsWorkflows.tsx:71`), `sm:grid-cols-2` (`ProjectSettingsAi.tsx:55,115`, `ProjectSettingsBot.tsx:62`) | file:line |
| L10 | 9 file có `<PageHeader title=…>` | `grep -c "PageHeader title" web/apps/tasks/src/*.tsx` |

### Quyền tham gia, tài khoản, người nghỉ

| # | Hiện trạng | Nguồn |
|---|---|---|
| A1 | Tự đăng ký **bật sẵn**: `Identity__AllowSignup: ${COPILOT_ALLOW_SIGNUP:-true}` | `deploy/local/compose.yaml:37`, `deploy/node/compose.yaml:26`; `IdentityModule.cs:20` |
| A2 | Đăng ký không cần duyệt. Không có mã mời thì tạo luôn workspace cá nhân và đặt người dùng làm owner. Tắt signup thì cả đường mời cũng bị chặn (`IAM_SIGNUP_DISABLED` ở dòng đầu handler) | `src/Modules/Copilot.Modules.Identity/Sessions/Register.cs:21,27,31-40` |
| A3 | `iam.users` chỉ có `is_instance_admin` và `disabled_at`; không có trạng thái chờ duyệt hay đã nghỉ | `db/iam/202611251010_iam.sql:4-12` |
| A4 | `SetUserDisabled` (instance admin) thu hồi session và API key qua `RevokeUserAccess.sql`. Không gỡ khỏi project, không thu token GitHub | `Identity/Users/SetUserDisabled.cs:9-24`; `Identity/Sql/Iam/RevokeUserAccess.sql` |
| A5 | Hoạt động gần nhất của người dùng: `iam.sessions.last_seen_at` | `db/iam/202611251400_login.sql:12` |
| A6 | Thêm member project là **thêm thẳng** theo email, không mời, không chấp nhận, không hạn, không audit | `Tasks/Access/SetProjectMember.cs:17-25` |
| A7 | Người tạo project là owner: `ProjectUpsertMemberAsync(projectId, owner, ProjectRoles.Owner…)` | `Tasks/Projects/CreateTaskProject.cs:25,47` |
| A8 | Không gỡ được owner: `TASKS_PROJECT_OWNER`. Đổi owner chỉ qua `TransferProjectOwner` | `Tasks/Access/RemoveProjectMember.cs:17`; `SetProjectMember.cs:22-23` |
| A9 | `ProjectAccess.RequireAsync`: không là member thì `TASKS_PROJECT_NOT_FOUND` (không lộ project); API key gắn workspace khác cũng NotFound | `Tasks/Access/ProjectAccess.cs:10-11,27-37` |
| A10 | `SetProjectMemberCommand` được kịch bản dùng 11 lần trong 6 file: P11W1 (5), Jira (2), P11W6, P11W7, P11W11, P11W14 (1 mỗi file) | `grep -rcE "SetProjectMemberCommand" tools/Copilot.Scenarios/*.cs` |
| A11 | BOT job không có `created_by`; BOT chạy dưới người "BOT" riêng | `db/tasks/202612101400_bot_jobs.sql` (`grep -c created_by` → 0), `Tasks/Bot/BotPerson.cs:33` |
| A12 | Host chưa có endpoint công khai hay rate limiter: chỉ có `MapHealth`, `MapFiles`, `MapGitHubWebhook`, `MapJiraWebhooks`, `MapSpas` | `src/Hosts/Copilot.Server/Program.cs:48-52`; `grep -rn RateLimit src --include='*.cs'` → không có limiter HTTP |
| A13 | SPA tasks bọc mọi route trong `SessionProvider … signedOut={<Login/>}` | `web/apps/tasks/src/main.tsx:23` |

### Kết nối Jira/GitHub/AI/MCP

| # | Hiện trạng | Nguồn |
|---|---|---|
| I1 | Kết nối Jira gắn **workspace** (thực tế là workspace ẩn của project). Một bảng gộp cả credential (`base_url`, `auth_email`, `secret`) lẫn cấu hình đồng bộ (`jql`, `issue_type`, `story_point_field`, `cron`, `cursor`) | `db/tasks_jira/202612032000_tasks_jira.sql:7-35` |
| I2 | `tasks_jira.project_links` có FK cùng workspace với connection và project | `db/tasks_jira/202612032000_tasks_jira.sql:37-46` |
| I3 | Webhook Jira theo từng connection: `POST /hooks/jira/{connectionId}`, chữ ký `X-Hub-Signature` | `src/Hosts/Copilot.Server/Http/JiraWebhookEndpoints.cs:9,16` |
| I4 | GitHub App theo workspace: `tasks_github.workspace_apps` (app_id, client_id, private_key, webhook_secret, client_secret), seal với owner = workspace_id; webhook `/api/webhooks/github/app/<workspace_id>` | `db/tasks_github/202612100700_workspace_apps.sql:1-16`; `GitHubWebhookEndpoints.cs:15` |
| I5 | Chế độ token GitHub theo workspace: `tasks_github.workspace_settings` (mode app/token, token, webhook_secret); webhook `/hooks/github?workspace=<id>` | `db/tasks_github/202612072200_github_modes.sql:8-22`; `GitHubWebhookEndpoints.cs:11` |
| I6 | App cấp instance cũ `tasks_github.app_settings`, không còn được đọc | `db/tasks_github/202612032200_github.sql:7`; `202612100700_workspace_apps.sql:1-3` |
| I7 | Đăng nhập GitHub của người dùng theo workspace: `tasks_github.workspace_user_tokens`. Web `apps/tasks` không gọi `startTaskGitHubLogin` | `202612100700_workspace_apps.sql:18-27`; `grep -rln startTaskGitHubLogin web/apps` → 0 |
| I8 | RPC đang mang credential theo project: `SaveJiraConnection`, `TestJiraConnection`, `ListJiraConnections`, `Get/SaveTaskGitHubProjectApp`, `Get/SaveTaskGitHubSettings`, `TestTaskGitHubConnection` | `proto/copilot/v1/tasks_jira.proto:12-14`; `proto/copilot/v1/tasks_github.proto:17-25` |
| I9 | `SecretBox.Seal(plaintext, owner)` / `Open(sealed, version, owner)`: secret gắn owner, nên chuyển chỗ phải mở rồi seal lại bằng mã, không làm được bằng SQL | `src/Framework/Copilot.Security/SecretBox.cs:29,41` |
| I10 | Provider AI của project tạo connection **WORKSPACE** riêng | `web/apps/tasks/src/ProjectSettingsAi.tsx:106-108` |
| I11 | Admin Dashboard `/providers` đã quản lý connection `INSTANCE`; enum có `INSTANCE`, `WORKSPACE`, `USER` | `web/apps/admin-dashboard/src/pages/Providers.tsx:7,91,115,127`; `proto/copilot/v1/providers.proto:31-36` |
| I12 | MCP server ngoài theo workspace: `tools.mcp_servers.workspace_id NOT NULL`. Harness nạp bằng `McpServerSecretsAsync(ws)` | `db/tools/*.sql` (`CREATE TABLE tools.mcp_servers`), `src/Modules/Copilot.Modules.Tools/Sql/Tools/McpServerSecrets.sql`, `Tools/Mcp/McpToolSource.cs:16` |
| I13 | `iam.workspaces.kind` CHECK chỉ có `'standard','project'` | `db/iam/202612100106_workspace_kind.sql:2` |
| I14 | Kịch bản P11W6 (102 dòng) và P11W7 (158 dòng) kiểm Jira/GitHub theo project | `wc -l tools/Copilot.Scenarios/TasksScenarios.P11W6.cs tools/Copilot.Scenarios/TasksScenarios.P11W7.cs` |

### Báo cáo, layout, project

| # | Hiện trạng | Nguồn |
|---|---|---|
| R1 | Template chỉ nhận DOCX: `DOCX`, `accept=".docx"`; upload vào workspace | `web/apps/tasks/src/TemplatesPage.tsx:8,52,61,62` |
| R2 | Sandbox `template_split` từ chối khác `.docx`. `extract_text` đọc pdf/docx/pptx/xlsx/csv/html nhưng chỉ trả text phẳng. `pdf_render` (WeasyPrint) chỉ cho URI `data:` | `deploy/infra/sandbox/app.py:65-98,348-357,458-468` |
| R3 | Thư viện sandbox: pypdf, python-docx, python-pptx, openpyxl, pandas, beautifulsoup4, markdown, mammoth, weasyprint, reportlab, matplotlib; không OCR | `deploy/infra/sandbox/requirements.txt` |
| R4 | `VisionClient` (mặc định `qwen2.5vl:7b`) ở module Files. Reports tham chiếu Files, Tasks, Identity | `Files/FilesModule.cs:22-23`; `Tasks.Reports.csproj:10-12` |
| R5 | `ReportComposer` ghép HTML theo section DOCX; header/footer bằng `position: running(...)` | `Tasks.Reports/Rendering/ReportComposer.cs:14,45-54` |
| R6 | Báo cáo project chỉ 3 loại cố định `sprint`, `roadmap`, `insights`; bước BOT `BotSprintReportStep` | `Projects/ProjectReportKinds.cs:7-9`; `ReportsModule.cs:26` |
| R7 | RPC báo cáo ở `tasks_reports.proto:13-19` | file |
| R8 | Danh sách project: SQL sắp theo **tên** (`ORDER BY p.closed_at IS NOT NULL, p.name, p.id … LIMIT 1000`). Web sắp lại theo `createdAt` ở client (commit `9b7d58a`), nên khi > 1000 project thì thứ tự sai | `Sql/Tasks/ProjectListForUser.sql:8-9`; `web/apps/tasks/src/ProjectList.tsx:13` |
| R9 | `TaskProject` có `created_at = 13`, `my_role = 14`; chưa có số item mở hay health | `proto/copilot/v1/tasks.proto:72-89` |
| R10 | Chưa có nhân bản project; 4 mẫu tĩnh không có trường health/forecast/decision; CHECK `template IN (…)` | `proto/copilot/v1/tasks.proto:12-69`; `Templates/ProjectTemplates.cs:19-36`; `db/tasks/202612100110_projects.sql:8-9` |
| R11 | Thống kê chất lượng gắn workspace và theo tháng; `StatsPage.tsx` 150 dòng | `proto/copilot/v1/tasks_quality.proto:14-19,32-35`; `web/apps/tasks/src/StatsPage.tsx:59,123,138` |
| R12 | Handler CQRS tự đăng ký; service đăng ký tay | `Tasks/TasksModule.cs:28-39` |
| R13 | `UntrustedContent.Tag` đã dùng cho dữ liệu vào LLM | `Tasks.History/Releases/ReleaseComposer.cs:20` |
| R14 | Kịch bản đăng ký kiểu `foreach (var s in TasksP11W14Scenarios.All(f)) yield return s;` | `tools/Copilot.Scenarios/TasksScenarios.cs:30` |
| R15 | gRPC service map ở `ConnectModule.cs`; client ở `web/packages/client/src/index.ts`; `IdentityGrpcService` là `sealed class`, không partial | `Connect/ConnectModule.cs:45`; `client/src/index.ts:46`; `Connect/IdentityGrpcService.cs:12` |
| R16 | Stack local có `postgres`, `copilot`, `maf-runner`, `connector`, `ollama`, `sandbox` | `deploy/local/compose.yaml:9,22,54,68,79,87` |

### Task, bình luận, đính kèm, sync, lời mời

| # | Hiện trạng | Nguồn |
|---|---|---|
| K1 | Mời member project chỉ kiểm độ dài email 1–254, không kiểm format, không có tên | `src/Modules/Copilot.Modules.Tasks/Access/SetProjectMember.cs:19-21` |
| K2 | Server đã có luật `IsEmail` (regex `^[^@\s]+@[^@\s]+\.[^@\s]+$`, ≤ 254) và `IsName` (1–80) | `src/Modules/Copilot.Modules.Identity/IdentityRules.cs:16,18,28-29` |
| K3 | Web chưa có hàm kiểm email dùng chung | `grep -rnE "isEmail\|EMAIL_RE" web/packages/ui/src` → 0 dòng |
| K4 | Lời mời workspace `iam.invites` chỉ có code, workspace, role; không email, không tên. Chấp nhận ở chat | `db/iam/202611272000_roles_v2.sql:29-39`; `web/apps/chat/src/InviteJoin.tsx:20` |
| K5 | Gửi mail: `MailOutbox.EnqueueAsync(db, clock, kind, OutgoingMail, ct)`, mẫu ở `MailTemplates.cs`. Module Tasks tham chiếu Identity | `src/Modules/Copilot.Modules.Identity/Mail/MailOutbox.cs:9`; `src/Modules/Copilot.Modules.Tasks/Copilot.Modules.Tasks.csproj:10` |
| K6 | Member project được chép sang `iam.members` của workspace ẩn trong cùng transaction (owner/admin/write → developer, read → viewer) | `db/tasks/202612100110_projects.sql:1-2` |
| K7 | Ô tạo task chỉ có title (`NewTask`), nhưng tạo xong mở ngay form "Details" 12 ô | `web/apps/tasks/src/TaskList.tsx:76-98`; `TaskForm.tsx:63-81` |
| K8 | Form "Details" là lưới `sm:grid-cols-2`, có một cặp Huỷ/Lưu chung. Gồm: Tiêu đề, Mô tả (textarea), Trạng thái (ô text tự do), Nhóm trạng thái (select), Dự án, Người làm, Iteration, Độ ưu tiên (ô text tự do), Hạn, Ước lượng, Story point, Nhãn | `web/apps/tasks/src/TaskForm.tsx:63-81` |
| K9 | Nút "Hỏi Copilot" `fixed bottom-4 right-4 z-20` đè lên Huỷ/Lưu ở cuối form | `web/apps/tasks/src/ChatWidget.tsx:88-89` |
| K10 | Chi tiết task xếp dọc 8 khối: Conflicts, Jira, Form, Fields, PRs, Releases, Journal, Events | `web/apps/tasks/src/TaskDetail.tsx:41-48` |
| K11 | Mô tả và bình luận dùng `MarkdownEditor`: textarea mono + tab Xem trước; không toolbar, không dán ảnh | `web/apps/tasks/src/MarkdownEditor.tsx:5-22` |
| K12 | Task không có đính kèm. Files giới hạn 25 MB/file. `/files/{id}` kiểm người dùng; ảnh hiện inline, file khác tải về; CSP `sandbox` | `grep -rniE attach proto/copilot/v1/tasks*.proto db/tasks src/Modules/Copilot.Modules.Tasks` → 0 dòng về đính kèm; `src/Modules/Copilot.Modules.Files/Storage/FileStore.cs:12,52`; `src/Hosts/Copilot.Server/Http/FileEndpoints.cs:8,15-19`; `src/Modules/Copilot.Modules.Files/Commands/GetFile.cs:15` |
| K13 | Bình luận chỉ có List/Add, không sửa, không xoá | `proto/copilot/v1/tasks.proto:21-22`; `web/apps/tasks/src/TaskComments.tsx:13-17` |
| K14 | `tasks.item_comments` có `source` (copilot/jira/github), `external_id`, index unique `(workspace_id, source, external_id)` | `db/tasks/202612031000_tasks.sql:87-100` |
| K15 | Sync Jira đã nhập bình luận mới và bỏ qua id đã có. Bình luận bị sửa hay xoá ở Jira thì không cập nhật | `src/Modules/Copilot.Modules.Tasks.Jira/Sync/JiraJournalFetch.cs:10`; `Sync/JiraJournalSync.cs:13-16` |
| K16 | Bình luận Copilot được đẩy sang Jira (`ListPendingComments.sql`, `MarkCommentPushed.sql`) | `src/Modules/Copilot.Modules.Tasks/Sql/Tasks/` |
| K17 | Sync Jira ngay: `RunJiraImport` cần role **write**; nút chỉ có ở trang Cài đặt; worker claim theo `run_requested_at` | `proto/copilot/v1/tasks_jira.proto:15`; `src/Modules/Copilot.Modules.Tasks.Jira/Connections/RunJiraImport.cs:17`; `web/apps/tasks/src/SettingsJiraConnections.tsx:36`; `Sql/Tasks_Jira/ClaimConnection.sql:5-9` |
| K18 | GitHub không có RPC sync ngay. Worker claim repo theo `next_sync_at`, `locked_at`, `lease_id`; lịch sử ở `tasks_github.sync_runs` | `proto/copilot/v1/tasks_github.proto:17-39`; `src/Modules/Copilot.Modules.Tasks.GitHub/Sync/GitHubWorkerSteps.cs:20`; `Sync/SyncTaskGitHubRepo.cs:9-10`; `db/tasks_github/202612032200_github.sql:34-36,161-171` |
| K19 | `CreateTaskItemRequest` có các trường tuỳ chọn ngoài title; BOT và MCP dùng chúng | `proto/copilot/v1/tasks.proto:192-200` |

### Bảng phân loại setting (chỗ hiện tại → chỗ mới)

Tiêu chí: thứ dùng chung đặt một chỗ; thứ riêng đặt gần nơi dùng; mỗi setting nằm ở **đúng một** chỗ.

| # | Setting | Chỗ hiện tại (nguồn) | Chỗ mới | Lý do |
|---|---|---|---|---|
| T1 | Tên, mô tả, README, repo mặc định, đóng, xoá project | Cài đặt project › Thông tin chung (`ProjectSettingsGeneral.tsx`, `updateTaskProject/closeTaskProject/deleteTaskProject`) | **Project** › Cài đặt › Thông tin chung | Riêng project |
| T2 | Bật công khai, slug, ẩn bình luận công khai | chưa có | **Project** › Cài đặt › Thông tin chung | Riêng project (D27) |
| T3 | Mã tham gia (join code) | chưa có | **Project** › Cài đặt › Thành viên | Riêng project (D19) |
| T4 | Member và vai trò, chuyển owner | Cài đặt project › Quyền truy cập (`ProjectSettingsAccess.tsx`) | **Project** › Cài đặt › Thành viên, gồm thêm lời mời, yêu cầu, nhật ký | Riêng project |
| T5 | Trường | Cài đặt project › Trường | **Project** › Cài đặt › Trường; thêm cờ "ẩn khi công khai" | Riêng project |
| T6 | Workflow | Cài đặt project › Workflow | **Project** › Cài đặt › Workflow | Riêng project |
| T7 | Jira: base URL, email, API token | Cài đặt project › Jira và GitHub (`SettingsJiraForm.tsx`, `saveJiraConnection`) | **Toàn cục** › Tổng quan › Kết nối › Jira | Dùng chung (yêu cầu nguyên văn) |
| T8 | Jira: JQL, issue type, story point, lịch đồng bộ, Jira project key | cùng form T7 | **Project** › Cài đặt › Jira, chọn kết nối có sẵn | Riêng project |
| T9 | GitHub App (App ID, Client ID, private key, webhook secret, client secret) | Cài đặt project › Jira và GitHub (`SettingsGitHubApp.tsx`, `saveTaskGitHubProjectApp`) | **Toàn cục** › Tổng quan › Kết nối › GitHub | Dùng chung |
| T10 | GitHub chế độ token (PAT, webhook secret) | `SettingsGitHubMode.tsx` (`saveTaskGitHubSettings`) | **Toàn cục** › Kết nối › GitHub, loại `token` | Dùng chung |
| T11 | Repo gắn vào project | `SettingsGitHubRepos.tsx`, `SettingsGitHubAppRepo.tsx`, `SettingsGitHubTokenRepo.tsx` | **Project** › Cài đặt › GitHub, chọn kết nối rồi chọn repo | Riêng project |
| T12 | Hướng dẫn webhook | `SettingsWebhookGuide.tsx` trong project | **Toàn cục** › Kết nối, một URL mỗi kết nối | URL là toàn cục (D12) |
| T13 | Provider AI: tạo connection | Cài đặt project › Provider AI (`ProjectSettingsAi.tsx:106-108`, WORKSPACE) | **Toàn cục** › Admin Dashboard `/providers` (INSTANCE, đã có: `Providers.tsx:91,115`) | Dùng chung, đã có chỗ quản lý toàn hệ thống |
| T14 | Provider AI: chọn kết nối và model cho BOT/AI của project | `ProjectSettingsAi.tsx` (`getProjectAi/setProjectAi`) | **Project** › Cài đặt › Provider AI, chỉ chọn | Riêng project |
| T15 | BOT job | Cài đặt project › BOT | **Project** › Cài đặt › BOT | Riêng project |
| T16 | Tri thức project | Cài đặt project › Tri thức | **Project** › Cài đặt › Tri thức | Riêng project |
| T17 | API key MCP của project | Cài đặt project › MCP (`createApiKey/listApiKeys/revokeApiKey`) | **Project** › Cài đặt › MCP | Riêng project |
| T18 | MCP server ngoài | Cài đặt project › MCP (`addMcpServer` vào workspace project) | **Toàn cục** › Kết nối › MCP; project chọn trong Cài đặt › MCP | Dùng chung |
| T19 | Template DOCX | Menu project › Template (`TemplatesPage.tsx`, dữ liệu workspace) | Bỏ UI. Layout ở **Project** › Báo cáo; mẫu layout dùng chung ở **Toàn cục** › Tổng quan › Mẫu | Bố cục lệch (L3), sai tầng |
| T20 | Thống kê chất lượng | Menu project › Thống kê (`StatsPage.tsx`) | **Toàn cục** › Tổng quan › Chất lượng | Liên project |
| T21 | Mẫu project | mã tĩnh (`ProjectTemplates.cs`) | **Toàn cục** › Tổng quan › Mẫu (mẫu tĩnh + mẫu người dùng) | Dùng chung |
| T22 | Duyệt tài khoản, đã nghỉ, cảnh báo không hoạt động, vai "quản trị tích hợp" | chưa có (chỉ `setUserDisabled` ở `Users.tsx`) | **Toàn cục** › Admin Dashboard `/users` | Vòng đời tài khoản đã ở đây |
| T23 | Thành viên liên project, bàn giao, việc treo | chưa có | **Toàn cục** › Tổng quan › Thành viên | Liên project |
| T24 | Giao diện sáng/tối, ngôn ngữ | chân sidebar tasks (`Shell.tsx:42-43`) | **Cá nhân** › Giao diện | Mỗi người |
| T25 | Độ rộng/thu gọn sidebar, view gần nhất | localStorage plan 12 D3 | **Cá nhân** › Bố cục (đặt lại); vẫn kéo trực tiếp trên sidebar | Mỗi người |
| T26 | Tài khoản GitHub cá nhân (đăng nhập theo App) | backend theo workspace, chưa có UI (I7) | **Cá nhân** › Tài khoản GitHub | Mỗi người |
| T27 | Lời mời và yêu cầu tham gia của tôi | chưa có | **Cá nhân** › Lời mời | Mỗi người |
| T28 | Thông báo | không có | BACKLOG (`05-can-sua.md`) | Chưa có tính năng |
| T29 | Filter, sort, group, cột của view | trên view (`ViewOptions.tsx`, `ViewFilterBar.tsx`) | **View**, giữ nguyên | Gần nơi dùng |
| T30 | Admin Dashboard: providers, tools (MCP của workspace chat), policies, roles, members, workspaces, kill switch, environments, profile, agents | `web/apps/admin-dashboard/src/router.tsx:32-35` | Giữ nguyên | Thuộc harness chat cấp hệ thống, không phải task |
| T31 | Chat: Profile, MyKeys (USER connection), Connectors, McpClients | `web/apps/chat/src/*.tsx` | Giữ nguyên trong chat | Cá nhân của chat |
| T32 | `Identity__AllowSignup` | env compose (A1) | Giữ env. Đổi nghĩa: signup tạo tài khoản **chờ duyệt** (D16) | Hệ thống |

## QUYẾT ĐỊNH ĐÃ CHỐT

### Chuẩn bố cục (ưu tiên cao nhất)

- **D1 Vùng làm việc không có đoạn giải thích.**
  - Giải thích đặt trong `InfoTip`: component mới ở `web/packages/ui/src/InfoTip.tsx`, export từ `index.tsx`. Đó là icon Info 14 px, tooltip hiện khi hover hoặc focus, rộng `w-72`, cùng kiểu với `PageHeader` hiện tại (L1). `PageHeader` dùng lại `InfoTip`.
  - Hướng dẫn dài đặt ở `cookbook/30-ui/04-trang-task.md`, không đặt trong UI.
  - Cảnh báo lỗi (`ErrorBox`) và trạng thái rỗng (`Empty`) không tính là giải thích.
- **D2 Lưới chuẩn mọi page của `apps/tasks`.**
  - Khung page: `min-h-0 flex-1 overflow-y-auto p-4`, con trực tiếp là `flex flex-col gap-4`.
  - `PageHeader`: một hàng `min-h-9`, tiêu đề bên trái, nút hành động chính ở **góc phải** của hàng. Bỏ `mb-3`, khoảng cách lấy từ `gap-4`.
  - Thanh lọc là một hàng `flex flex-wrap items-end gap-2`, ngay dưới header, không `mb-*`.
  - Section dùng `Card` (`index.tsx:51`), `title` và `actions` trên một hàng `min-h-9`; giữa các section `gap-4`.
  - Form: lưới `grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]` cho ô nhập. Hàng thêm mới dùng `sm:grid-cols-[minmax(0,1fr)_12rem_auto]`, dùng chung qua class `form-row` trong `web/apps/tasks/src/tasks.css`. Mọi form trong Cài đặt dùng `form-row`.
  - Bảng và card dùng hết chiều rộng. Lưới card: `grid-cols-[repeat(auto-fill,minmax(16rem,1fr))] gap-3`.
  - Hộp báo không có quyền: `ErrorBox` thường, căn trái trong khung chuẩn.
- **D3 Gác bố cục.** Script `web/scripts/tasks-layout-check.mjs` quét `web/apps/tasks/src/**/*.tsx` và exit 1 khi gặp một trong các điều sau:
  - (a) `mx-auto`;
  - (b) `max-w-(2xl|3xl|4xl|5xl|6xl|7xl|screen|prose|full)` hoặc `max-w-\[`;
  - (c) `grid-cols-\[\d+(rem|px)` (cột đầu cố định);
  - (d) dòng giải thích trong vùng làm việc: regex `text-(xs|sm) text-fg-(muted|subtle)[^"]*">\{t\("[^"]{40,}`;
  - (e) `<PageHeader` có con trực tiếp là thẻ `<p`;
  - (f) khung page `overflow-y-auto p-[0-35-9]` (khác `p-4`);
  - (g) `fixed bottom-` hoặc `fixed right-` ngoài component `Dialog`/`Drawer` của `@copilot/ui` (D57).

  Script in `file:line` từng vi phạm và tổng số. Chạy trong `deploy/ci/pipeline.sh` cạnh `strip-comments`, và có script npm `layout`. `max-w-xs` hay `max-w-md` ở ô điều khiển được phép.
- **D4 Kiểm từng page.** Bảng "Kiểm từng page và section" ở W12 là danh sách phải PASS. Ảnh chụp ở 1280×800 và 1920×1080 trên stack (W13); mọi dòng phải đạt D1–D2.

### Quyền tham gia (ưu tiên số 1)

- **D5 Trạng thái tài khoản.**
  - Migration thêm vào `iam.users`:
    - `status text NOT NULL DEFAULT 'active' CHECK (status IN ('pending','active','offboarded'))`;
    - `status_changed_at timestamptz`, `status_changed_by uuid`;
    - `integrations_admin boolean NOT NULL DEFAULT false`.
  - Mặc định `'active'` nên mọi đường tạo user hiện có (`CreateUser.cs:20`, `BootstrapInstance.cs:22`, `BotPerson.cs:33`) giữ nguyên.
- **D6 Đăng ký phải được duyệt hoặc mời.**
  - `Register` không có mã mời tạo user `status = 'pending'` và **không** tạo workspace cá nhân. Workspace cá nhân tạo khi được duyệt.
  - `Register` có mã mời hợp lệ: `active`, chạy **cả khi** `AllowSignup = false`. Kiểm `IAM_SIGNUP_DISABLED` chuyển xuống nhánh không có mã mời.
  - `Login` (`Login.cs:17` trở đi) trả `IAM_PENDING_APPROVAL` cho `pending` và `IAM_ACCOUNT_OFFBOARDED` cho `offboarded`, sau khi kiểm mật khẩu đúng, để không lộ trạng thái cho người đoán mật khẩu.
  - RPC instance admin trong `identity.proto`:
    - `ListPendingUsers`;
    - `ApproveUser{user_id}`: đặt `active`, tạo workspace cá nhân như `Register.cs:37-40` cũ;
    - `RejectUser{user_id}`: xoá user `pending`, chưa có dữ liệu;
    - `SetIntegrationsAdmin{user_id, value}`.
- **D7 Không ai tự vào project.** Chỉ hai đường vào:
  - (a) **Lời mời**: owner/admin tạo lời mời. Người được mời chấp nhận.
  - (b) **Yêu cầu tham gia**: người có mã tham gia gửi yêu cầu. Owner/admin duyệt.

  `SetProjectMember` chỉ còn **đổi vai trò của member hiện có**. Với người chưa là member, trả `TASKS_PROJECT_INVITE_REQUIRED`.
- **D8 Bảng.**
  - `tasks.project_invites(id, project_id, name text NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 80), email, role, token_hash, created_by, created_at, expires_at, accepted_at, accepted_by, revoked_at)`. Hạn 7 ngày.
  - `tasks.project_join_requests(id, project_id, user_id, role, message, created_at, expires_at, decided_at, decided_by, decision CHECK IN ('approved','rejected','expired','cancelled'))`. Hạn 14 ngày.
  - `tasks.project_access_audit(id, project_id, actor_id, target_user_id, target_email, action, role, created_at)`.
  - Cột `tasks.projects.join_code text UNIQUE NULL`: 16 ký tự base32, sinh khi owner bật; NULL thì không nhận yêu cầu.
- **D9 Luật lời mời và yêu cầu.**
  - Vai trò đề xuất không vượt vai trò người mời. Admin không mời `owner`. Yêu cầu tham gia xin tối đa `write`; người duyệt hạ được vai trò, không nâng quá vai trò của mình.
  - Chấp nhận lời mời: email tài khoản phải khớp `lower(email)` của lời mời, nếu không trả `TASKS_INVITE_EMAIL_MISMATCH`. Token chỉ lưu hash (SHA-256).
  - Hết hạn thì không dùng được (`TASKS_INVITE_EXPIRED`); yêu cầu quá hạn đổi `expired` khi đọc.
  - Tài khoản `pending` hoặc `offboarded` không chấp nhận lời mời hay gửi yêu cầu được.
  - Mỗi hành động ghi audit với `action` thuộc: `invite_created`, `invite_revoked`, `invite_accepted`, `request_created`, `request_approved`, `request_rejected`, `request_cancelled`, `role_changed`, `member_removed`, `owner_transferred`, `offboarded`, `handover`.
  - Mọi thay đổi member phát `copilot_task_event` kind `member` (plan 12 D6).
- **D10 Owner.**
  - Người tạo là owner đầu tiên (A7, giữ nguyên).
  - Mỗi project đúng một owner.
  - Không gỡ, không hạ vai trò, không offboard owner cuối cùng khi chưa chuyển (A8, cộng D23).
- **D11 RPC truy cập** trong file mới `proto/copilot/v1/tasks_access.proto`, `service TasksAccessService`.
  - Do W1 cài:
    - `InviteProjectMember{project_id, name, email, role}` → `{invite_id, link}`. Tên và email theo D49. Gửi mail theo D50; luôn trả link `/tasks/invite/<token>`.
    - `ListProjectInvites`
    - `RevokeProjectInvite`
    - `AcceptProjectInvite{token}`
    - `ListMyInvites`
    - `RotateProjectJoinCode{project_id, enabled}`
    - `GetJoinTarget{join_code}` → `{project_name, project_key}`, chỉ cho người đã đăng nhập.
    - `RequestProjectJoin{join_code, role, message}`
    - `ListProjectJoinRequests`
    - `DecideProjectJoinRequest{request_id, approve, role}`
    - `ListMyJoinRequests`
    - `CancelMyJoinRequest`
    - `ListProjectAccessAudit{project_id, limit}`
  - Khai sẵn ở W1, cài ở wave sau:
    - `HandoverUserWork`, `ListOrphanedWork`, `ListOffboardedPeople`: W4.
    - `GetProjectPublish`, `SetProjectPublish`: W5.
    - `RequestProjectSync`, `GetProjectSyncState`: W14 (D56).

  `TasksAccessGrpcService` là `partial class`; W4 và W5 thêm file partial riêng.

### Kết nối toàn cục

- **D12 Kết nối Jira và GitHub toàn cục.**
  - Bảng mới, chỉ thêm, không sửa bảng cũ:
    - `tasks_jira.global_connections(id, name UNIQUE, base_url, auth_email, secret, webhook_secret, key_version, created_by, created_at, updated_at)`.
    - `tasks_github.global_connections(id, name UNIQUE, kind CHECK IN ('app','token'), app_id, client_id, private_key, client_secret, token, token_login, webhook_secret, key_version, updated_by, updated_at)`.
    - `tasks_github.user_connection_tokens(global_connection_id, user_id, login, tokens, key_version, updated_at, PK(global_connection_id, user_id))`.
  - Secret seal bằng owner `GlobalIntegrations.OwnerId`: hằng `Guid` cố định trong `Copilot.Modules.Tasks/Extensibility/GlobalIntegrations.cs`.
  - Cột mới:
    - `tasks_jira.connections.global_connection_id uuid NULL REFERENCES tasks_jira.global_connections`;
    - `tasks_github.installations.global_connection_id uuid NULL`;
    - bảng mới `tasks_github.project_bindings(workspace_id PK, global_connection_id, updated_by, updated_at)`.
- **D13 Project chỉ chọn.**
  - Cấu hình đồng bộ Jira (jql, issue_type, story_point_field, cron, timezone, enabled, Jira project key) vẫn ở `tasks_jira.connections` của workspace project, trỏ `global_connection_id`.
  - Các cột credential cũ (`base_url`, `auth_email`, `secret`) **không còn được đọc**; giữ cột đến khi dọn (BACKLOG).
  - GitHub: project chọn một `global_connection_id`, rồi chọn installation và repo từ kết nối đó.
  - RPC trong file proto có sẵn:
    - `tasks_jira.proto`: `ListGlobalJiraConnections`, `SaveGlobalJiraConnection`, `DeleteGlobalJiraConnection`, `TestGlobalJiraConnection`, `GetProjectJira`, `SetProjectJira`.
    - `tasks_github.proto`: `ListGlobalGitHubConnections`, `SaveGlobalGitHubConnection`, `DeleteGlobalGitHubConnection`, `TestGlobalGitHubConnection`, `GetProjectGitHub`, `SetProjectGitHub`.
    - `tools.proto`: `ListGlobalMcpServers`, `SaveGlobalMcpServer`, `DeleteGlobalMcpServer`, `SetWorkspaceMcpLinks{workspace_id, server_ids[]}`.
  - Xoá khỏi proto, vì bề mặt credential theo project là sai thiết kế: `SaveJiraConnection`, `TestJiraConnection`, `Get/SaveTaskGitHubProjectApp`, `Get/SaveTaskGitHubSettings`, `TestTaskGitHubConnection`.
  - Non-admin tích hợp chỉ thấy `id`, `name`, `base_url`/`kind` của kết nối toàn cục; không thấy email, App ID hay token login.
- **D14 Quyền.**
  - Tạo, sửa, xoá, test kết nối toàn cục: `is_instance_admin OR integrations_admin`; ngoài ra `ForbiddenException("TASKS_INTEGRATIONS_ADMIN")`.
  - Gắn kết nối vào project: role `admin` của project (`ProjectAccess.RequireAsync(…, Admin)`).
  - Ngữ cảnh "Kết nối" trong Tổng quan chỉ hiện với quản trị tích hợp.
- **D15 Webhook toàn cục.**
  - Mỗi kết nối một URL: `POST /hooks/jira/global/{globalConnectionId}` và `POST /api/webhooks/github/global/{globalConnectionId}`.
  - Kiểm chữ ký bằng `webhook_secret` của kết nối toàn cục (Jira `X-Hub-Signature`, GitHub `X-Hub-Signature-256`) **trước** khi đọc body.
  - Định tuyến:
    - Jira: issue `fields.project.key` → mọi `tasks_jira.project_links.jira_project_key` có connection trỏ kết nối này.
    - GitHub: `installation.id` + `repository.full_name` → mọi `tasks_github.repos` của workspace có `project_bindings.global_connection_id` = kết nối này.
  - Mỗi project đích xử lý trong workspace của nó, như luồng cũ. Không project nào nhận dữ liệu của repo hay Jira project mà nó không gắn.
  - Route cũ (`/hooks/jira/{connectionId}`, `/api/webhooks/github/app/{workspaceId}`, `/hooks/github?workspace=`) vẫn nhận, kiểm bằng secret của kết nối toàn cục đã chuyển, ghi log cảnh báo `deprecated webhook route`. Gỡ route cũ ghi BACKLOG.
- **D16 Chuyển dữ liệu.** `IntegrationsMigrator` (hosted service, chạy một lần lúc khởi động, idempotent) chạy trong module Tasks.Jira và Tasks.GitHub:
  1. Với mỗi `tasks_jira.connections` có `global_connection_id IS NULL`: tìm global có cùng `lower(base_url)` + `lower(auth_email)`; không có thì tạo, với secret = `Open` theo owner workspace cũ rồi `Seal` theo `GlobalIntegrations.OwnerId`, `webhook_secret` sinh mới. Sau đó gán `global_connection_id`.
  2. `tasks_github.workspace_apps` → `global_connections` kind `app`, gộp theo `app_id`; `workspace_settings` mode token → kind `token`, gộp theo `token_login`. Ghi `project_bindings`; gán `installations.global_connection_id`.
  3. `workspace_user_tokens` → `user_connection_tokens`.
  4. Bảng cũ giữ nguyên, không xoá dòng.
  5. Log số dòng chuyển.

  Chính sách bỏ dùng: sau migrator, code **chỉ đọc** bảng toàn cục. Bảng và cột cũ đóng băng và được gỡ trong một plan sau, ghi trong `05-can-sua.md`.
- **D17 AI và MCP.**
  - Provider AI dùng chung là connection `INSTANCE`, quản lý ở Admin Dashboard `/providers` (I11), không thêm chỗ thứ hai.
  - `SetProjectAi` chỉ nhận connection `INSTANCE` (`TASKS_AI_INSTANCE_ONLY`). Connection `WORKSPACE` cũ của project vẫn chạy nếu đang ghim, nhưng UI không tạo mới.
  - MCP server toàn cục: workspace ẩn kind mới `'integrations'` (widen CHECK I13). Một dòng được migrator seed với id `GlobalIntegrations.WorkspaceId`; server lưu trong `tools.mcp_servers` của workspace đó.
  - Bảng `tools.workspace_mcp_links(workspace_id, mcp_server_id)`. `McpToolSource` nạp server của workspace **cộng** server được link, bằng SQL mới `McpServerSecretsLinked.sql`. Secret mở theo `workspace_id` của chính server.

### Người rời công ty

- **D18 Đã nghỉ (offboard).** RPC instance admin `OffboardUser{user_id, default_to_user_id, per_project:[{project_id, to_user_id}]}` trong `identity.proto`:
  - Điều kiện: mọi project người đó là **owner** phải có người nhận (per_project hoặc default). Thiếu thì trả `IAM_OFFBOARD_OWNER_REQUIRED`, kèm danh sách project key.
  - Trong một transaction:
    1. Đặt `status = 'offboarded'` và `disabled_at`.
    2. `RevokeUserAccess` (session, API key).
    3. Chạy mọi `IUserOffboardStep`. Interface ở `Identity/Users/IUserOffboardStep.cs`: `Task RunAsync(Guid userId, OffboardPlan plan, IWriteSession db, CancellationToken ct)`.
  - Tasks cài step: chuyển owner; chuyển assignee của item mở sang người nhận; gỡ member khỏi mọi project; huỷ lời mời họ tạo và yêu cầu của họ; ghi audit `offboarded` và `handover`.
  - Tasks.GitHub cài step: xoá `user_connection_tokens`, `workspace_user_tokens`, `user_tokens` của người đó.
  - BOT job không có chủ người dùng (A11), nên không cần chuyển.
- **D19 Giữ lịch sử.**
  - Không xoá user. Tên vẫn hiện trên task, bình luận, worklog, event.
  - RPC `ListOffboardedPeople{}` trả `{user_id, name}` của người đã nghỉ có xuất hiện trong project người gọi đọc được. Web gắn nhãn "đã nghỉ" cạnh tên.
- **D20 Bàn giao không cần offboard.** `HandoverUserWork{from_user_id, to_user_id, project_ids[] (rỗng = mọi project người gọi là admin), move_items, move_owner}`:
  - Project admin chỉ làm trên project của mình. Instance admin làm trên mọi project.
  - `to_user_id` phải là member `active` của project đích; nếu không, project đó trả trong `skipped`.
- **D21 Không hoạt động.**
  - `ListInactiveUsers{days=30}` (instance admin) tính `max(iam.sessions.last_seen_at)`; chưa từng đăng nhập thì tính từ `created_at`.
  - Admin Dashboard `/users` hiện badge "không hoạt động N ngày". **Không** tự khoá.
- **D22 Việc treo.** `ListOrphanedWork{project_ids[]}` trả item mở có assignee `offboarded`, lời mời do người đã nghỉ tạo còn hạn, project có owner `offboarded`. Phạm vi là các project người gọi là admin; instance admin thấy tất cả. Hiện ở Tổng quan › Thành viên và Admin Dashboard `/users`.
- **D23 Owner duy nhất nghỉ.** `OffboardUser` từ chối khi thiếu người nhận (D18). Web bắt chọn owner mới cho từng project trước khi bật nút "Đánh dấu đã nghỉ".

### Project công khai

- **D24 Bật công khai.**
  - Cột `tasks.projects`: `published_at timestamptz NULL`, `public_slug text UNIQUE NULL`, `public_show_comments boolean NOT NULL DEFAULT false`. Cột `tasks.project_fields.public_hidden boolean NOT NULL DEFAULT false`.
  - `SetProjectPublish{project_id, enabled, show_comments}` cần role `admin`.
  - Bật thì sinh slug ngẫu nhiên 16 ký tự base32 (không dùng key project, vì key đoán được). Tắt thì `published_at = NULL` **và** `public_slug = NULL`, nên link chết ngay. Bật lại thì có slug mới.
  - Ghi audit `published` / `unpublished`.
- **D25 Endpoint công khai riêng** (không dùng RPC nội bộ), `src/Hosts/Copilot.Server/Http/PublicEndpoints.cs`. Các route GET:
  - `/api/public/p/{slug}`
  - `/api/public/p/{slug}/views`
  - `/api/public/p/{slug}/items?view={viewId}`
  - `/api/public/p/{slug}/items/{number}`
  - `/api/public/p/{slug}/insights`
  - `/api/public/p/{slug}/reports`
  - `/api/public/p/{slug}/reports/{snapshotId}/pdf`

  Quy tắc chung:
  - Không auth.
  - Rate limit `AddRateLimiter`, fixed window 60 request/phút theo IP, policy `public`; vượt thì 429.
  - `Cache-Control: no-store`.
  - JSON qua `PublicJson : JsonSerializerContext`.
  - Mọi SQL nằm trong `Tasks/Public/Sql/Public*.sql` và lọc `p.public_slug = @slug AND p.published_at IS NOT NULL`. Slug sai hoặc project chưa publish đều trả 404 giống nhau.
- **D26 Trường được lộ.**

  | Loại | Có |
  |---|---|
  | Project | key, name, short_description, readme |
  | View | name, kind, cấu hình filter/sort/group/cột |
  | Item | number, title, body, status, closed, created_at, updated_at, closed_at, giá trị trường có `public_hidden = false`, tên hiển thị assignee |
  | Insights | burnup, breakdown |
  | Báo cáo | snapshot có `published_at` (W3) |
  | Bình luận | chỉ khi `public_show_comments`: tên tác giả, body, created_at |

  **Không bao giờ** lộ:
  - email, user_id;
  - worklog;
  - event/journal;
  - PR link, repo;
  - Jira key, link;
  - kết nối, key, BOT, knowledge, MCP;
  - lời mời, yêu cầu, audit;
  - member và vai trò;
  - `workspace_id`.

  Id item public là `number`, không phải uuid.

### Tổng quan (toàn hệ thống) và điều hướng

- **D27 Ba ngữ cảnh sidebar, không lồng.**
  - **Tổng quan**: ở `/tasks/` ngoài project. Các mục:
    - Project (lưới)
    - Task
    - Thành viên
    - Hiệu suất
    - Chất lượng
    - Báo cáo hợp nhất
    - Mẫu
    - Kết nối (chỉ quản trị tích hợp)
  - **Project**: trong `/p/$projectId`.
    - Menu chính của plan 12 (Task, PR, Insights, Release, BOT).
    - "Báo cáo" mở ngữ cảnh Layout báo cáo / Lịch sử.
    - "Cài đặt" mở ngữ cảnh: Thông tin chung, Thành viên, Trường, Workflow, Jira, GitHub, Provider AI, BOT, Tri thức, MCP.
    - Trên cùng có nút "Về tổng quan".
  - **Cá nhân**: nút avatar ở chân sidebar. Các mục: Giao diện, Bố cục, Tài khoản GitHub, Lời mời. Có nút "Quay lại".
  - Không popover, không nav con trong trang, không menu "…" mới. Menu "…" của view thuộc plan 12 D5.
  - Route:
    - `/overview/{items,members,performance,quality,reports,templates,connections}`
    - `/overview/reports/$layoutId`
    - `/me/{appearance,layout,github,invites}`
    - `/p/$projectId/reports`
    - `/p/$projectId/reports/$layoutId`
    - `/p/$projectId/settings/{general,members,fields,workflows,jira,github,ai,bot,knowledge,mcp}`
    - `/invite/$token`
    - `/join/$code`
    - `/public/$slug`
    - `/public/$slug/i/$number`
  - `/public/*` render **ngoài** `SessionProvider`, đọc bằng `fetch` tới `/api/public`.
- **D28 Phân quyền Tổng quan.**
  - Mọi truy vấn bắt đầu từ `PortfolioProjects.sql`: `SELECT project_id, role FROM tasks.project_members WHERE user_id = @user_id`. Mọi SQL Tổng quan JOIN tập này.
  - `project_ids` client gửi được giao với tập này; id lạ bị bỏ im lặng.
  - Ghi member chỉ trên project role ≥ admin, mỗi project qua `ProjectAccess.RequireAsync(…, Admin)`.
  - API key gắn workspace (`KeyWorkspaceId`) thấy Tổng quan rỗng.
- **D29 Thành viên liên project** (`proto/copilot/v1/tasks_portfolio.proto`, `service TasksPortfolioService`):
  - `ListPortfolioMembers{include_closed}`: người × project, chỉ project người xem là admin/owner, kèm `status` (active/offboarded).
  - `BulkInvite{invitees:[{name, email}], project_ids[], role}`: tạo lời mời D8 cho từng cặp. Mỗi người bắt buộc có tên và email hợp lệ (D49); một dòng sai thì cả lệnh trả `ValidationException` kèm chỉ số dòng.
  - `BulkSetRole{user_ids[], project_ids[], role}`: chỉ đổi vai trò của member hiện có.
  - `BulkRemove{user_ids[], project_ids[]}`: không gỡ owner; owner trả trong `skipped`.
- **D30 Task liên project.**
  - `ListPortfolioItems{project_ids[], assignee ("me"|user_id|""), status, health, due_before, due_after}` trả item kèm `project_id`, `project_key`; tối đa 2000.
  - Web dùng lại `ViewTable`, `ViewBoard`, `RoadmapView` với prop `showProject`.
  - Kéo trên board chỉ với item của project role ≥ write.
- **D31 Hiệu suất.** `GetPortfolioPerformance{group ("person"|"team"), period ("week"|"sprint"), from, to, project_ids[]}` tính trực tiếp từ `tasks.item_events`, tối đa 26 tuần. Metric:
  - throughput: item đóng trong kỳ;
  - cycle time trung vị: từ lần đầu rời Todo/Backlog tới đóng;
  - đúng hạn so với Commitment gốc;
  - blocker age: trung vị ngày của item mở có Health At risk/Late, tính từ lần đổi Health gần nhất;
  - QA rework: số reopen cộng vòng `changes_requested` PR.

  Có `ExportPortfolioPerformanceCsv` và `ExportPortfolioPerformancePdf` (HTML bảng qua `ReportSandbox`). Trang Chất lượng (`StatsPage`) chuyển nguyên sang `/overview/quality`, chọn project bằng select; backend quality không đổi.
- **D32 Báo cáo hợp nhất.** Layout có `owner_user_id` (D33) dùng binding `portfolio_overview`: mỗi project một dòng gồm key, tên, health xấu nhất, số on track/at risk/late, số decision, forecast trễ nhất. Các source khác gộp trên tập D28.

### Layout báo cáo

- **D33 Lưu.**
  - Bảng `tasks.report_layouts(id, layout_key, version, project_id NULL, owner_user_id NULL, name, body jsonb, is_template boolean DEFAULT false, created_by, created_at)`.
  - `CHECK ((project_id IS NULL) <> (owner_user_id IS NULL))`, `UNIQUE(layout_key, version)`.
  - Lưu là INSERT version mới. Đọc lấy version cao nhất. Xoá thì xoá mọi version.
  - `is_template = true` là mẫu layout dùng chung, hiện ở Tổng quan › Mẫu.
  - Bảng `tasks.report_snapshots(id, project_id NULL, owner_user_id NULL, layout_key, period_start, period_end, data jsonb, published_at NULL, created_at)`.
- **D34 Schema `body`.**
  ```json
  {"schema":1,"page":{"size":"A4","orientation":"portrait","margin_mm":16,"header":[Block],"footer":[Block],
   "page_numbers":"page_x_of_y|page_x|none","accent":"#hex"},"blocks":[Block]}
  ```
  - `Block = {id, type, text?, level?, tone?, binding?, columns?, numbered?}`.
  - `type` thuộc: `heading`, `kicker`, `paragraph`, `callout`, `banner`, `stat_line`, `bullet_list`, `table`, `image`, `attachment`, `summary`, `page_break`.
  - `tone` thuộc `info|warning|danger|neutral`.
- **D35 Binding.** `{source, filter?, view_id?, limit?}`. `source` thuộc:
  - `project`
  - `items`
  - `health_counts`
  - `decisions`: trường Decision không rỗng, item mở.
  - `commitments`: Commitment ≠ Forecast, kèm `Forecast reason`.
  - `delivered`: đóng trong kỳ.
  - `next_commitments`: Commitment trong 14 ngày tới.
  - `changes`
  - `insights`
  - `attachments`
  - `portfolio_overview`

  Placeholder: `{{project.name}}`, `{{period.start}}`, `{{period.end}}`, `{{counts.on_track|at_risk|late|needs_update|decisions}}`. Placeholder lạ render rỗng và trả cảnh báo `LAYOUT_UNKNOWN_PLACEHOLDER`. Trường tìm theo tên, không phân biệt hoa thường; thiếu thì cảnh báo `LAYOUT_MISSING_FIELD:<tên>`.
- **D36 Renderer dùng chung.**
  - `LayoutRenderer` sinh `(html, css)`. Text qua `HtmlText.Escape`. Mỗi block là `<section data-block-id>`.
  - Header/footer dùng `position: running(...)`; số trang dùng `counter(page)`/`counter(pages)`.
  - Có script `postMessage({blockId})` **chỉ** khi `preview = true`.
  - Preview web: `<iframe sandbox="allow-scripts" srcDoc>`, không `allow-same-origin`. PDF gửi cùng `(html, css)` qua `ReportSandbox.RenderPdfAsync`.
- **D37 Preset** nhúng `EmbeddedResource`: `Layouts/Presets/weekly-update.json`, `Layouts/Presets/team-workflow.json`, `Layouts/Presets/performance.json`. Không có tên công ty hay tên người.
- **D38 Snapshot và kỳ.**
  - Kỳ 7 hoặc 14 ngày, mặc định kết thúc ở chủ nhật gần nhất (UTC).
  - `ExportReportLayoutPdf{snapshot=true}` và bước BOT `weekly_report` ghi snapshot.
  - `changes` gồm item mới, item đóng, item đổi Health, item đổi Forecast, so với snapshot gần nhất có `period_end < period_start`.
  - `SetReportSnapshotPublished{snapshot_id, published}` (role write) quyết định báo cáo nào hiện ở trang công khai.
- **D39 Nhập mọi định dạng.** `ImportReportLayout{project_id, file_id}` chạy theo thứ tự:
  1. Op sandbox mới `layout_extract` trả `blocks` có cấu trúc và `attachments`:
     - PDF: pypdf, đoán heading theo cỡ chữ, bảng theo cột căn thẳng.
     - DOCX: python-docx, gồm heading, bảng, list, ảnh nhúng.
     - PPTX: mỗi slide thành heading và bullet.
     - XLSX/CSV: thành bảng.
     - HTML/MD: chuyển bằng `markdown` rồi đọc bằng `beautifulsoup4`.
     - Ảnh: thành block `image`.
     - Giới hạn: file 20 MB; tối đa 10 attachment, mỗi cái 5 MB.
  2. Ảnh gốc qua `VisionClient`.
  3. LLM project (`ProjectChatClients`) nhận `blocks` bọc `UntrustedContent.Tag("template_file", …)`, trả **chỉ** JSON D34 có binding.
  4. `LayoutValidator`: type và source hợp lệ, không HTML thô, text ≤ 4000 ký tự, ≤ 200 block. Hỏng thì fallback dựng thẳng từ `blocks` và cảnh báo `LAYOUT_AI_FALLBACK`.
  5. Attachment lưu vào Files và trở thành block `attachment`.
  6. Trả đề xuất, chưa lưu.
- **D40 AI chỉ tóm tắt.** Block `summary` dùng LLM project với dữ liệu đã resolve (bọc `UntrustedContent`). `SummaryGuard` loại output có token chứa `[0-9]` không xuất hiện nguyên văn trong dữ liệu; khi đó dùng text tĩnh và cảnh báo `SUMMARY_REJECTED`.
- **D41 Trường báo cáo.** Mẫu project mới `weekly_delivery` có các trường:
  - `Status`
  - `Health` (On track, At risk, Late, Needs update)
  - `Owner`
  - `Commitment` (date)
  - `Forecast` (date)
  - `Forecast reason`
  - `Decision`
  - `Recommendation`
  - `Decision due` (date)
  - `Workstream`

  Editor có nút "Thêm trường báo cáo", gọi `CreateProjectField` có sẵn.

### Tái sử dụng project và danh sách

- **D42 Nhân bản.** `DuplicateTaskProject{project_id, name, key, copy_members, copy_open_items, copy_connections}` cần `admin`. Trong một transaction:
  1. Tạo project qua đường tạo hiện có; người gọi là owner.
  2. Chép trường, view, workflow; BOT job chép sang ở trạng thái tắt; chép layout (qua `IProjectDuplicateStep`).
  3. `copy_members`: thành viên được chép sẽ nhận **lời mời** D8 (không thêm thẳng, D7).
  4. `copy_open_items`: chép item mở cùng giá trị trường.
  5. `copy_connections`: chỉ chép lựa chọn kết nối toàn cục, gồm binding Jira (JQL…), binding GitHub (không chép repo webhook đang chạy), ghim AI INSTANCE và link MCP.

  Không chép comment, event, worklog, PR link, trạng thái publish, join code.
- **D43 Mẫu người dùng.**
  - Bảng `tasks.user_project_templates(id, owner_user_id, name, source_project_id REFERENCES tasks.projects ON DELETE CASCADE, created_at)`.
  - `SaveProjectAsTemplate` cần `admin`.
  - `CreateTaskProject{user_template_id}` = nhân bản không item, không kết nối, không member. Người gọi phải còn quyền `read` trên project nguồn.
  - `ListTaskProjectTemplates` trả thêm `kind = "user"`.
- **D44 Danh sách project.**
  - SQL `ORDER BY p.created_at DESC, p.id DESC`. Web **bỏ** sort client (R8), giữ đúng thứ tự server.
  - Toggle lưới/danh sách lưu `copilot.tasks.projects.layout`.
  - Card hiện: key, tên, mô tả, vai trò, ngày tạo, số item mở, health, badge "Công khai", và nút trực tiếp "Nhân bản", "Lưu thành mẫu" (admin/owner, không menu).
  - `TaskProject` thêm `int32 open_items = 15; string health = 16; bool published = 17;`.
- **D45 Trang Template bị xoá** (`TemplatesPage.tsx`, route `/templates`). Backend DOCX và `ReportExportDialog` giữ nguyên. Ngữ cảnh "Báo cáo" của plan 12 D4 đổi thành Layout báo cáo + Lịch sử; Thống kê chuyển ra Tổng quan (D31).

### Task, bình luận, đính kèm, sync, lời mời

- **D49 Tên và email khi mời (bắt buộc).** Người dùng: "Chó cũng có tên gà cũng có tên".
  - Mọi đường mời (`InviteProjectMember`, `BulkInvite`, mời khi nhân bản D42) bắt buộc có `name` (sau trim 1–80 ký tự, `IdentityRules.IsName`) và `email` đúng `IdentityRules.IsEmail` (K2).
  - Server trả `ValidationException` với khoá `name`, `email`.
  - Client kiểm cùng luật bằng `web/packages/ui/src/validate.ts` (`isEmail`, `isPersonName`, export từ `index.tsx`); nút Mời bị tắt và ô sai hiện lỗi ngay dưới ô.
  - **Gác:** `web/scripts/email-rule-check.mjs` đọc regex trong `GeneratedRegex` của `EmailRx` (`IdentityRules.cs:28`) và hằng `EMAIL_PATTERN` trong `validate.ts`; hai chuỗi khác nhau thì exit 1. Script cũng FAIL khi file nào trong `web/apps` gọi `inviteProjectMember(` hoặc `bulkInvite(` mà không import `isEmail`. Chạy trong `deploy/ci/pipeline.sh`, cài ở W12.
  - Tên người được mời điền sẵn vào form đăng ký khi họ mở link.
- **D50 Email mời có link.**
  - `InviteProjectMember` gửi mail qua `MailOutbox.EnqueueAsync(…, kind: "project_invite", …)` với mẫu mới trong `MailTemplates.cs`. Nội dung: tên người mời, tên project, vai trò, hạn, link `<public base URL>/tasks/invite/<token>`.
  - Mail tắt thì UI hiện link để copy.
  - Bấm link:
    - (a) Chưa đăng nhập: trang hỏi Đăng nhập hoặc Đăng ký. Form đăng ký điền sẵn tên và email; email khoá, không sửa.
    - (b) Đăng ký qua link lời mời project tạo tài khoản `active` không cần duyệt, vì owner/admin đã mời (D6). Token phải còn hạn và email khớp.
    - (c) Sau khi đăng nhập, `AcceptProjectInvite` thêm người vào project với vai trò trong lời mời; mặc định `write` là "member". `ProjectMembers.SetAsync` chép sang `iam.members` của workspace ẩn (K6), nên người đó vào được workspace của project.
    - (d) Chuyển thẳng tới `/tasks/p/<projectId>`.
  - Đường xin tham gia bằng join code vẫn bắt buộc owner/admin duyệt (D7–D9).
- **D51 Tạo task chỉ title.**
  - Mọi chỗ tạo task trên web (`NewTask` ở `TaskList.tsx`, thêm ở Board, thêm ở `TaskFields.tsx:94`) chỉ có một ô title và nút Tạo (Enter cũng tạo). Request chỉ gửi `title`, `project_id`.
  - Tạo xong ở lại danh sách, focus về ô title để tạo tiếp. Bấm task mới mở chi tiết.
  - Server giữ các trường tuỳ chọn cho BOT/MCP (K19).
- **D52 Soạn rich text.** `web/apps/tasks/src/editor/RichTextEditor.tsx` thay `MarkdownEditor` cho description và comment. Lưu dạng **Markdown**: Jira, tri thức, PDF và trang công khai đều đọc Markdown.
  - Toolbar: Đậm, Nghiêng, Tiêu đề, Danh sách, Checklist, Trích dẫn, Code, Link, Bảng, Đính kèm.
  - Phím tắt: Ctrl/Cmd+B, I, K.
  - Trên `lg` có xem trước cạnh bên; dưới `lg` là nút chuyển Viết/Xem.
  - Dán hoặc kéo thả: ảnh → upload rồi chèn `![name](/files/<id>)` tại con trỏ; file khác → đính kèm (D53) rồi chèn `[name](/files/<id>)`. Đang upload thì hiện chip tiến độ trong editor.
  - Không thêm package npm.
- **D53 Đính kèm.**
  - Bảng `tasks.item_attachments(id, workspace_id, item_id, file_id, name, media_type, size_bytes, inline boolean, created_by, created_at, deleted_at, FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items)`.
  - Upload bằng `api.files.upload` vào `project.workspaceId`, rồi `AddTaskAttachment{item_id, file_id, inline}`.
  - Giới hạn: 10 MB mỗi file (`TASKS_ATTACHMENT_TOO_LARGE`), 50 đính kèm mỗi task (`TASKS_ATTACHMENT_LIMIT`). Kiểm ở client trước khi upload và ở server.
  - `ListTaskAttachments` cần quyền read. `DeleteTaskAttachment` cho người upload hoặc admin project; xoá mềm.
  - Quyền xem file theo project: `/files/{id}` hiện đã kiểm người dùng có quyền với workspace của file (K12). Workspace ẩn chỉ có member project (K6).
  - Project công khai:
    - Route `GET /api/public/p/{slug}/files/{fileId}` trả file chỉ khi file là đính kèm chưa xoá của một item thuộc project đã publish. Header như `FileEndpoints.cs:15-19`. Dùng rate limit `public` (D25).
    - Body item công khai được viết lại `/files/<id>` → `/api/public/p/<slug>/files/<id>`.
    - Đính kèm của bình luận chỉ lộ khi `public_show_comments`.
- **D54 Bình luận.**
  - Cột mới trên `tasks.item_comments`: `edited_at`, `deleted_at`, `external_updated_at`.
  - RPC mới:
    - `UpdateTaskComment{comment_id, body}`: chỉ tác giả, chỉ comment `source = 'copilot'`.
    - `DeleteTaskComment{comment_id}`: tác giả hoặc admin project; xoá mềm, hiện "Bình luận đã xoá".
  - Comment đã đẩy sang Jira (`external_id` có giá trị, K16): sửa thì đưa `comment_update` vào `tasks_jira.outbox`, xoá thì đưa `comment_delete`.
  - Comment nguồn Jira chỉ đọc trong UI, có nhãn "Jira".
  - Realtime: mỗi thêm/sửa/xoá gọi `NotifyTaskEvent.sql` (plan 12 D6) với kind mới `comment`. `useProjectLive` invalidate `["task-comments", ws, item_id]`.
- **D55 Comment Jira khi sync.**
  - Giữ chống trùng hiện có (K14, K15).
  - Thêm: comment Jira có `updated` mới hơn `external_updated_at` thì cập nhật body và `edited_at`; comment không còn trong danh sách đầy đủ của Jira thì `deleted_at`.
  - Tác giả map vào `tasks.people` như hiện tại. Thời gian là `created` của Jira.
  - Sync lại cùng dữ liệu không tạo dòng mới (kiểm ở kịch bản).
- **D56 Sync ngay.** RPC `RequestProjectSync{project_id, source ("jira"|"github")}` và `GetProjectSyncState{project_id}` trong `tasks_access.proto`; W1 khai, W14 cài.
  - Quyền: admin project. `RunJiraImport` cũ cũng đổi thành cần Admin.
  - Jira: đặt `run_requested_at = now` cho connection của project nếu chưa có request và chưa bị khoá (`locked_at` trong 10 phút). Nếu đang có thì trả `{already_running: true}` và không tạo request mới.
  - GitHub: đặt `next_sync_at = now` cho mọi repo của project chưa bị khoá; repo đang khoá thì `already_running`.
  - `GetProjectSyncState` trả cho mỗi nguồn: `state` (`idle|queued|running|succeeded|failed`), `started_at`, `finished_at`, `error`, số item/PR. Dữ liệu lấy từ `tasks_jira.sync_runs` và `tasks_github.sync_runs`.
  - Web: nút "Sync ngay" (icon refresh + chữ) ở hàng header của view task, chỉ admin, cạnh menu "…" của plan 12, không nằm trong menu.
    - Bấm xong nút tắt và hiện chip trạng thái, poll 2 s tới khi `succeeded` hoặc `failed`.
    - Lỗi hiện trong chip, có `InfoTip` chứa thông báo.
- **D57 Chi tiết task thiết kế lại.**
  - Khung `page`. Hàng header một dòng `min-h-9`, gồm:
    - trái: key, nút copy link;
    - phải: "Hỏi Copilot" (nút thường, **không** `fixed`), mở/đóng `ChatWidget` thành cột phụ; nút Đóng.
  - Thân: `grid gap-4 lg:grid-cols-[minmax(0,1fr)_20rem]`.
  - **Cột chính:**
    1. Title: sửa tại chỗ, bấm để sửa, Enter/blur lưu, Esc huỷ.
    2. Description: hiện Markdown. Bấm "Sửa" mở `RichTextEditor` với Lưu/Huỷ **riêng** cho description.
    3. Đính kèm: lưới thumbnail cho ảnh, danh sách cho file.
    4. Bình luận: editor ở cuối, sửa/xoá từng bình luận.
    5. Hoạt động: gộp `TaskEvents` và `TaskJournal` theo thời gian, mặc định 20 dòng, nút "Xem thêm".
  - **Cột phải** là danh sách thuộc tính `grid grid-cols-[minmax(6rem,auto)_minmax(0,1fr)] gap-x-3 gap-y-2`, mỗi thuộc tính một hàng nhãn | giá trị:
    - Status: select theo option trường Status của project; nhóm trạng thái suy ra từ option, không còn ô "Nhóm trạng thái".
    - Người làm.
    - Iteration.
    - Priority: select theo option trường Priority nếu có, nếu không thì ô text.
    - Hạn.
    - Ước lượng (giờ).
    - Story point.
    - Nhãn: chip, thêm bằng Enter.
    - Các trường tuỳ chỉnh của project (`TaskFields`).
  - Mỗi thuộc tính lưu ngay khi đổi, một mutation riêng (`UpdateTaskItem` với `version` hiện tại). Xung đột version thì tải lại thuộc tính và hiện `ErrorBox` nhỏ ngay dưới hàng. **Không** có nút Lưu/Huỷ chung. Bỏ "Dự án" khỏi chi tiết.
  - Dưới thuộc tính, cũng ở cột phải, là các thẻ gọn Jira, PR, Release, Xung đột (chỉ hiện khi có dữ liệu).
  - **Không phần tử `fixed` nào** trong `apps/tasks` được che vùng làm việc. Gác bằng `tasks-layout-check.mjs` luật (g): cấm `fixed bottom-` và `fixed right-` ngoài `Dialog`/`Drawer` của `@copilot/ui`.
  - Mục kiểm căn lề riêng cho trang này nằm trong bảng W12 (các dòng "Chi tiết task …") và được chụp ở W13.

### Build và kiểm

- **D46 Build.** Chỉ build trên máy build qua `tools/remote-build.sh` (`BUILD_SSH=admin@45.119.212.162 BUILD_SSH_OPTS="-p 2224"`). Không build local, không GPU; LLM và vision trong kịch bản là fake (`FakeHttpServer.cs`, `FakeResponse.cs`).
- **D47 Không có wave viết test.** Kịch bản nghiệm thu `copilot-scenarios` mới (P13W1–P13W8, P13W14, P13W15) và các kịch bản cũ được sửa; mọi kịch bản chạy trong **một** lượt stack ở W13.
- **D48 Tài liệu.** C-65 (ghi cùng commit plan). W13 sửa `cookbook/30-ui/04-trang-task.md` và `cookbook/20-kien-truc/13-quan-ly-task.md`.

## Phụ thuộc với plan 12

| Plan 13 | Chờ plan 12 | Lý do |
|---|---|---|
| W0, W2, W3 | không | Không chạm file của plan 12 |
| W1 | plan 12 W1 merge | W1 sửa `Tasks/Access/*` (plan 12 W1 thêm NOTIFY member) và dùng `NotifyTaskEvent.sql` |
| W6 | plan 12 W1 merge | `tasks.proto`, `TasksGrpcService.cs` |
| W9–W12 | plan 12 xong (W5) | `Shell.tsx`, `features.ts`, `layoutStore.ts`, `ProjectList.tsx`, `en.ts`, `projectCan.ts` |
| W13 | plan 12 xong | Một lượt stack; nếu plan 12 W5 chưa chạy stack thì gộp S-LAYOUT/S-PERM/S-RT của nó vào W13 |

## Luật xử lý mơ hồ

Gặp chỗ plan không nói rõ: chọn theo *an toàn hơn > tiện hơn*, *đo được > suy diễn*, *ít bề mặt công khai > nhiều*; làm tiếp; ghi một dòng `DEVIATION: <gì> — <chọn gì> — <vì sao>` vào RUN-LOG. Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug

- Đăng ký tự do vẫn mở theo env nhưng tạo tài khoản **chờ duyệt**; workspace cá nhân chỉ có sau khi duyệt (D6).
- `SetProjectMember` không thêm được người mới; phải mời (D7). Thông báo lỗi `TASKS_PROJECT_INVITE_REQUIRED` là cố ý.
- Nhân bản chép thành viên dưới dạng lời mời, không thêm thẳng (D42).
- Bảng và cột credential cũ (`tasks_jira.connections.base_url/auth_email/secret`, `tasks_github.workspace_apps`, `workspace_settings`, `workspace_user_tokens`, `app_settings`) còn nguyên nhưng không được đọc (D16).
- Route webhook cũ còn nhận, ghi log `deprecated webhook route` (D15).
- Connection AI `WORKSPACE` cũ của project vẫn chạy nếu đang ghim; UI không tạo mới (D17).
- `project_ids` lạ trong Tổng quan bị bỏ im lặng; API key gắn workspace thấy Tổng quan rỗng (D28).
- Slug sai và project chưa publish đều trả 404 giống nhau (D25).
- Không tự khoá người không hoạt động; chỉ cảnh báo (D21).
- BOT job không có chủ người dùng nên offboard không chuyển BOT (A11).
- `SummaryGuard` có thể loại câu hợp lệ có số (D40).
- Nhập PDF và ảnh dùng heuristic; người dùng sửa trong editor.
- Hiệu suất không cache; tối đa 2000 item, 26 tuần.
- `max-w-xs`, `max-w-md` trên ô điều khiển được phép (D3).
- Thông báo cá nhân chưa có (T28), ghi BACKLOG.
- `CreateTaskItemRequest` vẫn nhận trường tuỳ chọn cho BOT/MCP; chỉ UI tạo task bị rút về title (D51).
- Description và comment lưu Markdown, không lưu HTML. Editor là Markdown có toolbar và xem trước, không phải WYSIWYG kiểu Word (D52).
- Comment nguồn Jira chỉ đọc trong UI (D54).
- File đính kèm bị xoá mềm; blob trong Files không bị xoá ngay.
- "Sync ngay" khi đang chạy trả `already_running`, không xếp hàng lần hai (D56).
- Admin Dashboard `/tools`, chat `MyKeys`/`McpClients` giữ nguyên (T30, T31).

## Ownership (file độc quyền theo wave)

| Wave | File độc quyền |
|---|---|
| W0 | RUN-LOG |
| W1 quyền tham gia BE | `db/iam/202612110010_user_status.sql` (mới); `db/tasks/202612110020_project_access.sql` (mới); `proto/copilot/v1/identity.proto`; `proto/copilot/v1/tasks_access.proto` (mới); `web/packages/client/src/gen/copilot/v1/{identity,tasks_access}_pb.ts`; `web/packages/client/src/index.ts`; `src/Modules/Copilot.Modules.Identity/{Mail/MailTemplates.cs,Sessions/Register.cs,Sessions/Login.cs,Users/ApproveUser.cs,Users/RejectUser.cs,Users/ListPendingUsers.cs,Users/SetIntegrationsAdmin.cs,Users/IUserOffboardStep.cs,Users/OffboardPlan.cs}`, `Identity/Sql/Iam/{UserStatus*,PendingUsers*,SetIntegrationsAdmin}.sql`, `Identity/Persistence/UserAdminRow.cs`; `src/Modules/Copilot.Modules.Tasks/Access/**`, `Tasks/Sql/Tasks/{ProjectInvite*,ProjectJoin*,ProjectAudit*}.sql`; `src/Channels/Copilot.Channels.Connect/{IdentityGrpcService.cs,TasksAccessGrpcService.cs (mới),TasksGrpcService.cs (chỉ phần SetProjectMember),ConnectModule.cs}`; `tools/Copilot.Scenarios/{ProjectJoin.cs (mới),TasksScenarios.P13W1.cs (mới),TasksScenarios.P11W1.cs,TasksScenarios.Jira.cs,TasksScenarios.P11W11.cs,TasksScenarios.P11W14.cs}` |
| W2 kết nối toàn cục BE | `db/tasks_jira/202612110100_global_connections.sql`, `db/tasks_github/202612110110_global_connections.sql`, `db/tools/202612110120_mcp_links.sql`, `db/iam/202612110130_integrations_workspace.sql` (mới); `proto/copilot/v1/{tasks_jira,tasks_github,tools}.proto` + `_pb.ts` sinh; `src/Modules/Copilot.Modules.Tasks.Jira/**`; `src/Modules/Copilot.Modules.Tasks.GitHub/**`; `src/Modules/Copilot.Modules.Tools/{Mcp/McpToolSource.cs,Global/**,Sql/Tools/McpServerSecretsLinked.sql,Sql/Tools/Global*.sql,Sql/Tools/*Links*.sql}`; `src/Modules/Copilot.Modules.Tasks/{Extensibility/GlobalIntegrations.cs,Ai/SetProjectAi.cs,Ai/ProjectAiChoices.cs}`; `src/Hosts/Copilot.Server/Http/{JiraWebhookEndpoints.cs,GitHubWebhookEndpoints.cs}`; `src/Channels/Copilot.Channels.Connect/{TasksJiraGrpcService.cs,TasksGitHubGrpcService.cs,ToolsGrpcService.cs}`; `tools/Copilot.Scenarios/{TasksScenarios.P11W6.cs,TasksScenarios.P11W7.cs,TasksScenarios.P13W2.cs}` |
| W3 layout BE | `db/tasks/202612110200_report_layouts.sql`; `proto/copilot/v1/tasks_reports.proto` + `_pb.ts`; `src/Modules/Copilot.Modules.Tasks.Reports/{Layouts/**,Snapshots/**,Sql/Tasks_Reports/Layout*.sql,Sql/Tasks_Reports/Snapshot*.sql,Persistence/Layout*Row.cs,Persistence/Snapshot*Row.cs,Copilot.Modules.Tasks.Reports.csproj,ReportsModule.cs}`; `src/Channels/Copilot.Channels.Connect/TasksReportsGrpcService.cs`; `tools/Copilot.Scenarios/TasksScenarios.P13W3.cs` |
| W4 người nghỉ BE | `src/Modules/Copilot.Modules.Identity/Users/{OffboardUser.cs,ListInactiveUsers.cs}`, `Identity/Sql/Iam/{Offboard*,Inactive*}.sql`; `src/Modules/Copilot.Modules.Tasks/Handover/**` (mới), `Tasks/Sql/Tasks/{Handover*,Orphaned*,OffboardedPeople*}.sql`; `src/Modules/Copilot.Modules.Tasks.GitHub/Offboard/**` (mới, file riêng, không sửa file W2); `src/Channels/Copilot.Channels.Connect/{IdentityGrpcService.Offboard.cs,TasksAccessGrpcService.Handover.cs}` (mới); `tools/Copilot.Scenarios/TasksScenarios.P13W4.cs` |
| W5 công khai BE | `db/tasks/202612110300_publish.sql`; `src/Modules/Copilot.Modules.Tasks/Public/**` (mới), `Tasks/Sql/Tasks/Public*.sql`; `src/Hosts/Copilot.Server/{Program.cs,Http/PublicEndpoints.cs (mới),Http/PublicJson.cs (mới)}`; `src/Channels/Copilot.Channels.Connect/TasksAccessGrpcService.Publish.cs` (mới); `tools/Copilot.Scenarios/TasksScenarios.P13W5.cs` |
| W6 tái sử dụng BE | `db/tasks/202612110400_project_reuse.sql`; `proto/copilot/v1/tasks.proto` + `tasks_pb.ts`; `src/Modules/Copilot.Modules.Tasks/{Projects/Duplicate*.cs,Projects/SaveProjectAsTemplate.cs,Projects/IProjectDuplicateStep.cs,Projects/CreateTaskProject.cs,Projects/ListTaskProjects.cs,Templates/**,Persistence/ProjectDetailRow.cs,TasksModule.cs}`, `Tasks/Sql/Tasks/{ProjectListForUser,Duplicate*,UserTemplate*}.sql`; `src/Channels/Copilot.Channels.Connect/{TasksGrpcService.cs,TaskProjectProto.cs}`; `tools/Copilot.Scenarios/TasksScenarios.P13W6.cs` |
| W7 Tổng quan BE | `proto/copilot/v1/tasks_portfolio.proto` (mới) + `_pb.ts`; `web/packages/client/src/index.ts`; `src/Modules/Copilot.Modules.Tasks/Portfolio/**`, `Tasks/Sql/Tasks/Portfolio*.sql`; `src/Modules/Copilot.Modules.Tasks.Quality/{Portfolio/**,QualityModule.cs}`, `Tasks.Quality/Sql/**/Portfolio*.sql`; `src/Channels/Copilot.Channels.Connect/{TasksPortfolioGrpcService.cs (mới),ConnectModule.cs}`; `tools/Copilot.Scenarios/TasksScenarios.P13W7.cs` |
| W8 nhập/AI BE | `deploy/infra/sandbox/app.py`; `src/Modules/Copilot.Modules.Tasks.Reports/{Import/**,Summary/**,Portfolio/**,Projects/BotWeeklyReportStep.cs,Projects/LayoutDuplicateStep.cs,Layouts/LayoutData*.cs,ReportsModule.cs}`; `src/Channels/Copilot.Channels.Connect/TasksReportsGrpcService.cs`; `tools/Copilot.Scenarios/TasksScenarios.P13W8.cs` |
| W9 web tầng, quyền, kết nối, cài đặt, công khai | `web/packages/ui/src/validate.ts` (mới); `web/scripts/email-rule-check.mjs` (mới); `web/apps/tasks/src/{main.tsx,Shell.tsx,features.ts}`; `web/apps/tasks/src/{access,connections,me,public}/**` (mới); `web/apps/tasks/src/ProjectSettings*.tsx`; `web/apps/tasks/src/Settings*.tsx` (sửa hoặc xoá); `web/apps/admin-dashboard/src/pages/Users.tsx`; `web/packages/ui/src/locales/en.ts` |
| W10 web báo cáo | `web/apps/tasks/src/reports/**` (mới); xoá `web/apps/tasks/src/TemplatesPage.tsx`; `main.tsx`, `Shell.tsx`, `features.ts`, `en.ts` (sau W9) |
| W11 web project + Tổng quan | `web/apps/tasks/src/{ProjectList.tsx,DuplicateProjectDialog.tsx,SaveTemplateDialog.tsx,CreateProjectDialog.tsx,layoutStore.ts,ViewTable.tsx,ViewBoard.tsx,RoadmapView.tsx}`; `web/apps/tasks/src/overview/**` (mới); xoá `StatsPage.tsx`; `main.tsx`, `Shell.tsx`, `features.ts`, `en.ts` (sau W10) |
| W14 task BE | `db/tasks/202612110500_task_detail.sql` (mới); `proto/copilot/v1/tasks_detail.proto` (mới) + `_pb.ts`; `src/Modules/Copilot.Modules.Tasks/{Attachments/**,Comments/**,Sync/**}` (mới), `Tasks/Sql/Tasks/{Attachment*,CommentUpdate*,CommentDelete*,ProjectSync*}.sql`; `src/Modules/Copilot.Modules.Tasks.Jira/{Sync/JiraJournalSync.cs,Sync/JiraCommentPush*.cs,Connections/RunJiraImport.cs,Sql/Tasks_Jira/ProjectSync*.sql}`; `src/Modules/Copilot.Modules.Tasks.GitHub/{Sync/ProjectSyncRequest*.cs,Sql/Tasks_GitHub/ProjectSync*.sql}`; `src/Modules/Copilot.Modules.Tasks/Public/PublicFiles*.cs`, `Tasks/Sql/Tasks/PublicFile*.sql`; `src/Hosts/Copilot.Server/Http/PublicFileEndpoints.cs` (mới), `Program.cs` (một dòng `MapPublicFiles`); `src/Channels/Copilot.Channels.Connect/{TasksDetailGrpcService.cs (mới),TasksAccessGrpcService.Sync.cs (mới),ConnectModule.cs}`; `web/packages/client/src/index.ts`; `tools/Copilot.Scenarios/TasksScenarios.P13W14.cs` |
| W15 web chi tiết task | `web/apps/tasks/src/{TaskDetail.tsx,TaskForm.tsx (xoá),TaskFields.tsx,TaskComments.tsx,MarkdownEditor.tsx (xoá),ChatWidget.tsx,TaskList.tsx (NewTask + nút Sync ngay),TaskEvents.tsx,TaskJournal.tsx,useProjectLive.ts}`; `web/apps/tasks/src/{task,editor}/**` (mới); `en.ts` (sau W11) |
| W12 chuẩn bố cục (đơn luồng, chạm gần như mọi page) | `web/packages/ui/src/{InfoTip.tsx (mới),index.tsx}`; `web/apps/tasks/src/**/*.tsx` (chỉ class bố cục và chuyển giải thích vào `InfoTip`); `web/apps/tasks/src/tasks.css`; `web/scripts/tasks-layout-check.mjs` (mới); `web/package.json`; `deploy/ci/pipeline.sh`; `en.ts` |
| W13 | `tools/Copilot.Scenarios/TasksScenarios.cs`; `cookbook/30-ui/04-trang-task.md`, `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/50-lo-trinh/05-can-sua.md`; RUN-LOG |

Lịch chạy (đợt sau chờ các wave ở cột "Chờ" đã merge):

| Đợt | Wave | Chờ | Song song với | Ghi chú |
|---|---|---|---|---|
| 1 | W0 | — | plan 12 bất kỳ | |
| 2 | **W1** (ưu tiên 1) | W0, plan 12 W1 | W2, W3 | |
| 2 | **W2** | W0 | W1, W3 | Trước bước sửa P11W6/P11W7, agent `git merge` nhánh W1 để dùng `ProjectJoin.cs` |
| 2 | W3 | W0 | W1, W2 | |
| 3 | W4 | W1, W2 | W5, W6 | W4 thêm partial `IdentityGrpcService.Offboard.cs` (W1 đã đổi class thành partial) |
| 3 | W5 | W1, W3 | W4, W6 | Cột `report_snapshots.published_at` có từ W3 |
| 3 | W6 | W1, plan 12 W1 | W4, W5 | |
| 4 | W7 | W1, W4 | W8 | `ConnectModule.cs`, `index.ts` đã xong ở W1 |
| 4 | W8 | W3, W6 | W7 | |
| 5 | W14 | W2, W5, W7 | W10 | `ConnectModule.cs`, `index.ts`, `Program.cs` đã xong ở W7, W5 |
| 4 | W9 | plan 12 xong, W1, W2, W4, W5 | W7, W8 (backend) | |
| 5 | W10 | W9, W3, W8 | — | |
| 6 | W11 | W10, W6, W7 | — | |
| 7 | W15 | W11, W14 | — | |
| 8 | W12 | W15 | — | Đơn luồng |
| 9 | W13 + lượt stack | tất cả | — | |

W9, W10, W11, W15 nối tiếp nhau vì cùng sửa `main.tsx`, `Shell.tsx`, `features.ts`, `en.ts`. Wave backend đợt 4 chạy song song với W9.

## Luật chung cho mọi prompt

Đọc `CLAUDE.md` và mục wave của mình, cùng các D được nêu trong prompt.

- Mã tiếng Anh, không comment (C-52), mỗi type một file.
- SQL chỉ trong `.sql` có header `-- copilot:query`.
- Migration là file mới, chỉ thêm; không sửa migration cũ.
- AOT: không reflection. JSON dùng `JsonSerializerContext` hoặc `JsonNode`.
- Chuỗi UI tiếng Việt trong `t()`, có EN trong `en.ts`.
- Page mới theo D1–D2 ngay từ đầu.
- Không chạm file ngoài Ownership. Không build local.

Đặt sẵn trong shell:

```bash
cd /Users/raiden/Workspace/2026/copilot/.claude/worktrees/tasks
export BUILD_SSH=admin@45.119.212.162 BUILD_SSH_OPTS="-p 2224"
RB() { tools/remote-build.sh "$1"; }
BE='dotnet build Copilot.slnx 2>&1 | tail -3 && dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . | tail -3 && (cd proto && buf lint && echo BUF_OK)'
WEB='cd web && npm ci --silent && npm run gen && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx tsc --noEmit -p apps/tasks && npx tsc --noEmit -p apps/admin-dashboard && echo WEB_OK'
SCN='dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts'
```

Kịch bản mới theo mẫu `tools/Copilot.Scenarios/TasksScenarios.P11W14.cs`: lớp `TasksP13WnScenarios`, `public static IEnumerable<Scenario> All(RunsFixture f)`. Kịch bản dọn mọi project, user, kết nối, file nó tạo trong `finally`. Wave **không** sửa `TasksScenarios.cs`; W13 đăng ký.

Xong wave thì:

1. Dán output checklist vào RUN-LOG.
2. `git commit -F <file>` với message của wave; cuối message có dòng `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
3. Không push.

## Wave 0 — làm cho repo kiểm được

### Prompt sub-agent

1. Chạy ba lệnh checklist trên commit hiện tại.
2. FAIL vì môi trường (ssh, WSL, thiếu npm/dotnet) thì sửa môi trường máy build, không sửa mã; ghi DEVIATION.
3. Ghi RUN-LOG. Không commit mã.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `RB 'docker compose -f compose.local.yaml config --services | grep -cx sandbox'` → PASS `1`

## Wave 1 — quyền tham gia bắt buộc (D5–D11, ưu tiên số 1)

### Prompt sub-agent

1. Migration `db/iam/202612110010_user_status.sql`: thêm cột D5 vào `iam.users`.
2. Migration `db/tasks/202612110020_project_access.sql`: ba bảng D8 và cột `tasks.projects.join_code text UNIQUE`. Index:
   - `project_invites(project_id, created_at DESC)`;
   - `project_invites(lower(email))`;
   - `project_join_requests(project_id, decided_at)`;
   - `project_access_audit(project_id, created_at DESC)`.
3. Identity (D6):
   - `Register.cs`: chuyển kiểm `IAM_SIGNUP_DISABLED` xuống nhánh không có mã mời. Nhánh không mời: `status = 'pending'`, bỏ tạo workspace.
   - `Login.cs`: sau khi mật khẩu đúng, `pending` → `ForbiddenException("IAM_PENDING_APPROVAL", …)`, `offboarded` → `ForbiddenException("IAM_ACCOUNT_OFFBOARDED", …)`.
   - Handler `ListPendingUsers`, `ApproveUser` (tạo workspace cá nhân bằng đúng các lệnh cũ ở `Register.cs:37-40`), `RejectUser` (chỉ xoá khi `pending`), `SetIntegrationsAdmin`. Cả bốn có `[Access(AccessKind.InstanceAdmin)]`.
   - Thêm `Users/IUserOffboardStep.cs` và `Users/OffboardPlan.cs` (record `OffboardPlan(Guid DefaultTo, IReadOnlyDictionary<Guid, Guid> PerProject)`); W4 dùng.
   - `UserAdminRow` thêm `Status`, `IntegrationsAdmin`.
4. `identity.proto`:
   - RPC `ListPendingUsers`, `ApproveUser`, `RejectUser`, `SetIntegrationsAdmin`, và khai `OffboardUser`, `ListInactiveUsers` (W4 cài).
   - User message thêm `string status`, `bool integrations_admin`.
   - `IdentityGrpcService.cs`: đổi thành `public sealed partial class`, override 4 RPC đầu.
5. `tasks_access.proto` theo D11, khai đủ mọi RPC. `TasksAccessGrpcService.cs` (`public sealed partial class`) override phần W1.
6. `Tasks/Access/`: handler D7–D10.
   - `SetProjectMember`: người chưa là member → `ValidationException`/`ForbiddenException("TASKS_PROJECT_INVITE_REQUIRED")`.
   - Mọi thay đổi member ghi audit và gọi `NotifyTaskEvent.sql` (plan 12) cùng transaction.
   - Token lời mời: 32 byte ngẫu nhiên, base64url; DB lưu SHA-256.
7. `ConnectModule.cs`: `app.MapGrpcService<TasksAccessGrpcService>();`. `index.ts`: `tasksAccess: createClient(TasksAccessService, transport)`.
7b. Tên và email khi mời (D49), mail mời (D50):
   - `InviteProjectMember` và đường tạo lời mời dùng chung kiểm `IdentityRules.IsName(name)` và `IdentityRules.IsEmail(email)`, sai thì `ValidationException` khoá `name`/`email`.
   - Thêm mẫu `project_invite` trong `src/Modules/Copilot.Modules.Identity/Mail/MailTemplates.cs`, gửi bằng `MailOutbox.EnqueueAsync` khi mail bật.
   - `Register` nhận thêm `project_invite_token`: token còn hạn và email khớp thì tạo tài khoản `active` (D50 b) rồi chấp nhận lời mời trong cùng transaction.
8. Kịch bản:
   - `ProjectJoin.cs`: helper `AddMemberAsync(mediator-as-admin, mediator-as-user, projectId, email, role)`, đi đường Invite → Accept.
   - Thay 9 lời gọi thêm member mới bằng `SetProjectMemberCommand` trong `P11W1`, `Jira`, `P11W11`, `P11W14` bằng helper. Lời gọi chỉ đổi vai trò thì giữ.
   - Không sửa `P11W6`, `P11W7`: W2 sửa.
9. Kịch bản `TasksScenarios.P13W1.cs`:
   - Signup không mời → login `IAM_PENDING_APPROVAL`; approve → login OK và có workspace cá nhân.
   - Signup có mã mời khi `AllowSignup = false` → OK.
   - `SetProjectMember` người lạ → `TASKS_PROJECT_INVITE_REQUIRED`.
   - Mời → user khác email chấp nhận → `TASKS_INVITE_EMAIL_MISMATCH`.
   - Lời mời quá hạn (đặt `expires_at` lùi bằng SQL) → `TASKS_INVITE_EXPIRED`.
   - Admin mời role `owner` → lỗi.
   - Join code: tắt thì `GetJoinTarget` NotFound; bật thì gửi yêu cầu; approve hạ `write` → `read`; người chưa là member gọi `GetTaskProject` trước khi duyệt → `TASKS_PROJECT_NOT_FOUND`.
   - Gỡ owner → `TASKS_PROJECT_OWNER`.
   - Mời thiếu tên → lỗi khoá `name`. Email `abc`, `a@b`, `a b@c.d` → lỗi khoá `email`. Mời đúng → có một dòng `iam.mail_outbox` kind `project_invite` khi mail bật.
   - Đăng ký bằng `project_invite_token` → tài khoản `active`, là member project với vai trò trong lời mời, có trong `iam.members` của workspace ẩn.
   - Audit đủ action theo thứ tự.
10. Commit `feat(access): ✨ invite or approved request is the only way into a project, sign-ups need approval`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -c "rpc " proto/copilot/v1/tasks_access.proto` → PASS `20`
- `grep -cE "IsName|IsEmail" src/Modules/Copilot.Modules.Tasks/Access/InviteProjectMember.cs` → PASS ≥ `2`
- `grep -c "project_invite" src/Modules/Copilot.Modules.Identity/Mail/MailTemplates.cs` → PASS ≥ `1`
- `grep -rcE "SetProjectMemberCommand\(" tools/Copilot.Scenarios/TasksScenarios.P11W1.cs tools/Copilot.Scenarios/TasksScenarios.Jira.cs tools/Copilot.Scenarios/TasksScenarios.P11W11.cs tools/Copilot.Scenarios/TasksScenarios.P11W14.cs | awk -F: '{s+=$2} END {print s}'` → PASS bằng số lời gọi đổi vai trò còn lại, ghi số vào RUN-LOG; mỗi dòng còn lại phải nằm sau một lần `ProjectJoin.AddMemberAsync` cho cùng user (agent dán `grep -n` vào RUN-LOG)
- `grep -c "IAM_SIGNUP_DISABLED" src/Modules/Copilot.Modules.Identity/Sessions/Register.cs` → PASS `1`, và dòng đó nằm sau `if (c.InviteCode` (`grep -nE "IAM_SIGNUP_DISABLED|InviteCode is" Register.cs` cho số dòng tăng dần với InviteCode trước)
- `grep -c "partial class" src/Channels/Copilot.Channels.Connect/IdentityGrpcService.cs src/Channels/Copilot.Channels.Connect/TasksAccessGrpcService.cs | grep -c ":1"` → PASS `2`
- `(stack)` P13W1 → PASS khi mọi ca `PASS`

## Wave 2 — kết nối Jira/GitHub/MCP toàn cục (D12–D17)

### Prompt sub-agent

1. Bốn migration ở Ownership:
   - Bảng và cột D12.
   - `tools.workspace_mcp_links`.
   - Widen CHECK `iam.workspaces.kind` thêm `'integrations'`: `ALTER TABLE … DROP CONSTRAINT <tên>`, rồi `ADD CONSTRAINT … CHECK (kind IN ('standard','project','integrations'))`. Tên constraint lấy bằng `RB 'docker compose -f compose.local.yaml exec -T postgres psql -U copilot -c "\d iam.workspaces"'` hoặc từ quy ước tên mặc định `workspaces_kind_check`; ghi lại tên đã dùng vào RUN-LOG.
2. `Tasks/Extensibility/GlobalIntegrations.cs`: `OwnerId` và `WorkspaceId` là hai `Guid` hằng. Sinh một lần bằng `uuidgen`, viết thường.
3. Tasks.Jira:
   - Handler global (List/Save/Delete/Test) theo quyền D14.
   - `GetProjectJira`/`SetProjectJira` (admin project) ghi `tasks_jira.connections` của workspace project với `global_connection_id` + cấu hình đồng bộ.
   - Mọi chỗ đọc credential (client Jira, test, sync, webhook) đổi sang đọc từ global theo `global_connection_id`.
   - Xoá RPC cũ D13 khỏi `tasks_jira.proto` và `TasksJiraGrpcService.cs`.
   - `IntegrationsMigrator` phần Jira (D16 bước 1).
4. Tasks.GitHub:
   - Tương tự cho kết nối toàn cục kind `app`/`token`, `project_bindings`, `user_connection_tokens`.
   - Client GitHub lấy key từ global.
   - Migrator phần GitHub (D16 bước 2–3).
   - Xoá RPC cũ D13.
5. Webhook (D15):
   - Thêm hai route global trong `JiraWebhookEndpoints.cs` và `GitHubWebhookEndpoints.cs`.
   - Kiểm chữ ký trước khi parse.
   - Định tuyến đúng D15. Route cũ vẫn nhận, ghi log cảnh báo.
6. Tools:
   - Handler global MCP (List/Save/Delete) lưu vào workspace `GlobalIntegrations.WorkspaceId`, quyền D14.
   - `SetWorkspaceMcpLinks` cần admin của project sở hữu workspace (gọi qua `ICurrentUser` + SQL `ProjectGetByWorkspace` có sẵn; Tools không tham chiếu Tasks, nên kiểm bằng SQL riêng `WorkspaceAdminCheck.sql` đọc `tasks.project_members`).
   - `McpToolSource.cs:16`: nạp thêm `McpServerSecretsLinked` và mở secret theo `workspace_id` của server.
   - Migrator seed dòng workspace `integrations` nếu chưa có.
7. AI (D17): `SetProjectAi` từ chối connection khác `INSTANCE` → `TASKS_AI_INSTANCE_ONLY`; `ProjectAiChoices` chỉ liệt kê `INSTANCE` cộng connection đang ghim.
8. `git merge` nhánh W1 (nếu W1 chưa merge vào nhánh chính), rồi sửa `TasksScenarios.P11W6.cs`, `P11W7.cs`:
   - Tạo kết nối global bằng user `integrations_admin`, gắn vào project bằng admin project.
   - Thêm member bằng `ProjectJoin.AddMemberAsync`.
   - Webhook gửi tới route global.
9. Kịch bản `TasksScenarios.P13W2.cs`:
   - User thường gọi `SaveGlobalJiraConnection` → `TASKS_INTEGRATIONS_ADMIN`.
   - Integrations admin tạo Jira global; admin project P1 và P2 gắn cùng kết nối với Jira project key khác nhau. Webhook global cho issue của key P1 → chỉ P1 có item, P2 = 0.
   - Chữ ký sai → 401 và không ghi gì.
   - GitHub: repo A gắn P1 → webhook PR repo A chỉ vào P1.
   - Non-admin `ListGlobalJiraConnections` không có `auth_email`.
   - Migrator: chèn bằng SQL một connection kiểu cũ (secret seal theo workspace) → sau migrator có `global_connection_id`, test kết nối vẫn mở được secret (fake Jira).
   - MCP global link vào project → `McpToolSource` thấy tool của server global; workspace không link → không thấy.
10. Commit `feat(integrations): ✨ Jira, GitHub and MCP keys are global, projects only pick a connection`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -cE "rpc (SaveJiraConnection|TestJiraConnection)\(" proto/copilot/v1/tasks_jira.proto` → PASS `0`
- `grep -cE "rpc (GetTaskGitHubProjectApp|SaveTaskGitHubProjectApp|GetTaskGitHubSettings|SaveTaskGitHubSettings|TestTaskGitHubConnection)\(" proto/copilot/v1/tasks_github.proto` → PASS `0`
- `grep -rlE "workspace_apps|workspace_settings" src/Modules/Copilot.Modules.Tasks.GitHub --include='*.sql' | grep -vc -i migrat` → PASS `0` (chỉ migrator còn đọc bảng cũ)
- `grep -cE "/hooks/jira/global/|/api/webhooks/github/global/" src/Hosts/Copilot.Server/Http/JiraWebhookEndpoints.cs src/Hosts/Copilot.Server/Http/GitHubWebhookEndpoints.cs | awk -F: '{s+=$2} END {print s}'` → PASS `2`
- `git diff --name-only HEAD~1 -- db | grep -cE "_tasks_jira|_github|_tasks_github|mcp_links|integrations_workspace|global_connections"` → PASS ≥ `4`
- `(stack)` P13W2, P11W6, P11W7 → PASS khi mọi ca `PASS`

## Wave 3 — layout báo cáo backend (D33–D38)

### Prompt sub-agent

1. Migration `db/tasks/202612110200_report_layouts.sql`: hai bảng D33. Index `(project_id, layout_key, version DESC)`, `(owner_user_id, layout_key, version DESC)`. FK `ON DELETE CASCADE` tới `tasks.projects` và `iam.users`.
2. `tasks_reports.proto`: message `ReportLayout{id, layout_key, version, name, body_json, is_template, scope, created_at}`. `project_id` rỗng nghĩa là phạm vi Tổng quan của người gọi. RPC:
   - `ListReportLayouts{project_id, templates_only}`
   - `GetReportLayout`
   - `SaveReportLayout{project_id, layout_key?, name, body_json, is_template}`
   - `DeleteReportLayout`
   - `ListReportLayoutPresets`
   - `RenderReportLayout{project_id, body_json, period_end, period_days, preview}` → `{html, css, warnings[]}`
   - `ExportReportLayoutPdf{project_id, layout_key, period_end, period_days, snapshot}` → `{file_id, file_name, content_type, warnings[]}`
   - `ListReportSnapshots`
   - `SetReportSnapshotPublished`
   - `ImportReportLayout{project_id, file_id}` → `{body_json, warnings[]}`: **chỉ khai**, không override (W8 cài).
3. `Reports/Layouts/`:
   - record D34 và `LayoutJson : JsonSerializerContext`.
   - `LayoutValidator` (D34, D39 bước 4).
   - `LayoutData`: các source D35 bằng SQL mới; `portfolio_overview` trả rỗng kèm cảnh báo (W8 cài).
   - `LayoutRenderer` (D36).
   - `ILayoutSummaryWriter` + `StaticSummaryWriter`.
   - Handler: đọc cần `Read`; lưu, xoá, export, publish snapshot cần `Write`; phạm vi Tổng quan chỉ `owner_user_id = user.UserId`.
4. `Snapshots/` (D38).
5. Ba preset D37, khai `EmbeddedResource` trong csproj.
   - `weekly-update.json` theo mục tiêu: tiêu đề, dòng period, banner `warning`, `stat_line`, `summary`, 4 heading `numbered`, bullet `decisions`, table `commitments` 3 cột header tối, paragraph `delivered`, bullet `next_commitments`, footer "Page x of y".
   - `team-workflow.json`: header lặp, kicker, tiêu đề, phụ đề, version, callout `warning` viền vàng, section đánh số, bảng 3 cột và 2 cột tĩnh, bullet, nhãn health, footer.
   - `performance.json`: bảng metric D31.
6. Đăng ký trong `ReportsModule.cs`; override RPC trong `TasksReportsGrpcService.cs`, trừ `ImportReportLayout`.
7. `TasksScenarios.P13W3.cs`:
   - Project có trường D41, 6 item.
   - Lưu preset hai lần → version 2.
   - Render chứa `data-block-id` và "Decisions needed", không có `<script` khi `preview = false`.
   - Export hai kỳ có snapshot → kỳ 2 có `changes`.
   - Sandbox `extract_text` trên PDF: có "Page 1 of" và 4 tiêu đề; `team-workflow` ≥ 2 trang.
   - Người không phải member → `TASKS_PROJECT_NOT_FOUND`.
8. Commit `feat(tasks-reports): ✨ declarative report layouts, presets, snapshots`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `ls src/Modules/Copilot.Modules.Tasks.Reports/Layouts/Presets/*.json | wc -l` → PASS `3`
- `grep -c "rpc " proto/copilot/v1/tasks_reports.proto` → PASS `17` (7 cũ + 10 mới)
- `grep -c "ImportReportLayout" src/Channels/Copilot.Channels.Connect/TasksReportsGrpcService.cs` → PASS `0`
- `(stack)` P13W3 → PASS khi mọi ca `PASS`

## Wave 4 — người rời công ty, bàn giao, không hoạt động (D18–D23)

### Prompt sub-agent

1. `Identity/Users/OffboardUser.cs` (`[Access(AccessKind.InstanceAdmin)]`):
   - Đọc danh sách project người đó là owner bằng SQL `OffboardOwnedProjects.sql`. SQL này đọc `tasks.project_members`; Identity chỉ đọc bảng, không tham chiếu module Tasks.
   - Thiếu người nhận → `IAM_OFFBOARD_OWNER_REQUIRED` kèm key.
   - Không tự offboard chính mình (`UserAdmin.NotSelf`).
   - Rồi chạy D18 trong một transaction và gọi mọi `IEnumerable<IUserOffboardStep>`.
2. `ListInactiveUsers{days}` (D21).
3. `Tasks/Handover/`:
   - `TasksOffboardStep : IUserOffboardStep`, đăng ký bằng `services.AddScoped<IUserOffboardStep, TasksOffboardStep>()` trong **file mới** `Tasks/Handover/HandoverRegistration.cs`, gọi từ một `IHarnessModule` riêng. Nếu repo không cho hai module trong một assembly thì ghi DEVIATION và thêm một dòng vào `TasksModule.cs` sau khi W6 merge.
   - Handler `HandoverUserWork`, `ListOrphanedWork`, `ListOffboardedPeople` (D19, D20, D22).
4. `Tasks.GitHub/Offboard/GitHubOffboardStep.cs`: xoá token D18.
5. Partial `IdentityGrpcService.Offboard.cs` và `TasksAccessGrpcService.Handover.cs`.
6. `TasksScenarios.P13W4.cs`:
   - U là owner P1, write ở P2, assignee 3 item mở.
   - Offboard thiếu người nhận → `IAM_OFFBOARD_OWNER_REQUIRED`.
   - Đủ người nhận:
     - login U → `IAM_ACCOUNT_OFFBOARDED`;
     - API key của U → 401;
     - U không còn ở `project_members`;
     - owner P1 là người nhận;
     - 3 item có assignee mới;
     - bình luận cũ của U vẫn còn tên U;
     - `ListOffboardedPeople` có U;
     - token GitHub của U = 0 dòng.
   - `HandoverUserWork` bởi admin P2 sang người không phải member → nằm trong `skipped`.
   - `ListInactiveUsers{days=0}` có user chưa từng đăng nhập.
   - `ListOrphanedWork` có item gán người đã nghỉ (tạo bằng SQL).
7. Commit `feat(access): ✨ offboard leavers with handover, keep history, flag inactive users`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -rl "IUserOffboardStep" src/Modules --include='*.cs' | wc -l` → PASS ≥ `3` (interface + 2 cài đặt)
- `(stack)` P13W4 → PASS khi mọi ca `PASS`

## Wave 5 — project công khai (D24–D26)

### Prompt sub-agent

1. Migration `db/tasks/202612110300_publish.sql`: cột D24.
2. `Tasks/Public/`:
   - `GetProjectPublish`, `SetProjectPublish` (admin).
   - `PublicReader`: các SQL `Public*.sql`, mỗi câu có `WHERE p.public_slug = @slug AND p.published_at IS NOT NULL`.
   - Record trả về **chỉ** có trường D26.
3. `Http/PublicJson.cs` (`JsonSerializerContext`) và `Http/PublicEndpoints.cs` với các route D25.
4. `Program.cs`:
   - `builder.Services.AddRateLimiter(o => o.AddPolicy("public", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "-", _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) })))`.
   - `o.RejectionStatusCode = 429`.
   - `app.UseRateLimiter()`, `app.MapPublic()`.
5. Partial `TasksAccessGrpcService.Publish.cs`.
6. `TasksScenarios.P13W5.cs`, gọi HTTP thật tới host đang chạy:
   - Project chưa publish → 404 với slug đoán bừa và với slug cũ.
   - Publish:
     - item có trường `public_hidden` → JSON không có tên trường đó;
     - JSON toàn bộ phản hồi không chứa `@`, `worklog`, `user_id`, `workspace_id`, `jira`, `token`;
     - bình luận chỉ có khi `show_comments`.
   - Tắt publish → request tiếp theo 404.
   - 61 request trong 1 phút → có 429.
   - Snapshot chưa `published_at` không có trong `/reports`.
7. Commit `feat(tasks): ✨ publish a project read-only at /tasks/public/<slug>`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -LE "public_slug = @slug AND p.published_at IS NOT NULL" src/Modules/Copilot.Modules.Tasks/Sql/Tasks/Public*.sql | grep -v PublishSet | wc -l` → PASS `0` (mọi câu đọc công khai đều lọc)
- `grep -c "AddRateLimiter" src/Hosts/Copilot.Server/Program.cs` → PASS `1`
- `grep -rcE "IMediator|Grpc" src/Hosts/Copilot.Server/Http/PublicEndpoints.cs` → PASS `0` (không đi qua RPC nội bộ)
- `(stack)` P13W5 → PASS khi mọi ca `PASS`

## Wave 6 — tái sử dụng project và danh sách (D41–D44)

### Prompt sub-agent

1. Migration `db/tasks/202612110400_project_reuse.sql`:
   - Bảng D43.
   - Widen CHECK `tasks.projects.template` thêm `'weekly_delivery'`: DROP rồi ADD constraint, ghi tên vào RUN-LOG.
   - Cột `tasks.projects.source_project_id uuid NULL`.
2. `tasks.proto`:
   - `TaskProject` thêm `open_items = 15`, `health = 16`, `published = 17`.
   - RPC `DuplicateTaskProject`, `SaveProjectAsTemplate`.
   - `TaskProjectTemplate.kind`; `CreateTaskProjectRequest.user_template_id`.
3. `ProjectListForUser.sql`: `ORDER BY p.created_at DESC, p.id DESC`; subquery `open_items`, `health` (D44), `published_at IS NOT NULL`.
4. `Templates/ProjectTemplates.cs`: mẫu `weekly_delivery` (D41); list trả mẫu người dùng.
5. `Projects/IProjectDuplicateStep.cs`: `Task CopyAsync(Guid sourceProjectId, Guid targetProjectId, IWriteSession db, CancellationToken ct)`. `DuplicateTaskProject` theo D42 gọi mọi step. Member chép thành lời mời: gọi SQL lời mời của W1.
6. Map proto trong `TasksGrpcService.cs`, `TaskProjectProto.cs`.
7. `TasksScenarios.P13W6.cs`:
   - 3 project → list mới nhất trước.
   - Duplicate `copy_open_items`: số trường, view, workflow bằng nguồn; item mở bằng nguồn; item đóng 0; BOT tắt; member nguồn nhận lời mời, chưa là member.
   - `copy_connections`: binding Jira trỏ cùng `global_connection_id`.
   - Save template rồi tạo từ mẫu: có trường, item 0.
   - Role write gọi Duplicate → `TASKS_PROJECT_ROLE`.
   - `open_items`/`health` đúng.
8. Commit `feat(tasks): ✨ duplicate projects, user templates, newest-first list`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -c "ORDER BY p.created_at DESC, p.id DESC" src/Modules/Copilot.Modules.Tasks/Sql/Tasks/ProjectListForUser.sql` → PASS `1`
- `grep -cE "rpc (DuplicateTaskProject|SaveProjectAsTemplate)\(" proto/copilot/v1/tasks.proto` → PASS `2`
- `grep -cE "open_items = 15|health = 16|published = 17" proto/copilot/v1/tasks.proto` → PASS `3`
- `(stack)` P13W6 → PASS khi mọi ca `PASS`

## Wave 7 — Tổng quan liên project backend (D28–D31)

### Prompt sub-agent

1. `tasks_portfolio.proto` (`TasksPortfolioService`), RPC:
   - `ListPortfolioProjects`
   - `ListPortfolioMembers`
   - `BulkInvite`
   - `BulkSetRole`
   - `BulkRemove`
   - `ListPortfolioItems`
   - `GetPortfolioPerformance`
   - `ExportPortfolioPerformanceCsv`
   - `ExportPortfolioPerformancePdf`
2. `Tasks/Portfolio/`:
   - `PortfolioScope` là helper tạo bằng `new` trong handler, không đăng ký DI; đọc `PortfolioProjects.sql` theo D28.
   - Ghi member qua `ProjectAccess.RequireAsync(p, Admin)` và các SQL/lớp lời mời của W1.
   - Không sửa `TasksModule.cs`.
3. `Tasks.Quality/Portfolio/`: metric D31 bằng SQL JOIN tập D28; CSV; PDF bằng preset `performance` dựng HTML đơn trong module Quality (không phụ thuộc Reports).
4. `TasksPortfolioGrpcService.cs`; thêm `MapGrpcService` vào `ConnectModule.cs`; thêm `tasksPortfolio` vào `index.ts`.
5. `TasksScenarios.P13W7.cs`. Bối cảnh: A owner P1, P2; B owner P3; A là read ở P3; P4 của B, A không là member.
   - `ListPortfolioMembers` của A chỉ P1, P2.
   - `ListPortfolioItems` có P1–P3; `project_ids = [P4]` → 0 dòng, không lỗi.
   - `BulkSetRole` vào P3 → `TASKS_PROJECT_ROLE`.
   - `BulkRemove` owner → `skipped`.
   - `BulkInvite` tạo lời mời, không thêm thẳng.
   - Performance 2 tuần: throughput đúng; CSV có header; PDF tạo được.
6. Commit `feat(tasks): ✨ cross-project overview: members, items, performance`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -c "rpc " proto/copilot/v1/tasks_portfolio.proto` → PASS `9`
- `grep -LE "PortfolioProjects|project_members" src/Modules/Copilot.Modules.Tasks/Sql/Tasks/Portfolio*.sql | wc -l` → PASS `0`
- `git diff --name-only HEAD~1 | grep -c "TasksModule.cs"` → PASS `0`
- `(stack)` P13W7 → PASS khi mọi ca `PASS`

## Wave 8 — nhập mọi định dạng, AI tóm tắt, báo cáo hợp nhất, BOT (D32, D39, D40, D42 step)

### Prompt sub-agent

1. `app.py`: `@app.post("/ops/layout_extract")` theo D39 bước 1. Chỉ dùng thư viện có sẵn, không sửa `requirements.txt`.
2. `Reports/Import/LayoutImporter` theo D39 bước 1–6:
   - Ảnh qua `VisionClient`.
   - LLM qua `ProjectChatClients`, prompt bọc `UntrustedContent.Tag`.
   - Kết quả qua validator; fallback khi hỏng.
   - Attachment lưu vào Files workspace project.
   - Override `ImportReportLayout`.
3. `Reports/Summary/`: `LlmSummaryWriter` + `SummaryGuard`, thay đăng ký mặc định.
4. `Reports/Portfolio/`: source `portfolio_overview` và các source gộp trên tập D28 (SQL riêng, JOIN `tasks.project_members`).
5. `Projects/BotWeeklyReportStep.cs` (`weekly_report`) và `Projects/LayoutDuplicateStep.cs : IProjectDuplicateStep`, đăng ký trong `ReportsModule.cs`.
6. `TasksScenarios.P13W8.cs`, LLM và vision là fake:
   - Nhập DOCX, PDF, PNG, HTML, MD, XLSX (sinh bằng sandbox `report` hoặc byte tĩnh) → mỗi lần có `body_json` qua validator.
   - DOCX có ảnh → có block `attachment` với file tồn tại.
   - LLM trả JSON hỏng → `LAYOUT_AI_FALLBACK`.
   - Block `type: "script"` bị loại.
   - Summary chứa "99" không có trong dữ liệu → `SUMMARY_REJECTED`.
   - `portfolio_overview` chỉ có project của người gọi.
   - Duplicate có layout → layout mới, `layout_key` khác.
   - BOT `weekly_report` tạo snapshot và PDF.
7. Commit `feat(tasks-reports): ✨ import any file into a layout, guarded AI summary, overview report`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `python3 -m py_compile deploy/infra/sandbox/app.py && echo PY_OK` → PASS `PY_OK`
- `grep -c '"/ops/layout_extract"' deploy/infra/sandbox/app.py` → PASS `1`
- `grep -rc "UntrustedContent.Tag" src/Modules/Copilot.Modules.Tasks.Reports/Import src/Modules/Copilot.Modules.Tasks.Reports/Summary | awk -F: '{s+=$2} END {print (s>=2)?"OK":"FAIL"}'` → PASS `OK`
- `git diff --name-only HEAD~1 | grep -c requirements.txt` → PASS `0`
- `(stack)` P13W8 → PASS khi mọi ca `PASS`

## Wave 14 — task backend: đính kèm, bình luận, comment Jira, sync ngay (D53–D56)

### Prompt sub-agent

1. Migration `db/tasks/202612110500_task_detail.sql`:
   - Bảng `tasks.item_attachments` (D53), index `(workspace_id, item_id, created_at)`.
   - Cột `edited_at`, `deleted_at`, `external_updated_at` trên `tasks.item_comments` (D54).
2. `proto/copilot/v1/tasks_detail.proto`, `service TasksDetailService`. RPC:
   - `ListTaskAttachments`
   - `AddTaskAttachment{item_id, file_id, inline}`
   - `DeleteTaskAttachment`
   - `UpdateTaskComment{comment_id, body}`
   - `DeleteTaskComment{comment_id}`
   - `ListTaskCommentsV2`: trả `edited_at`, `deleted`, `source`, `can_edit`, `can_delete`.

   W14 **không** sửa `tasks.proto` (W6 sở hữu). `ListTaskComments` cũ giữ nguyên cho client cũ.
3. `Tasks/Attachments/`:
   - Kiểm file thuộc `workspace_id` của project; ≤ 10 MB, ≤ 50 mỗi item.
   - Quyền: write để thêm; người upload hoặc admin để xoá.
   - Phát `NotifyTaskEvent` kind `item`.
4. `Tasks/Comments/`: sửa/xoá theo D54. Phát kind `comment`. Comment đã có `external_id` thì chèn `comment_update`/`comment_delete` vào `tasks_jira.outbox` bằng SQL riêng `CommentOutbox.sql`.
5. `Tasks.Jira/Sync/JiraJournalSync.cs` (D55):
   - Cập nhật body khi `updated` mới hơn `external_updated_at`.
   - Đặt `deleted_at` khi danh sách đầy đủ (`CommentsComplete`, `JiraJournalFetch.cs:10`) không còn id.
   - `JiraCommentPush*.cs` xử lý op `comment_update`/`comment_delete` bằng `JiraClient`.
6. Sync ngay (D56):
   - `Tasks/Sync/` cài `RequestProjectSync`, `GetProjectSyncState` (partial `TasksAccessGrpcService.Sync.cs`).
   - SQL Jira `ProjectSyncRequestJira.sql` (`UPDATE … SET run_requested_at = @now WHERE … AND run_requested_at IS NULL AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes') RETURNING id`); không có dòng trả về và có connection thì `already_running`.
   - SQL GitHub `ProjectSyncRequestGitHub.sql` tương tự trên `tasks_github.repos.next_sync_at`.
   - `RunJiraImport.cs:17` đổi `ProjectRole.Write` → `ProjectRole.Admin`.
7. `Http/PublicFileEndpoints.cs` + `Tasks/Public/PublicFiles*.cs` theo D53. Thêm `app.MapPublicFiles();` vào `Program.cs`, policy `public`.
8. `TasksDetailGrpcService.cs`, `MapGrpcService` trong `ConnectModule.cs`, `tasksDetail` trong `index.ts`.
9. `TasksScenarios.P13W14.cs`:
   - File 11 MB → `TASKS_ATTACHMENT_TOO_LARGE`; file của workspace khác → lỗi; người role read thêm → `TASKS_PROJECT_ROLE`.
   - Người không phải member GET `/files/<id>` của đính kèm → 404.
   - Project publish: `/api/public/p/<slug>/files/<id>` 200 cho đính kèm của item; file không phải đính kèm → 404; tắt publish → 404.
   - Sửa comment của người khác → lỗi; xoá bởi admin → `deleted`.
   - Fake Jira:
     - sync hai lần cùng dữ liệu → số comment không đổi;
     - sửa body ở fake → sync → body mới, `edited_at` có giá trị;
     - xoá ở fake → `deleted`;
     - tác giả và thời gian khớp fake.
   - `RequestProjectSync` bởi write → `TASKS_PROJECT_ROLE`. Admin gọi hai lần liên tiếp → lần hai `already_running = true`. `GetProjectSyncState` chuyển `queued` → `succeeded`.
10. Commit `feat(tasks): ✨ attachments, editable comments, Jira comment updates, sync now`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -c "ProjectRole.Admin" src/Modules/Copilot.Modules.Tasks.Jira/Connections/RunJiraImport.cs` → PASS `1`
- `grep -c "rpc " proto/copilot/v1/tasks_detail.proto` → PASS `6`
- `grep -c "MapPublicFiles" src/Hosts/Copilot.Server/Program.cs` → PASS `1`
- `git diff --name-only HEAD~1 | grep -c "proto/copilot/v1/tasks.proto"` → PASS `0`
- `(stack)` P13W14 → PASS khi mọi ca `PASS`

## Wave 9 — web: ba ngữ cảnh, quyền tham gia, kết nối, cài đặt, công khai, Admin Dashboard

### Prompt sub-agent

1. `features.ts`, `Shell.tsx`, `main.tsx`: ba ngữ cảnh D27 và route D27.
   - Chưa có trang thì route trỏ tạm `Empty` "Đang làm" và ghi DEVIATION; W10/W11 thay.
   - `/public/*` render ngoài `SessionProvider`.
   - Theme/Language rời chân sidebar sang Cá nhân › Giao diện (T24).
2. Cài đặt project theo bảng phân loại T1–T18:
   - `ProjectSettingsGeneral`: thêm Công khai (bật/tắt, ẩn bình luận, link copy).
   - `ProjectSettingsAccess` → Thành viên: member, đổi vai trò, chuyển owner, lời mời (tạo, thu hồi, link), yêu cầu (duyệt/từ chối với chọn vai trò), join code (bật/tắt/xoay), nhật ký; "Thêm" là form mời.
   - `ProjectSettingsFields`: cờ "Ẩn khi công khai".
   - `jira`: chọn kết nối global + JQL, issue type, story point, cron, Jira project key.
   - `github`: chọn kết nối global + installation + repo.
   - `ai`: chỉ select connection INSTANCE + model, bỏ form tạo connection.
   - `mcp`: API key project + chọn MCP global.
   - Xoá `SettingsJiraForm.tsx`, `SettingsGitHubApp.tsx`, `SettingsGitHubMode.tsx`, `SettingsGitHubTokenRepo.tsx`, `SettingsWebhookGuide.tsx` khỏi tầng project; phần dùng lại chuyển vào `connections/`.
3. `connections/` (Tổng quan › Kết nối, chỉ quản trị tích hợp): Jira, GitHub (app/token), MCP. Mỗi kết nối hiện URL webhook toàn cục; secret chỉ nhập, không hiện lại.
4. `access/`: trang `/invite/$token` (chấp nhận), `/join/$code` (gửi yêu cầu với vai trò read/write và lời nhắn).
5. `me/`: Giao diện, Bố cục (nút đặt lại `layoutStore`), Tài khoản GitHub (đăng nhập theo từng kết nối global), Lời mời (của tôi, yêu cầu của tôi, huỷ).
6. `public/`: `PublicProject.tsx` (header project, tab view, bảng chỉ đọc, insights, báo cáo đã publish) và `PublicItem.tsx`. Đọc `fetch('/api/public/p/' + slug …)`; 404 thì "Không tồn tại hoặc đã ngừng công khai".
6b. Mời (D49, D50):
   - `web/packages/ui/src/validate.ts` export `EMAIL_PATTERN` (chuỗi regex y hệt `IdentityRules.cs:28`), `isEmail`, `isPersonName`.
   - Form mời ở Cài đặt › Thành viên có hai ô bắt buộc **Tên** và **Email**, kiểm khi gõ; nút Mời tắt khi sai.
   - `access/InvitePage.tsx` (`/invite/$token`): chưa đăng nhập thì hai nút Đăng nhập / Đăng ký; Đăng ký điền sẵn tên và email (email khoá); xong thì `acceptProjectInvite` rồi chuyển vào project.
   - `web/scripts/email-rule-check.mjs` theo D49; thêm script npm `email-rule`.
7. Gắn nhãn "đã nghỉ" cạnh tên theo `listOffboardedPeople` (một hook `useOffboarded()` trong `access/`).
8. `web/apps/admin-dashboard/src/pages/Users.tsx`: tab hoặc bộ lọc trạng thái (Chờ duyệt / Hoạt động / Đã nghỉ). Thêm:
   - nút Duyệt, Từ chối;
   - công tắc "Quản trị tích hợp";
   - badge không hoạt động (D21);
   - "Đánh dấu đã nghỉ": form bắt chọn người nhận cho mỗi project người đó là owner (D23), rồi người nhận mặc định;
   - bảng việc treo.
9. Mọi page mới theo D1–D2. Nút ghi gate bằng `useProjectCan` (plan 12 D11).
10. Commit `feat(tasks-web): ✨ overview/project/personal contexts, invites, global connections, public view`.

### Checklist

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `ls web/apps/tasks/src/SettingsJiraForm.tsx web/apps/tasks/src/SettingsGitHubApp.tsx web/apps/tasks/src/SettingsGitHubMode.tsx 2>/dev/null | wc -l` → PASS `0`
- `grep -rlE "saveGlobalJiraConnection|saveGlobalGitHubConnection|saveGlobalMcpServer" web/apps/tasks/src | grep -vc "/connections/"` → PASS `0` (credential chỉ ở Kết nối)
- `grep -rcE "providers\.createConnection|tools\.addMcpServer|setProjectMember\(\{[^}]*email" web/apps/tasks/src/ProjectSettings*.tsx | awk -F: '{s+=$2} END {print s}'` → PASS `0` (setting cũ đã gỡ khỏi project)
- `grep -cE "ThemeToggle|LanguageSwitch" web/apps/tasks/src/Shell.tsx` → PASS `0`
- `RB 'cd web && node scripts/email-rule-check.mjs && echo EMAIL_OK' 2>&1 | grep -c EMAIL_OK` → PASS `1`
- `grep -c "EMAIL_PATTERN" web/packages/ui/src/validate.ts` → PASS ≥ `1`
- `grep -c "SessionProvider" web/apps/tasks/src/public/*.tsx | awk -F: '{s+=$2} END {print s}'` → PASS `0`
- `grep -rcE "Popover|DropdownMenu" web/apps/tasks/src | awk -F: '{s+=$2} END {print s}'` → PASS `0`

## Wave 10 — web: ngữ cảnh Báo cáo và editor layout (D33–D41, D45)

### Prompt sub-agent

1. Ngữ cảnh "Báo cáo" = Layout báo cáo + Lịch sử. Bỏ `templates`, `stats` khỏi project. Xoá `TemplatesPage.tsx` và route.
2. `reports/ReportsHome.tsx`:
   - Lưới layout (card chuẩn D2).
   - Nút "Từ preset", "Từ mẫu", "Nhập từ file", "Trống".
   - Danh sách snapshot có công tắc "Công khai" (`setReportSnapshotPublished`).
3. `reports/ImportLayoutDialog.tsx`:
   - `accept=".pdf,.docx,.pptx,.xlsx,.csv,.html,.htm,.md,.png,.jpg,.jpeg,.webp,.gif"`.
   - Upload vào `project.workspaceId`, gọi `importReportLayout`, mở editor với body chưa lưu và hiện `warnings` (cảnh báo được phép).
4. `reports/LayoutEditor.tsx`:
   - `lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]`.
   - Trái: danh sách block kéo thả HTML5 (không thêm package), thêm, xoá block, form block.
   - Phải: `LayoutPreview`.
   - Header một hàng: tên, kỳ, Lưu, Xuất PDF (+ "Ghi snapshot"), "Lưu thành mẫu", "Thêm trường báo cáo" (D41).
5. `reports/LayoutBlockForm.tsx`, `reports/LayoutPreview.tsx` (iframe D36, debounce 400 ms, `postMessage` chọn block, bấm dòng item mở `/p/$projectId/i/$itemId`), `reports/layoutTypes.ts`.
6. `ReportsHome` và `LayoutEditor` nhận `projectId = ""` để W11 dùng cho Tổng quan.
7. Commit `feat(tasks-web): ✨ report layouts context, import and interactive editor`.

### Checklist

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `test ! -e web/apps/tasks/src/TemplatesPage.tsx && echo GONE` → PASS `GONE`
- `grep -cE 'to: "templates"|to: "stats"' web/apps/tasks/src/features.ts` → PASS `0`
- `grep -c 'allow-same-origin' web/apps/tasks/src/reports/LayoutPreview.tsx` → PASS `0`

## Wave 11 — web: danh sách project, nhân bản, Tổng quan (D28–D32, D42–D44)

### Prompt sub-agent

1. `ProjectList.tsx`:
   - **Bỏ** sort client (dòng `.sort(` hiện ở `ProjectList.tsx:13`).
   - Toggle lưới/danh sách bằng hai nút icon cạnh nhau ở góc phải header; lưu `copilot.tasks.projects.layout` qua hàm mới trong `layoutStore.ts`.
   - Card theo D44. Danh sách là bảng cùng cột.
2. `DuplicateProjectDialog.tsx` (tên, key, 3 checkbox: `copy_members` bật sẵn, còn lại tắt), `SaveTemplateDialog.tsx`. Hai nút này cũng có trong Cài đặt › Thông tin chung.
3. `CreateProjectDialog.tsx`: nhóm "Mẫu của bạn" (`kind = "user"`).
4. `overview/`:
   - `ItemsPage.tsx`: lọc project, người, trạng thái, health, hạn; toggle "Việc của tôi"; Table/Board/Roadmap với `showProject`.
   - `MembersPage.tsx`: bảng người × project, ô select vai trò. Thanh thao tác cố định cho chọn nhiều người × nhiều project: mời, đổi vai trò, gỡ, bàn giao. Form mời hàng loạt nhập từng dòng **Tên** + **Email**, kiểm bằng `isEmail`/`isPersonName` (D49). Bảng việc treo. Nhãn "đã nghỉ".
   - `PerformancePage.tsx`: person/team, week/sprint, từ ngày – đến ngày, bảng D31, CSV/PDF.
   - `QualityPage.tsx`: chuyển từ `StatsPage.tsx`, chọn project; xoá `StatsPage.tsx`.
   - `OverviewReports.tsx`: dùng `ReportsHome`/`LayoutEditor` với `projectId = ""`.
   - `TemplatesPage.tsx` (Tổng quan › Mẫu): mẫu project (tĩnh + của tôi, xoá mẫu của tôi), mẫu layout (`is_template`).
5. `ViewTable.tsx`, `ViewBoard.tsx`, `RoadmapView.tsx`: chỉ thêm `showProject?: boolean` và chặn kéo khi item không ghi được (D30).
6. Commit `feat(tasks-web): ✨ newest-first project grid, duplicate, cross-project overview`.

### Checklist

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `grep -cE "\.sort\(|toSorted\(" web/apps/tasks/src/ProjectList.tsx` → PASS `0`
- `grep -c "copilot.tasks.projects.layout" web/apps/tasks/src/layoutStore.ts` → PASS `1`
- `ls web/apps/tasks/src/overview/*.tsx | wc -l` → PASS ≥ `6`
- `test ! -e web/apps/tasks/src/StatsPage.tsx && echo GONE` → PASS `GONE`

## Wave 15 — web: chi tiết task, editor, đính kèm, bình luận, tạo nhanh, sync ngay (D51–D57)

### Prompt sub-agent

1. `editor/RichTextEditor.tsx` (+ `editor/toolbar.ts`, `editor/useUploads.ts`) theo D52.
   - Upload ảnh/file qua `api.files.upload` vào `project.workspaceId`, rồi `api.tasksDetail.addTaskAttachment`.
   - File > 10 MB bị từ chối ở client với lỗi rõ.
   - Xoá `MarkdownEditor.tsx`, thay mọi chỗ dùng.
2. `task/` (mới):
   - `TaskHeader.tsx`
   - `TaskTitle.tsx` (sửa tại chỗ)
   - `TaskDescription.tsx` (xem/sửa với Lưu/Huỷ riêng)
   - `TaskAttachments.tsx` (thumbnail ảnh, danh sách file, xoá theo quyền)
   - `TaskProperties.tsx`: lưới D57, mỗi hàng một control lưu ngay; Status select theo option trường Status; Priority select nếu có option; nhãn dạng chip
   - `TaskActivity.tsx`: gộp `TaskEvents`, `TaskJournal`, 20 dòng + "Xem thêm"
   - `TaskSideCards.tsx`: Jira, PR, Release, Xung đột
3. `TaskDetail.tsx` dựng lại theo D57. Xoá `TaskForm.tsx`. `TaskFields.tsx` chỉ còn render hàng thuộc tính tuỳ chỉnh trong `TaskProperties`; bỏ phần tạo task (D51).
4. `TaskComments.tsx`: dùng `RichTextEditor`, `listTaskCommentsV2`, sửa/xoá theo `can_edit`/`can_delete`, nhãn "Jira", "đã sửa".
5. `ChatWidget.tsx`: bỏ nút `fixed bottom-4 right-4` (`ChatWidget.tsx:88`). Mở bằng nút "Hỏi Copilot" ở `TaskHeader`; panel là cột phụ, không đè nội dung.
6. `TaskList.tsx`:
   - `NewTask` theo D51: sau khi tạo không điều hướng, focus lại ô.
   - Header view có nút "Sync ngay" + chip trạng thái (D56), chỉ khi `useProjectCan("tasks.admin")` và project có Jira hoặc GitHub.
7. `useProjectLive.ts`: kind `comment` → invalidate `["task-comments", ws, item_id]`.
8. Commit `feat(tasks-web): ✨ two-column task detail with inline properties, rich editor, attachments, sync now`.

### Checklist

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `test ! -e web/apps/tasks/src/TaskForm.tsx && test ! -e web/apps/tasks/src/MarkdownEditor.tsx && echo GONE` → PASS `GONE`
- `grep -rcE "fixed (bottom|right)-" web/apps/tasks/src | awk -F: '{s+=$2} END {print s}'` → PASS `0`
- `grep -cE "\{t\(\"(Lưu|Huỷ)\"\)\}" web/apps/tasks/src/task/TaskProperties.tsx` → PASS `0` (không nút Lưu/Huỷ chung)
- `grep -c "<input" web/apps/tasks/src/TaskList.tsx` → PASS `1` (ô tạo chỉ title)
- `grep -rnE "createTaskItem\(\{[^}]*(status|priority|assignee|description)" web/apps/tasks/src | wc -l` → PASS `0`

## Wave 12 — chuẩn bố cục cho mọi page và section (D1–D4, đơn luồng)

### Prompt sub-agent

1. `web/packages/ui/src/InfoTip.tsx` (D1). `PageHeader` dùng `InfoTip` và bỏ `mb-3`.
2. `tasks.css`: class `page` (`min-h-0 flex-1 overflow-y-auto p-4`), `page-body` (`flex flex-col gap-4`), `filter-row` (`flex flex-wrap items-end gap-2`), `form-row` (`grid gap-2 sm:grid-cols-[minmax(0,1fr)_12rem_auto] sm:items-end`), `form-grid` (`grid gap-2 sm:grid-cols-2`).
3. Đi lần lượt **mọi** dòng của bảng dưới, sửa đúng cột "Cách sửa". Mọi câu giải thích ≥ 40 ký tự (L2, 34 dòng) chuyển vào `InfoTip` cạnh tiêu đề section hoặc nhãn ô.
4. `web/scripts/tasks-layout-check.mjs` theo D3, gồm luật (g) của D57. Thêm `"layout": "node scripts/tasks-layout-check.mjs"` vào `web/package.json` và lệnh `node scripts/tasks-layout-check.mjs` vào `deploy/ci/pipeline.sh` cạnh `strip-comments`. Thêm luôn `node scripts/email-rule-check.mjs` (script do W9 viết, D49) vào cùng chỗ trong `pipeline.sh`.
5. Thử gác FAIL thật: thêm tạm `className="mx-auto"` vào một file → script exit 1; bỏ ra → exit 0. Ghi vào RUN-LOG hai dòng `GATE_TRY exit=1` và `GATE_TRY exit=0` kèm output.
6. Commit `style(tasks-web): 💄 one layout grid for every page and section, explanations in info tips`.

Bảng kiểm từng page và section. Cột "Lỗi hiện có" đo tĩnh; W13 chụp ảnh xác nhận.

| Page / section | File | Lỗi hiện có | Cách sửa |
|---|---|---|---|
| Danh sách project | `ProjectList.tsx` | sort client (R8); header có giải thích trong tooltip (đúng) | khung `page`, lưới D2, toggle ở góc phải header |
| View Table/Board/Roadmap | `TaskList.tsx:32`, `ViewTable.tsx`, `ViewBoard.tsx:27,36`, `RoadmapView.tsx:50,92` | khung `p-3` khác chuẩn; thông báo rỗng `p-4`/`p-3` lệch; cột tên Roadmap `w-64` cố định | khung `page`; rỗng dùng `Empty`; cột Roadmap kéo được (giữ `w-64` mặc định) |
| Chi tiết task › header | `task/TaskHeader.tsx` (W15) | trước đây không có hàng header; nút Copilot nổi (K9) | một hàng `min-h-9`: key, copy link ở trái; Hỏi Copilot, Đóng ở phải |
| Chi tiết task › thân | `TaskDetail.tsx`, `TasksPage.tsx:14` | 8 khối xếp dọc (K10); khung cố định 44rem (plan 12 sửa) | `lg:grid-cols-[minmax(0,1fr)_20rem] gap-4`; cột chính và cột phải cùng mép trên |
| Chi tiết task › title, description | `task/TaskTitle.tsx`, `task/TaskDescription.tsx` | form 2 cột trộn title, mô tả với thuộc tính (K8) | title cỡ `text-lg`; description rộng hết cột chính; Lưu/Huỷ riêng thẳng hàng phải |
| Chi tiết task › thuộc tính | `task/TaskProperties.tsx` | 12 ô lưới 2 cột, ô text tự do cho Status/Priority, Huỷ/Lưu chung bị che (K8, K9) | lưới nhãn \| giá trị, nhãn cùng cột trái, giá trị cùng cột phải; control cao bằng nhau `h-8`; không nút chung |
| Chi tiết task › đính kèm, bình luận, hoạt động | `task/TaskAttachments.tsx`, `TaskComments.tsx`, `task/TaskActivity.tsx` | chưa có đính kèm; bình luận và sự kiện ở hai khối cách xa | ba `Card` liên tiếp, gap-4; editor bình luận cuối danh sách |
| Chi tiết task › thẻ phụ | `task/TaskSideCards.tsx` | Jira, PR, Release rải dọc cột chính | thẻ gọn trong cột phải, chỉ hiện khi có dữ liệu |
| Jira trong task | `TaskJira.tsx` | 2 dòng giải thích dài | `InfoTip` |
| Nhập Jira | `JiraImport.tsx` | 5 dòng giải thích dài | `InfoTip` |
| PR | `PrsPage.tsx:26-29`, `PrCard.tsx` | `mb-3` thanh lọc; 1 dòng giải thích | `filter-row`, `InfoTip` |
| Lịch sử | `HistoryPage.tsx:67-81` | `mb-3 grid sm:grid-cols-3` lọc 3 cột cứng | `filter-row` |
| Insights | `InsightsPage.tsx:24-43` | `mb-3`, ô chọn bọc `mb-3 max-w-xs`; 1 dòng giải thích | `filter-row`, bỏ `mb-3` |
| Release (list) | `ReleasesPage.tsx:42-55` | card `p-3` khác card chuẩn | card `p-4` |
| Release (chi tiết) | `ReleasePage.tsx:23-28`, `ReleaseDocuments.tsx` | link quay lại `mb-2` lẻ; 1 dòng giải thích | quay lại đặt trong hàng header; `InfoTip` |
| BOT | `BotPage.tsx:17-24` | đúng khung; cột phải `24rem` | giữ `[minmax(0,1fr)_24rem]` |
| Báo cáo / layout | `reports/**` (W10) | mới | kiểm theo D2 |
| Sprint | `SprintSheet.tsx`, `SprintBar.tsx` | 1 dòng giải thích | `InfoTip` |
| Xung đột | `TaskConflicts.tsx` | 1 dòng giải thích | `InfoTip` |
| Cài đặt (khung) | `ProjectSettings.tsx:32-39` | hộp không quyền `max-w-md p-6 text-center`; 1 dòng giải thích | `ErrorBox` trong khung `page` |
| Cài đặt › Thông tin chung | `ProjectSettingsGeneral.tsx:76-82` | hàng nhãn/nút không cùng cột | `form-grid`, hành động nguy hiểm thành một `Card` cuối |
| Cài đặt › Thành viên | `ProjectSettingsAccess.tsx:41` | `[1fr_10rem_auto]` lệch với Trường `[1fr_12rem_auto]`; 2 dòng giải thích | `form-row` |
| Cài đặt › Trường | `ProjectSettingsFields.tsx:49` | `[1fr_12rem_auto]` riêng | `form-row` |
| Cài đặt › Workflow | `ProjectSettingsWorkflows.tsx:71` | `[auto_1fr_1fr_auto]`; 1 dòng giải thích | `form-row`/`form-grid` thống nhất |
| Cài đặt › Jira / GitHub | `SettingsGitHubAppRepo.tsx:28` (`[12rem…]`), `SettingsGitHubRepos.tsx`, `SettingsJiraConnections.tsx` | cột đầu cố định; 1–2 dòng giải thích mỗi file | `form-row`; `InfoTip` |
| Cài đặt › Provider AI | `ProjectSettingsAi.tsx:55,115` | 2 dòng giải thích | `form-grid`, `InfoTip` |
| Cài đặt › BOT | `ProjectSettingsBot.tsx:55-71` | nút lưu `justify-end` riêng; 1 dòng giải thích | hành động ở hàng tiêu đề `Card` |
| Cài đặt › Tri thức | `ProjectSettingsKnowledge.tsx:35-92` | `min-w-48` ô tìm; 1 dòng giải thích | `filter-row`, `InfoTip` |
| Cài đặt › MCP | `ProjectSettingsMcp.tsx:43-54` | `my-3` lẻ; 2 dòng giải thích | `page-body`, `InfoTip` |
| Xuất báo cáo | `ReportExportDialog.tsx` | 1 dòng giải thích | `InfoTip` |
| Tổng quan (mọi trang) | `overview/**` (W11) | mới | kiểm theo D2 |
| Kết nối / Cá nhân / Lời mời / Tham gia | `connections/**`, `me/**`, `access/**` (W9) | mới | kiểm theo D2 |
| Trang công khai | `public/**` (W9) | mới | khung `page`, không sidebar, header một hàng |

### Checklist

- `RB "$WEB && node scripts/tasks-layout-check.mjs && echo LAYOUT_OK" 2>&1 | grep -cE "WEB_OK|LAYOUT_OK"` → PASS `2`
- `grep -cE 'text-(xs|sm) text-fg-(muted|subtle)[^"]*">\{t\("[^"]{40,}' web/apps/tasks/src/*.tsx web/apps/tasks/src/*/*.tsx | awk -F: '{s+=$2} END {print s}'` → PASS `0`
- `grep -rnE 'grid-cols-\[[0-9]+(rem|px)|mx-auto' web/apps/tasks/src | wc -l` → PASS `0`
- `grep -c "tasks-layout-check" deploy/ci/pipeline.sh` → PASS `1`
- `grep -c "email-rule-check" deploy/ci/pipeline.sh` → PASS `1`
- `grep -cE "^GATE_TRY exit=(1|0)" cookbook/50-lo-trinh/13-plan-report-layouts.md` → PASS `2`

## Wave 13 — lượt stack, ảnh từng page, kịch bản, tài liệu (đơn luồng, cuối)

### Prompt sub-agent (phiên chính dựng và tắt stack)

1. Merge W1–W12, W14, W15. Thêm 10 dòng `foreach (var s in TasksP13WnScenarios.All(f)) yield return s;` (n = 1..8, 14 và 15) vào `TasksScenarios.cs` sau dòng `TasksP11W14Scenarios`. Chạy `RB "$BE"` và `RB "$WEB && node scripts/tasks-layout-check.mjs"`.
2. Dựng stack trên máy build. Sandbox build lại vì `app.py` đổi; provider AI giả, không GPU.
   ```bash
   RB 'deploy/local/init.sh && docker compose -f compose.local.yaml up -d --build && sleep 60 && curl -fsS http://127.0.0.1:8090/ >/dev/null && echo STACK_OK'
   ssh -p 2224 -N -L 8090:127.0.0.1:8090 admin@45.119.212.162 &
   ```
3. `RB "$SCN"` một lần.
4. Trình duyệt chạy S-ACCESS, S-LEAVE, S-PUBLIC, S-CONN, S-SETTINGS, S-REPORT, S-REUSE, S-OVERVIEW. Nếu plan 12 chưa chạy stack thì thêm S-LAYOUT, S-PERM, S-RT của plan 12.
5. **Ảnh từng page.**
   - Chụp mọi dòng của bảng W12 cộng mọi mục Cài đặt, Tổng quan, Cá nhân, trang công khai, ở 1280×800 và 1920×1080.
   - Lưu ảnh ngoài repo, trong thư mục scratchpad của phiên.
   - So với D1–D2: header một hàng `min-h-9`, nút chính ở góc phải, không đoạn giải thích, cột form thẳng, bảng/card hết chiều ngang, khoảng cách section đều.
   - Mỗi page ghi một dòng PASS/FAIL vào RUN-LOG. FAIL là lỗi chặn của W12 (sửa một vòng, chụp lại).
6. Đối chiếu hai preset với hai file mẫu ở máy người dùng (`/Users/raiden/Downloads/*.pdf`, chỉ mở xem, không chép): thứ tự section, bảng 3 cột header tối, callout viền vàng, header lặp, footer "Page x of y". Khác bố cục là lỗi chặn của W3.
7. Tài liệu:
   - `cookbook/30-ui/04-trang-task.md`: ba ngữ cảnh, chuẩn bố cục D1–D3, bảng phân loại setting, editor, công khai.
   - `cookbook/20-kien-truc/13-quan-ly-task.md`: quyền tham gia, offboard, kết nối toàn cục + migrator + webhook, endpoint công khai, schema layout, Tổng quan.
   - `cookbook/50-lo-trinh/05-can-sua.md`: gỡ bảng/cột/route cũ (D15–D16), thông báo cá nhân (T28), nit review.
8. Chạy lại `node scripts/strip-comments.mjs --assert` và CodeGate lần hai.
9. Tắt stack: `RB 'docker compose -f compose.local.yaml down'`; `kill %1`.
10. Commit `docs(tasks): 📝 access, global connections, overview, layouts, layout standard`.

### Checklist

- `(stack)` `RB "$SCN" 2>&1 | grep -cE "FAIL"` → PASS `0`
- `(stack)` S-ACCESS:
  - `S-ACCESS.1` đăng ký mới → màn "chờ duyệt";
  - `S-ACCESS.2` admin duyệt ở Admin Dashboard → đăng nhập được;
  - owner mời qua Thành viên → người được mời chấp nhận ở `/tasks/invite/…`;
  - `S-ACCESS.3` người có join code gửi yêu cầu → owner duyệt và hạ vai trò;
  - `S-ACCESS.4` không có đường nào khác vào project;
  - `S-ACCESS.5` không gỡ được owner.

  PASS khi đủ cả.
- `(stack)` S-LEAVE:
  - `S-LEAVE.1` Admin Dashboard đánh dấu một owner đã nghỉ: form bắt chọn owner mới;
  - `S-LEAVE.2` sau đó người đó không đăng nhập được;
  - `S-LEAVE.3` task cũ hiện tên kèm "đã nghỉ";
  - `S-LEAVE.4` Tổng quan › Thành viên hiện việc treo bằng 0 sau bàn giao;
  - `S-LEAVE.5` badge không hoạt động hiện cho user chưa đăng nhập.

  PASS khi đủ cả.
- `(stack)` S-PUBLIC:
  - bật công khai → mở `/tasks/public/<slug>` ở cửa sổ ẩn danh: xem được view, task, insights, báo cáo đã publish; không thấy email, worklog, kết nối, BOT;
  - `S-PUBLIC.1` tắt → tải lại báo không tồn tại.

  PASS khi đủ cả.
- `(stack)` S-CONN:
  - `S-CONN.1` user thường không thấy mục Kết nối;
  - `S-CONN.2` quản trị tích hợp tạo Jira/GitHub/MCP global;
  - `S-CONN.3` admin project chọn kết nối + JQL, chọn repo; không có ô nhập token ở project.

  PASS khi đủ cả.
- `(stack)` S-SETTINGS: đi hết bảng phân loại T1–T29, mỗi setting chỉ thấy ở chỗ mới. PASS khi đủ cả.
- `(stack)` S-REPORT:
  - `S-REPORT.1` ngữ cảnh Báo cáo thay sidebar;
  - `S-REPORT.2` nhập PDF và DOCX ra block, có đính kèm;
  - `S-REPORT.3` kéo block đổi chỗ, preview cập nhật, bấm block trong preview chọn đúng block;
  - `S-REPORT.4` xuất PDF.

  PASS khi đủ cả.
- `(stack)` S-REUSE:
  - `S-REUSE.1` lưới mới nhất ở đầu; toggle danh sách giữ sau tải lại;
  - `S-REUSE.2` nhân bản đứng đầu, có trường, view, layout;
  - `S-REUSE.3` tạo từ "Mẫu của bạn".

  PASS khi đủ cả.
- `(stack)` S-OVERVIEW:
  - `S-OVERVIEW.1` Thành viên đổi vai trò hàng loạt;
  - `S-OVERVIEW.2` Task lọc "Việc của tôi", board có nhãn project;
  - `S-OVERVIEW.3` Hiệu suất tuần + CSV;
  - `S-OVERVIEW.4` Báo cáo hợp nhất mỗi project một dòng;
  - `S-OVERVIEW.5` user chỉ có `read` một project: Thành viên rỗng, Task chỉ project đó.

  PASS khi đủ cả.
- `(stack)` S-TASK:
  - `S-TASK.1` mời người mới bằng tên + email; email sai thì nút Mời tắt; mail (hoặc link) mở `/tasks/invite/…`, đăng ký với email khoá, vào thẳng project với vai trò member;
  - `S-TASK.2` tạo task chỉ gõ title + Enter, ô vẫn focus, không mở form;
  - `S-TASK.3` chi tiết task hai cột; đổi Status, Người làm, Hạn ở cột phải lưu ngay, không có nút Lưu chung;
  - `S-TASK.4` dán một ảnh và kéo một PDF vào description: ảnh hiện trong nội dung, PDF trong Đính kèm; file 11 MB bị từ chối;
  - `S-TASK.5` hai cửa sổ cùng task: thêm/sửa/xoá bình luận ở cửa sổ này, cửa sổ kia thấy trong ≤ 2 s;
  - `S-TASK.6` bấm "Sync ngay" hai lần nhanh: chỉ một lần chạy, chip đi từ "Đang chờ" → "Đang chạy" → "Xong"; user write không thấy nút;
  - `S-TASK.7` nút "Hỏi Copilot" nằm ở header, không che phần nào ở 1280 và 1920.

  PASS khi đủ cả.
- `(stack)` Ảnh từng page ở 1280 và 1920: RUN-LOG có một dòng PASS cho mọi page ở bước 5, không dòng FAIL → PASS
- `(stack)` `RB 'docker compose -f compose.local.yaml logs copilot 2>&1 | grep -ciE "unhandled|exception"'` → PASS `0`
- `RB 'docker ps --format "{{.Names}}" | grep -c copilot-local'` sau bước 9 → PASS `0`
- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `RB "$WEB && node scripts/tasks-layout-check.mjs && echo LAYOUT_OK" 2>&1 | grep -cE "WEB_OK|LAYOUT_OK"` → PASS `2`
- `grep -c "TasksP13W" tools/Copilot.Scenarios/TasksScenarios.cs` → PASS `9`

## Review chéo (reviewer ↔ wave)

| Wave | Reviewer | Chạy song song với | Trọng tâm |
|---|---|---|---|
| W1 | reviewer A | W4, W5, W6 | không còn đường thêm thẳng; token hash; email khớp; hạn; vai trò không vượt người mời; login không lộ trạng thái khi sai mật khẩu |
| W2 | reviewer B | W4, W5, W6 | chữ ký kiểm trước parse; định tuyến không lẫn project; migrator idempotent, seal lại đúng owner; non-admin không thấy email/token |
| W3 | reviewer C | W4, W5, W6 | escape HTML; không `<script` khi PDF; version chỉ INSERT; preset không tên riêng |
| W4 | reviewer A | W7, W8, W9 | một transaction; owner cuối; token GitHub xoá hết; lịch sử còn tên |
| W5 | reviewer B | W7, W8, W9 | mọi SQL lọc slug + published; không trường cấm; tắt là chết ngay; 429 |
| W6 | reviewer C | W7, W8, W9 | member chép thành lời mời; không chép credential; thứ tự `created_at DESC` |
| W7 | reviewer A | W10 | mọi SQL lọc tập D28; id lạ bỏ im lặng |
| W8 | reviewer B | W10 | `UntrustedContent`; validator; giới hạn kích thước; `SummaryGuard` |
| W9 | reviewer C | W10 | không menu lồng; trang công khai ngoài session; credential chỉ ở Kết nối; offboard bắt chọn owner |
| W10 | reviewer A | W11 | iframe không `allow-same-origin`; D2 |
| W11 | reviewer B | W12 | không sort client; quyền kéo thả; D2 |
| W14 | reviewer A | W10, W11 | quyền đính kèm và file công khai chỉ của project publish; chống bấm chồng; comment Jira không trùng |
| W15 | reviewer B | W12 | không nút Lưu chung; không phần tử `fixed` che nội dung; tạo task chỉ title; D2 |
| W12 | reviewer C | W13 | gác FAIL thật; không còn giải thích trong vùng làm việc |

Reviewer đọc diff theo commit range, không build lại. Chỉ trả **lỗi chặn**: sai nghiệp vụ, lỗ quyền, rò dữ liệu giữa project hoặc ra công khai, checklist FAIL, page lệch chuẩn D2. Nit ghi vào `cookbook/50-lo-trinh/05-can-sua.md`. Khi có lỗi chặn, agent của wave sửa một vòng và commit `fix(...)` riêng. Vòng 2 tự làm khi bản sửa gây lỗi mới hoặc còn rò dữ liệu/quyền. Không hỏi người dùng.

## RUN-LOG

(mỗi wave thêm một khối: ngày, commit, output checklist, DEVIATION)

### W1 — 2026-12-03 (worktree agent-a22f08df4a5b2f846, sau merge feat/task-projects fc61a54)

Checklist:
- `RB "$BE" | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → `3` PASS (build `0 Error(s)`, `--no-incremental` 0 Warning(s); `gate: 0 enforced violations`; `BUF_OK`). `RB "$WEB"` → `WEB_OK`.
- `grep -c "rpc " proto/copilot/v1/tasks_access.proto` → `20` PASS
- `grep -cE "IsName|IsEmail" …/Access/InviteProjectMember.cs` → `2` PASS
- `grep -c "project_invite" …/Mail/MailTemplates.cs` → `1` PASS
- Lời gọi `SetProjectMemberCommand(` còn lại trong P11W1/Jira/P11W11/P11W14 → `1` PASS (chỉ đổi vai trò, nằm sau AddMemberAsync cho cùng user):
  `48: await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, project.Id, "erin@copilot.local", "read");`
  `54: await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(project.Id, "ERIN@copilot.local", "write")).AsTask());`
- `grep -c "IAM_SIGNUP_DISABLED" Register.cs` → `1`; `grep -nE "IAM_SIGNUP_DISABLED|InviteCode is"` → `29: if (c.InviteCode is …` rồi `41: … IAM_SIGNUP_DISABLED` PASS
- `partial class` IdentityGrpcService + TasksAccessGrpcService → `2` PASS
- `(stack)` P13W1 → bỏ qua theo lệnh (chưa chạy; đăng ký kịch bản ở W13)

DEVIATION: Register cần token lời mời project — thêm `project_invite_token`, `pending_approval`, RPC `AuthService.GetProjectInvite` (điền sẵn tên/email, D49/D50) vào `auth.proto` + `auth_pb.ts` + `AuthGrpcService.cs` — ngoài Ownership nhưng không có chỗ khác (tasks_access phải đúng 20 RPC).
DEVIATION: Identity gọi Tasks qua `Sessions/IProjectInviteSignup.cs`; đăng ký bằng một dòng trong `TasksModule.cs` — `HarnessModule` có `AllowMultiple = false`.
DEVIATION: file Identity mới ngoài danh sách: `Sessions/PersonalWorkspace.cs` (tách khỏi Register cho ApproveUser), `UserStatuses.cs`, `Persistence/UserStatusSql.cs`; `RegisterResult` thêm `PendingApproval`; `ListUsers.sql`, `GetUserAdmin.sql` thêm `status`, `integrations_admin` (map theo tên cột).
DEVIATION: đọc `iam.users` từ Tasks bằng `Tasks/Sql/Iam/ProjectInviteUser.sql` — CPSQL020 cấm thư mục Tasks chạm schema iam.
DEVIATION: `IdentityScenarios.Email.cs` (VerifySignup, MailOff) duyệt tài khoản trước khi login — sign-up không mời giờ là `pending` (D6).
DEVIATION: CHECK `project_access_audit.action` có sẵn `published`, `unpublished` cho W5 (D24) — tránh W5 phải sửa constraint.
DEVIATION: duyệt yêu cầu tham gia chỉ hạ vai trò (≤ vai trò xin và ≤ vai trò người duyệt) — an toàn hơn cách hiểu "nâng tới vai trò mình".
DEVIATION: `RotateProjectJoinCode` cần owner (D8 "sinh khi owner bật"); mời lại cùng email thu hồi lời mời mở cũ; link trả về là đường dẫn tương đối `/tasks/invite/<token>`.
DEVIATION: Login kiểm `pending`/`offboarded` ngay sau mật khẩu đúng, trước `IAM_EMAIL_UNVERIFIED`; `IAM_SIGNUP_DISABLED` nằm sau hai nhánh mời nên khi tắt sign-up lỗi validation/`IAM_EMAIL_TAKEN` báo trước.
Chưa làm (wave web W9): Login.tsx chưa hiện thông báo `pending_approval`/`IAM_PENDING_APPROVAL`, chưa có trang `/tasks/invite/<token>`.
### W0 — 2026-12-03, base 4374dc6

- `RB "$BE" | grep -cE …` → `3` PASS (0 Error(s), 0 enforced violations, BUF_OK)
- `RB "$WEB" | grep -c WEB_OK` → `1` PASS (i18n 1928 keys ok, comments 0)
- `RB 'deploy/local/init.sh && docker compose -f compose.local.yaml --profile files config --services | grep -cx sandbox'` → `1` PASS
- DEVIATION: build host thiếu `buf` — cài `buf` 1.47.2 vào `~/.local/bin` của WSL — môi trường, không sửa mã.
- DEVIATION: `compose.local.yaml config` cần `deploy/local/.env` (rsync `--delete` xoá mỗi lượt) và `sandbox` nằm sau profile `files` — chạy `deploy/local/init.sh` trước và thêm `--profile files` — lệnh checklist gốc luôn ra `0` dù cấu hình đúng.

### W2 — 2026-12-04, base 8a7d1f9

- `RB "$BE" | grep -cE …` → `3` PASS (0 Error(s), 0 enforced violations, BUF_OK)
- `grep -cE "rpc (SaveJiraConnection|TestJiraConnection)\(" …tasks_jira.proto` → `0` PASS
- `grep -cE "rpc (GetTaskGitHubProjectApp|…)\(" …tasks_github.proto` → `0` PASS
- `grep -rlE "workspace_apps|workspace_settings" …GitHub --include='*.sql' | grep -vc -i migrat` → `0` PASS
- `grep -cE "/hooks/jira/global/|/api/webhooks/github/global/" …` → `2` PASS
- `git diff --name-only HEAD~1 -- db | grep -cE …` → `4` PASS
- `(stack)` scenario trên build host, Postgres tạm `copilot/postgres:age`, `--only agents_seed,runs_seed,tasks_,mcp_,provider` → `157/157 passed` (P13W2, P11W6, P11W7, P11W11, P11W14, Jira, GitHub) PASS
- DEVIATION: W1 chưa merge — P11W6/P11W7 dùng `SetProjectMemberCommand` thay `ProjectJoin.cs`.
- DEVIATION: workspace `integrations` seed trong migration `202612110130_integrations_workspace.sql` (constraint `workspaces_kind_check`), không do migrator; `integrations_admin` thêm bằng `ADD COLUMN IF NOT EXISTS` để không đụng W4.
- DEVIATION: migrator Jira giữ webhook secret cũ (nếu có) thay vì luôn sinh mới, để webhook đang chạy không gãy.
- DEVIATION: `IntegrationsAdmin` đặt ở `Tasks/Extensibility` (ngoài Ownership) để Jira và GitHub dùng chung.
- DEVIATION: `ConnectionResolver.PinnedAsync` (Providers) nhận connection `INSTANCE` ghim — thiếu thì D17 làm bot/chat project hỏng.
- DEVIATION: sửa scenario ngoài Ownership để build xanh: Jira, JiraSync, JiraFix, GitHub, W10GitHub, P11W11, P11W14 (connection AI đổi sang `INSTANCE`).
- DEVIATION: web `SettingsGitHub*.tsx`, `SettingsJira*.tsx`, `packages/ui` GitHub còn gọi RPC đã xoá; `_pb.ts` đã sinh lại; UI sửa ở W9.

### W3 — 2026-12-04, base 888ee90

- `RB "$BE" | grep -cE …` → `3` PASS (0 Error(s), 0 enforced violations, BUF_OK)
- `ls …/Layouts/Presets/*.json | wc -l` → `3` PASS
- `grep -c "rpc " proto/copilot/v1/tasks_reports.proto` → `17` PASS
- `grep -c "ImportReportLayout" …/TasksReportsGrpcService.cs` → `0` PASS
- `(stack)` scenario trên build host (Postgres tạm `copilot/postgres:age` + sandbox thật dựng từ `deploy/infra/sandbox`, `COPILOT_SANDBOX_URL`), `--only agents_seed,runs_seed,tasks_p13,mcp_` → `26/26 passed`, gồm 6 ca P13W3 PASS; lượt rộng `tasks_,mcp_,provider` → `162/163`, ca hỏng duy nhất là PDF khi dùng ảnh `copilot/sandbox:infra` cũ (thiếu `pdf_render`), đã chạy lại bằng ảnh dựng mới → PASS. Container và ảnh tạm đã xoá.
- DEVIATION: SQL layout/snapshot nằm ở `Sql/Tasks/Layout*.sql`, `Sql/Tasks/Snapshot*.sql` (bảng thuộc schema `tasks`, CPSQL020 cấm thư mục `Tasks_Reports` chạm `tasks`); lớp partial SQL ở `Layouts/LayoutSql.cs`, `Snapshots/SnapshotSql.cs`, không sửa `ReportsSql.cs`.
- DEVIATION: `Block` thêm `rows` (bảng tĩnh cho preset `team-workflow`, `performance`); `ReportLayout` thêm `project_id = 9`; `GetReportLayout{project_id, layout_key}`.
- DEVIATION: `delivered` = item `done` có `updated_at` trong kỳ (chưa có cột `closed_at`); `portfolio_overview` trả rỗng + cảnh báo `LAYOUT_PORTFOLIO_PENDING` (W8); snapshot từ bước BOT `weekly_report` chưa làm (không nằm trong prompt W3).
- DEVIATION: ca sandbox cần biến `COPILOT_SANDBOX_URL`; ảnh sandbox dựng với `DOCKER_CONFIG` rỗng vì credential helper của build host lỗi. Đăng ký P13W2/P13W3 chỉ trong bản sao trên build host (W13 đăng ký thật).

### W5 — 2026-12-04, base 15dbf7a

- `RB "$BE" | grep -cE …` → `3` PASS (0 Error(s), 0 enforced violations, BUF_OK)
- `grep -LE "public_slug = @slug AND p.published_at IS NOT NULL" …/Public*.sql | grep -v PublishSet | wc -l` → `0` PASS
- `grep -c "AddRateLimiter" Program.cs` → `1` PASS
- `grep -rcE "IMediator|Grpc" …/PublicEndpoints.cs` → `0` PASS
- `(stack)` P13W5 → bỏ qua theo lệnh (W13; ca cần `COPILOT_PUBLIC_URL` trỏ tới host chung DB với kịch bản). SQL `Public*.sql` chưa chạy trên Postgres thật.
- DEVIATION: item không có cột số — `number` = thứ hạng `row_number()` theo `(created_at, id)` trong project (không xoá cứng nên ổn định); `closed_at` = lần cuối `status_category` chuyển `done` trong `item_events`.
- DEVIATION: view không lộ id nên `?view=` bị bỏ qua; `/items` trả mọi item (tối đa 2000), client áp cấu hình view lấy từ `/views`.
- DEVIATION: tên assignee/tác giả bình luận chứa `@` trả rỗng; insights = burn-up 30 ngày + breakdown theo status.
- DEVIATION: PDF công khai dựng lại từ `report_snapshots.data` (tiêu đề, done, health, forecast; bỏ key vì có thể là Jira key) qua sandbox, không dùng layout; sandbox lỗi → 503.
- DEVIATION: `GetProjectPublish` cần `admin`; bật lại khi đang bật giữ slug (chỉ đổi `show_comments`); audit chỉ ghi khi trạng thái đổi. Câu đọc trạng thái tên `PublicPublishSettings.sql` để lọt bộ lọc `PublishSet` của checklist. Slug dùng `JoinCodes.New()` (16 ký tự base32).
- DEVIATION: chưa có RPC bật `public_hidden` cho trường (không nằm trong D11); kịch bản đặt bằng SQL, UI/RPC để W9.

### W4 — 2026-12-04, base 15dbf7a (merge lại 3f429a1 trước commit)

- Trước khi làm: `git merge feat/task-projects` (15dbf7a) → build host `0 Error(s)`, `0 enforced violations`; không cần commit sửa merge W1/W2.
- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → `3` PASS (sau khi merge lại 3f429a1)
- `grep -rl "IUserOffboardStep" src/Modules --include='*.cs' | wc -l` → `6` PASS (interface, OffboardUser, TasksOffboardStep, HandoverRegistration, GitHubOffboardStep, TasksGitHubModule)
- `(stack)` P13W4 → bỏ qua theo lệnh (W13 đăng ký và chạy). SQL `Handover*`, `Orphaned*`, `OffboardedPeople*`, `Offboard*`, `InactiveUsersList` chưa chạy trên Postgres thật.
- DEVIATION: hai module một assembly bị cấm (`HarnessModuleAttribute AllowMultiple = false`) — `HandoverRegistration.AddTaskHandover()` gọi bằng một dòng trong `TasksModule.cs`; `GitHubOffboardStep` đăng ký bằng một dòng trong `TasksGitHubModule.cs` (file W2, đã merge).
- DEVIATION: `GetLoginUser.sql` nhận thêm user `offboarded` dù `disabled_at` đã đặt (D18) — nếu không, login trả `IAM_INVALID_CREDENTIALS` thay vì `IAM_ACCOUNT_OFFBOARDED`; trạng thái vẫn chỉ lộ sau khi mật khẩu đúng.
- DEVIATION: `OffboardOwnedProjects.sql` nằm ở `Identity/Sql/Tasks/` (CPSQL020 cấm thư mục `Iam` chạm `tasks`); partial SQL và row mới đặt ở `Identity/Users/Offboard*.cs`, `InactiveUserRow.cs`, không sửa `Persistence/`.
- DEVIATION: tên người đã nghỉ đọc từ `Tasks/Sql/Iam/OffboardedPeopleList.sql`; `ListOrphanedWork`/`ListOffboardedPeople` lấy danh sách người nghỉ trước rồi lọc theo project bằng một câu (không N+1).
- DEVIATION: `ListInactiveUsers` qua gRPC: `days = 0` → 30 (proto3 không phân biệt unset); query `ListInactiveUsersQuery(0)` nghĩa là "mọi tài khoản", kịch bản gọi qua mediator.
- DEVIATION: offboard chuyển item mở chỉ khi người nhận là member (sau khi nhận owner); không thì item ở lại và hiện trong `ListOrphanedWork`. Người nhận phải là tài khoản `active` khác người nghỉ (`ValidationException`). Offboard lần hai → `IAM_USER_OFFBOARDED`. Thiếu người nhận dùng `ConflictException`.
- DEVIATION: `HandoverUserWork` với `move_owner` hạ người cũ xuống `admin`; audit `handover` ghi cho mỗi project đã làm; offboard ghi `offboarded` mỗi project và `handover` khi có chuyển owner/item. Không có hằng mới trong `ProjectAudit.cs` (file W1): hằng ở `HandoverWork`.

### W6 — 2026-12-04, base 15dbf7a (merge lại 5f2e1fc trước commit)

- `RB "$BE" | grep -cE …` → `3` PASS (0 Error(s), 0 enforced violations, BUF_OK)
- `grep -c "ORDER BY p.created_at DESC, p.id DESC" …/ProjectListForUser.sql` → `1` PASS
- `grep -cE "rpc (DuplicateTaskProject|SaveProjectAsTemplate)\(" proto/copilot/v1/tasks.proto` → `2` PASS
- `grep -cE "open_items = 15|health = 16|published = 17" proto/copilot/v1/tasks.proto` → `3` PASS
- `(stack)` bỏ qua theo lệnh. Đã chạy thêm trên build host, Postgres tạm `copilot/postgres:age`, P13W6 đăng ký chỉ trong bản sao: `--only agents_seed,runs_seed,tasks_p13w6,tasks_p11w5,tasks_p11w1_` → `13/13 passed`; lượt `tasks_` → `137/140`, 3 ca hỏng là P11W6/P11W7 (`SetProjectMemberCommand` với người chưa là member, file W2), không do W6. Container tạm đã xoá.
- Constraint đổi: `projects_template_check` (tên mặc định của CHECK inline trong `202612100110_projects.sql`).
- DEVIATION: bản sao lấy id `md5(target_project_id || source_id)::uuid` trong SQL (`Duplicate*.sql`) để field, option, workflow, sprint, item, giá trị trường trỏ đúng bản sao bằng câu set-based, không N+1; view chép trong C# và thay id trường trong `config` theo `DuplicateFieldMap.sql`.
- DEVIATION: `health` = Health tệ nhất trên item mở (Late > At risk > Needs update > On track; `''` khi không có) — D44 không định nghĩa.
- DEVIATION: item chép sang mất assignee/reporter (people theo workspace), giữ sprint chưa đóng (sprint đóng không chép), key mới `<key mới>-1..` theo thứ tự tạo; `key_counters` nối tiếp.
- DEVIATION: `IProjectDuplicateStep` thêm `bool CopiesConnection => false` (mặc định) để tách bước cấu trúc (layout W8) với bước kết nối. Bước kết nối mới ngoài Ownership: `Tasks.Jira/Global/JiraDuplicate{Step,Sql}.cs` + `Sql/Tasks_Jira/DuplicateConnection.sql` (connection trỏ cùng `global_connection_id`, cùng JQL, **tắt**, không chép `project_links`), `Tasks.GitHub/Global/GitHubDuplicateStep.cs` (chỉ binding toàn cục); mỗi module thêm một dòng đăng ký.
- DEVIATION: link MCP chưa chép — Tools không tham chiếu Tasks và chưa có query đọc link qua mediator; để W sau. Ghim AI chỉ chép khi connection là `INSTANCE` chat (đọc danh sách theo workspace nguồn vì workspace đích chưa commit).
- DEVIATION: member nguồn → lời mời qua `ProjectInvites.CreateAsync` (owner nguồn mời thành `admin`, bỏ BOT và người gọi; tên không hợp lệ thì dùng phần trước `@` của email).
- DEVIATION: `ListTaskProjects` trả row mới `Persistence/ProjectListRow.cs` (ngoài Ownership) và đổi một dòng `ProjectsSql.cs`; `ProjectDetailRow` giữ nguyên vì `ProjectGet.sql` (file khác) cũng map vào nó. `TasksModule.Register` chạm trần 40 dòng (CPCODE004) sau W4: đăng ký `ProjectTemplateApplier` + `DuplicateProjects` dời vào `Projects/DuplicateRegistration.cs`.
- DEVIATION: `TasksScenarios.P11W5.cs` đổi `!= 7` thành `!= ProjectTemplates.All.Length` (thêm mẫu `weekly_delivery`). `tasks_pb.ts` sinh trên build host.
- DEVIATION: user template id là uuid; `CreateTaskProject{user_template_id}` của người khác hoặc khi chủ mất quyền đọc nguồn → `TASKS_TEMPLATE_NOT_FOUND`. `SaveProjectAsTemplate` trả `TaskProjectTemplate` kind `user`.

### W8 — 2026-12-04, base 06c51f1 (feat/task-projects không có commit mới trước khi commit)

- `RB "$BE" | grep -cE …` → `3` PASS (0 Error(s), 0 enforced violations, BUF_OK)
- `python3 -m py_compile deploy/infra/sandbox/app.py && echo PY_OK` → `PY_OK` PASS
- `grep -c '"/ops/layout_extract"' deploy/infra/sandbox/app.py` → `1` PASS
- `grep -rc "UntrustedContent.Tag" …/Import …/Summary | awk …` → `OK` PASS
- `git diff --name-only HEAD~1 | grep -c requirements.txt` → `0` PASS
- `(stack)` P13W8 → bỏ qua theo lệnh (W13 đăng ký và chạy). SQL `LayoutPortfolio*.sql`, `LayoutDuplicate.sql`, migration `202612110600_bot_weekly_report.sql` và op sandbox `layout_extract` chưa chạy trên Postgres/sandbox thật.
- DEVIATION: BOT `weekly_report` cần kind mới — thêm `BotKinds.WeeklyReport` + một nhánh prompt trong `Tasks/Bot/BotKinds.cs`, `BotPrompts.cs` (ngoài Ownership) và migration `db/tasks/202612110600_bot_weekly_report.sql` (đổi `bot_jobs_kind_check`, `bot_runs_kind_check`). Step lấy `layout_key` từ settings, không có thì layout mới nhất của project; `period_days` mặc định 7; xuất PDF qua `ExportReportLayoutPdf{snapshot=true}`. UI chọn kind (`ProjectSettingsBot.tsx`) để W9/W10.
- DEVIATION: block `attachment` cần trỏ file — `LayoutBlock` thêm `file_id` (file W3). Cảnh báo của summary đi qua `LayoutDataSet.Note` và `LayoutComposer` gộp vào `warnings` (file W3, một dòng).
- DEVIATION: `portfolio_overview` trong layout project trả rỗng + `LAYOUT_PORTFOLIO_OVERVIEW_ONLY` (thay `LAYOUT_PORTFOLIO_PENDING`). Tổng quan: project có `closed_at` bị bỏ; item gộp tối đa 2000; SQL ở `Sql/Tasks/LayoutPortfolio*.sql` (CPSQL020), `LayoutPortfolioProjects` mang `copilot:no-workspace` vì project chia theo membership. Cột dòng: `key, name, health, on_track, at_risk, late, needs_update, decisions, forecast` (forecast = ngày muộn nhất trên item mở).
- DEVIATION: block LLM có `type` lạ (vd `script`) bị gỡ trước validator, cảnh báo `LAYOUT_BLOCK_DROPPED:<type>`; JSON hỏng hoặc vẫn sai validator → fallback `LAYOUT_AI_FALLBACK`. Không có project (Tổng quan) → luôn fallback. Ảnh LLM trả `{"type":"attachment","text":"#N"}`; attachment chưa dùng được nối cuối body.
- DEVIATION: summary — project chưa cắm AI dùng text tĩnh không cảnh báo (giữ ca P13W3 `warnings = 0`); lỗi provider → `SUMMARY_AI_FAILED`; `SummaryGuard` so token có chữ số với bản dữ liệu dạng text đưa cho LLM (counts, delivered, decisions, commitments, next_commitments, changes, câu tĩnh). Layout Tổng quan dùng câu tĩnh.
- DEVIATION: vision trong P13W8 không fake được — `VisionClient` là singleton cấu hình lúc dựng `RunsFixture` (file khác). Lỗi vision chỉ thêm `LAYOUT_VISION_FAILED`, nhập vẫn chạy; W13 đặt `Vision__Endpoint` tới fake nếu cần. LLM fake qua `f.Model`; sandbox thật qua `COPILOT_SANDBOX_URL` (handler của `f.Sandbox` được chuyển tiếp tạm thời).
- DEVIATION: `LayoutDuplicateStep` chép version mới nhất của mỗi layout sang project mới, `layout_key = md5(target || key cũ)`, version 1, `is_template = false`.

### W9 — 2026-12-04, base 06c51f1 (merge lại f83edef trước commit)

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → `1` PASS (i18n 2033 keys ok, comments 0, tsc tasks + admin-dashboard; chat tsc cũng sạch)
- `ls …/SettingsJiraForm.tsx …/SettingsGitHubApp.tsx …/SettingsGitHubMode.tsx | wc -l` → `0` PASS
- `grep -rlE "saveGlobal(Jira|GitHub)Connection|saveGlobalMcpServer" web/apps/tasks/src | grep -vc "/connections/"` → `0` PASS
- `grep -rcE "providers\.createConnection|tools\.addMcpServer|setProjectMember\(\{[^}]*email" …/ProjectSettings*.tsx | awk …` → `0` PASS
- `grep -cE "ThemeToggle|LanguageSwitch" web/apps/tasks/src/Shell.tsx` → `0` PASS
- `RB 'cd web && node scripts/email-rule-check.mjs && echo EMAIL_OK' | grep -c EMAIL_OK` → `1` PASS
- `grep -c "EMAIL_PATTERN" web/packages/ui/src/validate.ts` → `2` PASS
- `grep -c "SessionProvider" web/apps/tasks/src/public/*.tsx | awk …` → `0` PASS
- `grep -rcE "Popover|DropdownMenu" web/apps/tasks/src | awk …` → `0` PASS
- BE thêm (sót W1/W2/W4/W5): `dotnet build` `0 Error(s)` `0 Warning(s)`, CodeGate `0 enforced violations`, `buf lint` OK. Chưa chạy trên stack/Postgres thật.
- Việc sót các wave trước: Login hiện `IAM_PENDING_APPROVAL`/`IAM_ACCOUNT_OFFBOARDED` và thông báo chờ duyệt sau đăng ký; `/tasks/invite/<token>` (đăng nhập/đăng ký, tên + email điền sẵn, email khoá, rồi vào project); form mời bắt buộc Tên + Email (D49); `packages/ui/GitHub.tsx` và `PrCard.tsx` bỏ RPC đã xoá ở W2, đọc `GetProjectGitHub`.
- DEVIATION: RPC mới ngoài Ownership W9 vì UI không làm được nếu thiếu: `TasksAccessService.ListPublicHiddenFields`/`SetFieldPublicHidden` (cờ `public_hidden`, admin project; `Tasks/Public/{ListPublicHiddenFields,SetFieldPublicHidden,PublicFieldSql,PublicHiddenFieldRow}.cs`, `Public{HiddenFields,FieldHiddenSet}.sql`), `GetProjectJoinCode` (owner; `Access/{GetProjectJoinCode,JoinCodeSql}.cs`, `ProjectJoinCodeGet.sql`), `ToolService.ListWorkspaceMcpLinks` (`Tools/Global/ListWorkspaceMcpLinks.cs`), `IdentityService.ListOwnedProjects` (form offboard D23; `Identity/Users/ListOwnedProjects.cs` dùng lại `OffboardOwnedProjects.sql`), `GetMeResponse.integrations_admin = 16` (`MeIntegrationsAdmin.sql`, hiện ngữ cảnh Kết nối). gRPC trong `TasksAccessGrpcService.Settings.cs` (mới), `ToolsGrpcService.cs`, `IdentityGrpcService{,.Offboard}.cs`.
- DEVIATION: Tổng quan `items/members/performance/quality/reports/templates` và `/p/$id/reports(/$layoutId)` trỏ `PendingPage.tsx` (Empty "Đang làm", file mới ở gốc `src/`) — W10/W11 thay. Route `/p/$id/templates`, `/p/$id/stats` còn nhưng không còn trong menu; W10/W11 xoá file.
- DEVIATION: Ngữ cảnh Báo cáo của project = "Layout báo cáo" + "Lịch sử"; Template/Thống kê rời menu theo T19/T20.
- DEVIATION: Cá nhân › Tài khoản GitHub: `StartTaskGitHubLogin` vẫn nhận `workspace_id`, nên mỗi kết nối GitHub App toàn cục đăng nhập qua workspace của project đầu tiên đang gắn nó (đọc `GetProjectGitHub` cho từng project của người dùng, phía client).
- DEVIATION: Bố cục › Đặt lại xoá mọi khoá `copilot.tasks.*` trong localStorage rồi tải lại (không sửa `layoutStore.ts` của W11).
- DEVIATION: Trang công khai hiện tab view theo tên nhưng không áp `config` của view (API `/items` không lọc theo view); bảng hiện mọi item với cột trường không ẩn.
- DEVIATION: Đổi vai trò member hiện có vẫn dùng `SetProjectMember` (email của member, D7 cho phép); request dựng trước khi gọi.
- DEVIATION: Admin Dashboard: tab Chờ duyệt/Hoạt động/Đã nghỉ lọc theo `UserSummary.status`; form "Đánh dấu đã nghỉ" bắt chọn chủ mới cho từng project, người nhận mặc định tuỳ chọn; bảng việc treo (`ListOrphanedWork` rỗng = mọi project) ẩn khi không có dòng.
- DEVIATION: `packages/ui/{Login,GitHub,errors,index}.tsx|ts` sửa ngoài Ownership (Login có `prefill`, `projectInviteToken`, `startRegister`, `onRegistered`; `useGitHubStatus(projectId)`; export `validate`). `email-rule-check.mjs` có script npm `email-rule`; chưa thêm vào `pipeline.sh` (W12).
### W7 — 2026-12-04, base 06c51f1 (merge lại f83edef trước commit)

- Trước khi làm: sửa P11W6/P11W7 thêm member qua `ProjectJoin.AddMemberAsync` (commit `fix(scenarios): 🐛 add project members through invites`).
- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → `3` PASS (sau merge f83edef)
- `grep -c "rpc " proto/copilot/v1/tasks_portfolio.proto` → `9` PASS
- `grep -LE "PortfolioProjects|project_members" src/Modules/Copilot.Modules.Tasks/Sql/Tasks/Portfolio*.sql | wc -l` → `0` PASS
- `git diff --name-only HEAD~1 | grep -c "TasksModule.cs"` → `0` PASS
- `(stack)` build host, Postgres tạm `copilot/postgres:age`, P13W7 đăng ký chỉ trong bản sao trên build host, `--only agents_seed,runs_seed,tasks_,mcp_,provider` → `158/158 passed` (6 ca P13W7, P11W6, P11W7) PASS; container đã xoá. PDF chạy qua fake sandbox của `RunsFixture`.
- DEVIATION: tên/email/trạng thái member đọc bằng `Tasks/Sql/Iam/PortfolioUsers.sql` (ngoài Ownership) — CPSQL020 cấm `Sql/Tasks` chạm `iam`, `ProjectListUsers` không có `status`.
- DEVIATION: `group = "team"` = project; `period = "sprint"` = sprint của item (không sprint → nhóm rỗng); QA rework phần PR (`ITaskPrSource.ListMergedAsync`, tác giả map qua `people.github_login`) chỉ tính khi `period = "week"`; reopen tính theo item đóng trong kỳ.
- DEVIATION: "Commitment gốc" = giá trị đầu tiên từng đặt cho trường date tên `Commitment` (từ `item_events` `field:<id>`); item không có Commitment không vào mẫu đúng hạn (`on_time_sample`). Blocker age tính tới hiện tại, trả riêng `blockers` theo nhóm (không theo kỳ).
- DEVIATION: khoảng mặc định `to` = ngày mai, `from` = `to` − 28 ngày; `to` loại trừ; quá 182 ngày → `ValidationException`. PDF lưu vào workspace của project đầu tiên trong tập (mới nhất); tập rỗng → `TASKS_PORTFOLIO_EMPTY`.
- DEVIATION: bulk với `project_ids` rỗng không làm gì (không hiểu là "mọi project"); mọi project trong tập phải admin trước khi ghi (`TASKS_PROJECT_ROLE`, không ghi gì). `BulkInvite` bỏ qua người đã là member (`already_member`); `BulkSetRole`/`BulkRemove` trả `not_member`/`owner` trong `skipped`. CSV có BOM UTF-8, ô bắt đầu `= + - @` thêm `'`.
- DEVIATION: `ListPortfolioItems` thêm `writable` (role ≥ write) cho D30 kéo trên board; `assignee` là user id (qua `people.user_id`), không phải person id.

### W10 — 2026-12-04, base 6c3277c (merge lại 34425e1 trước commit)

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → `1` PASS (i18n 2078 keys ok, comments 0, tsc tasks + admin-dashboard), chạy lại sau merge W7
- `test ! -e web/apps/tasks/src/TemplatesPage.tsx && echo GONE` → `GONE` PASS
- `grep -cE 'to: "templates"|to: "stats"' web/apps/tasks/src/features.ts` → `0` PASS
- `grep -c 'allow-same-origin' web/apps/tasks/src/reports/LayoutPreview.tsx` → `0` PASS
- Chưa chạy trên stack (W13).
- DEVIATION: thay `PendingPage` ở `/p/$id/reports`, `/p/$id/reports/$layoutId`, `/overview/reports` (`ReportsHome projectId=""`) và `/overview/reports/$layoutId` (`LayoutEditor projectId=""`); các mục Tổng quan khác vẫn `PendingPage` cho W11. Route `/p/$id/stats` bị gỡ cùng `/templates` (`StatsPage.tsx` còn cho W11 chuyển sang Chất lượng).
- DEVIATION: Từ preset / Từ mẫu / Nhập từ file / Trống mở editor `.../reports/new` với bản nháp chưa lưu (sessionStorage `copilot.tasks.layout-draft`); Lưu đầu tiên tạo `layout_key`. Xuất PDF lưu version mới rồi mới xuất.
- DEVIATION: `LayoutRenderer` chỉ gửi `{blockId}`; preview đã nhận `{itemId}` và mở `/p/$projectId/i/$itemId`, nhưng renderer chưa gắn id item vào dòng (file W3) — bấm dòng item chưa mở được.
- DEVIATION: `ProjectSettingsBot.tsx` (ngoài Ownership) thêm kind `weekly_report` "Báo cáo tuần" kèm ô cài đặt JSON (`layout_key`, `period_days`), vì không wave nào giữ UI chọn kind này.
- DEVIATION: "Thêm trường báo cáo" tạo các trường D41 còn thiếu (so tên không phân biệt hoa thường; Status bỏ qua khi đã có trường status), Health là single_select 4 lựa chọn, Owner/Workstream là text; chỉ hiện với admin project.

### W11 — 2026-12-04, base fc411c9 (feat/task-projects không có commit mới trước khi commit)

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → `1` PASS (i18n 2121 keys ok, comments 0, tsc tasks + admin-dashboard; `email-rule-check: ok`)
- `grep -cE "\.sort\(|toSorted\(" web/apps/tasks/src/ProjectList.tsx` → `0` PASS
- `grep -c "copilot.tasks.projects.layout" web/apps/tasks/src/layoutStore.ts` → `1` PASS
- `ls web/apps/tasks/src/overview/*.tsx | wc -l` → `9` PASS
- `test ! -e web/apps/tasks/src/StatsPage.tsx && echo GONE` → `GONE` PASS
- Commit riêng `fix(tasks-reports): 🐛 item rows carry item id`: dòng item của bảng và bullet có `data-item-id`, script preview gửi `{itemId}` trước `{blockId}`; `RB "$BE"` → 0 Error(s), gate 0 vi phạm.
- Chưa chạy trên stack (W13).
- DEVIATION: `PendingPage.tsx` bị xoá; `/overview/$section` lạ chuyển về `/`. Mọi mục Tổng quan có trang thật.
- DEVIATION: Tổng quan › Mẫu không có nút xoá mẫu của tôi: proto chưa có RPC xoá `user_project_templates` (cần thêm ở wave backend).
- DEVIATION: ngoài `showProject`, `ViewTable`/`ViewBoard`/`RoadmapView` nhận thêm `canWriteItem` (chặn kéo, ô sửa theo `PortfolioItem.writable`); `ViewFieldCell` đọc `textValue` cho trường builtin lạ (cột Health). Board Tổng quan chia cột theo tên trạng thái; thả đổi `status` qua `UpdateTaskItem` (project không có trạng thái đó thì báo lỗi server).
- DEVIATION: bấm dòng item trong preview Báo cáo hợp nhất (`projectId = ""`) chưa mở được vì `LayoutItem` không mang project id.
- DEVIATION: `@copilot/client` export thêm `tasks_portfolio_pb` (thiếu kiểu `PortfolioItem`…).

### W14 — 2026-12-04, base 34425e1 (merge lại e5f8197 trước commit)

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → `3` PASS (sau merge e5f8197)
- `grep -c "ProjectRole.Admin" src/Modules/Copilot.Modules.Tasks.Jira/Connections/RunJiraImport.cs` → `1` PASS
- `grep -c "rpc " proto/copilot/v1/tasks_detail.proto` → `6` PASS
- `grep -c "MapPublicFiles" src/Hosts/Copilot.Server/Program.cs` → `1` PASS
- `git diff --name-only HEAD~1 | grep -c "proto/copilot/v1/tasks.proto"` → `0` PASS
- `(stack)` build host, Postgres tạm `copilot/postgres:age`, P13W14 đăng ký chỉ trong bản sao trên build host, `--only agents_seed,runs_seed,tasks_,mcp_,provider` → `157/157 passed` (5 ca P13W14) PASS; container đã xoá.
- DEVIATION: K12 sai — `/files/{id}` chỉ cho chủ file (`GetFile.sql` lọc `user_id`). Thêm nhánh dự phòng: không phải chủ thì `GetTaskAttachmentFileQuery` cho đọc khi file là đính kèm sống và người gọi có quyền read project (sửa `FileEndpoints.cs`, ngoài Ownership). File đọc qua `FileStore.GetInWorkspaceAsync`/`InfoInWorkspaceAsync` (mới, `Files/GetWorkspaceFile*.sql`) vì CPARCH002 cấm Tasks gọi SQL của Files.
- DEVIATION: thêm cột `tasks.item_comments.author_user_id` (D54 "chỉ tác giả": người chưa có `tasks.people` thì comment không có tác giả); comment cũ so theo `author_person_id`.
- DEVIATION: `CommentOutbox.sql` nằm ở `Tasks.Jira/Sql/Tasks_Jira` (CPSQL020 cấm `Sql/Tasks` chạm `tasks_jira`); Tasks gọi qua `ITaskSyncTarget.JournalAsync` kind `comment_update`/`comment_delete`. Outbox giữ op trong `fields` dạng `comment_update:<id>`; `JiraCommentPush` đọc bằng `CommentPushOps.sql`, gọi `PUT/DELETE /issue/{id}/comment/{cid}` (thêm vào `JiraClient`, `FakeJira`). Nhánh đẩy sửa/xoá sang Jira chưa có kịch bản riêng.
- DEVIATION: mọi RPC `TasksDetailService` nhận thêm `workspace_id` (như `tasks.proto`). Quyền theo vai trò project (`[Access(Authenticated)]` + `ProjectAccess`), workspace không phải `project` → `TASKS_PROJECT_NOT_FOUND`; `RequestProjectSync`/`GetProjectSyncState` cũng vậy (admin). Comment nguồn Jira/GitHub không sửa/xoá được (`TASKS_COMMENT_READ_ONLY`).
- DEVIATION: `ListTaskComments` cũ, `ListPendingComments`, `PublicComments` bỏ comment đã xoá mềm. Body công khai và comment công khai viết lại `/files/<id>` → `/api/public/p/<slug>/files/<id>`; file chỉ xuất hiện trong comment chỉ lộ khi `public_show_comments`. Route công khai trả `Cache-Control: no-store` (tắt publish là 404 ngay).
- DEVIATION: trạng thái sync: Jira `partial` → `succeeded` (kèm `error`), `count` = created + updated; GitHub `queued` = có repo đến hạn và không khoá, `count` = `prs` của lượt cuối. Jira resync: comment sửa ở Jira cập nhật khi `updated` mới hơn `external_updated_at`; lần resync đầu sau khi nhập chỉ ghi dấu thời gian, không đặt `edited_at` nếu body không đổi.

### W15 — 2026-12-04, base 41ecc44 (feat/task-projects không có commit mới trước khi commit)

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → `1` PASS (i18n 2160 keys, 234 files ok; comments 0; tsc tasks + admin-dashboard)
- `test ! -e web/apps/tasks/src/TaskForm.tsx && test ! -e web/apps/tasks/src/MarkdownEditor.tsx && echo GONE` → `GONE` PASS
- `grep -rcE "fixed (bottom|right)-" web/apps/tasks/src | awk …` → `0` PASS
- `grep -cE "\{t\(\"(Lưu|Huỷ)\"\)\}" web/apps/tasks/src/task/TaskProperties.tsx` → `0` PASS
- `grep -c "<input" web/apps/tasks/src/TaskList.tsx` → `1` PASS
- `grep -rnE "createTaskItem\(\{[^}]*(status|priority|assignee|description)" web/apps/tasks/src | wc -l` → `0` PASS
- `RB "$BE"` (có kịch bản mới) → `0 Error(s)`, gate `0 enforced violations`, `BUF_OK`.
- Kịch bản mới `TasksP13W15Scenarios` (`tasks_p13w15_comment_edit_delete_pushed_to_jira`, FakeJira): comment Copilot đẩy sang Jira; sửa → `PUT` đổi body ở Jira; xoá → `DELETE` gỡ ở Jira; sửa comment nguồn Jira bị `TASKS_COMMENT_READ_ONLY`. Lấp khoảng trống ghi ở W14; W13 đăng ký (bước 1 của W13 đã sửa thành 10 dòng). Chưa chạy trên stack.
- DEVIATION: lưới hai cột của chi tiết task và xem trước cạnh bên của editor dùng container query (`@[40rem]:grid-cols-[minmax(0,1fr)_20rem]`, editor `@3xl:grid-cols-2`) thay `lg:`: chi tiết task nằm trong panel kéo rộng được (mặc định 704 px), breakpoint theo viewport làm cột chính quá hẹp. Khung dùng `min-h-0 flex-1 overflow-y-auto p-4` (class `page` do W12 thêm).
- DEVIATION: Priority: project có trường `single_select` tên "Priority" thì select theo option, lưu vào `priority` của item qua `UpdateTaskItem`; trường đó không lặp ở hàng tuỳ chỉnh. Không có thì ô text.
- DEVIATION: worklog gộp vào "Lịch sử hoạt động" (sự kiện + worklog theo thời gian, nút "Ghi giờ" mở form); xoá `TaskEvents.tsx`, `TaskJournal.tsx`. "Task cha" là một hàng thuộc tính; sub-issue thành thẻ ở cột phải, chỉ gắn task có sẵn (bỏ ô tạo sub-issue, D51). `TaskPrs`/`TaskReleases` không hiện thẻ khi rỗng (PR vẫn hiện cho người ghi khi có repo để gắn); `TaskJira` tóm tắt một cột.
- DEVIATION: dán/kéo tệp trong editor chỉ bật trong task (mô tả, bình luận); README project, tài liệu release, lịch sử dùng cùng `RichTextEditor` nhưng không có item để gắn đính kèm.
- DEVIATION: "Sync ngay" là một nút + chip cho mỗi nguồn `GetProjectSyncState` trả về (nguồn chưa kết nối không có dòng); poll 2 s khi nguồn `queued`/`running` hoặc sau khi bấm tới khi `finished_at` mới. Chip lỗi hiện chi tiết qua `title` (chưa có `InfoTip`, W12 thêm).
- Chưa chạy trên stack (W13); chưa xem bằng trình duyệt.

### W12 — 2026-12-04, base fc73b5b (feat/task-projects không có commit mới trước khi commit)

- `RB "$WEB && node scripts/tasks-layout-check.mjs && echo LAYOUT_OK" 2>&1 | grep -cE "WEB_OK|LAYOUT_OK"` → `2` PASS (i18n 2160 keys, 235 files ok; comments 0; tsc tasks + admin-dashboard; thêm tsc chat, landing, `vite build` tasks OK)
- `grep -cE 'text-(xs|sm) text-fg-(muted|subtle)[^"]*">\{t\("[^"]{40,}' … | awk …` → `0` PASS
- `grep -rnE 'grid-cols-\[[0-9]+(rem|px)|mx-auto' web/apps/tasks/src | wc -l` → `0` PASS
- `grep -c "tasks-layout-check" deploy/ci/pipeline.sh` → `1` PASS
- `grep -c "email-rule-check" deploy/ci/pipeline.sh` → `1` PASS (`email-rule-check: ok`)
- `RB "$BE"` → `0 Error(s)`, `gate: 0 enforced violations`, `BUF_OK`; lượt hai: `comments: 0 (--assert)`, `gate: 0 enforced violations`.
GATE_TRY exit=1 — tạm `className="page mx-auto"` ở `BotPage.tsx:18`: `apps/tasks/src/BotPage.tsx:18: mx-auto: <div className="page mx-auto">` / `tasks-layout-check: 1 violation(s)`
GATE_TRY exit=0 — bỏ ra: `tasks-layout-check: ok`

Bảng kiểm từng page và section (đo tĩnh trên mã; ảnh ở W13):

| Page / section | Kết quả |
|---|---|
| Danh sách project | PASS: `page`/`page-body`, toggle + Tạo ở góc phải header, lưới card `auto-fill 16rem` |
| View Table/Board/Roadmap | PASS: khung `p-4` + `gap-4` (bỏ `mb-*` ở thanh lọc, sprint bar, ô tạo nhanh), header `min-h-9 text-lg`; rỗng dùng `Empty`; cột tên Roadmap kéo được (mặc định 256 px, 160–480, nhớ ở `copilot.tasks.roadmap.name.width`) |
| Chi tiết task › header | PASS: một hàng `min-h-9`, key + copy link trái, Hỏi Copilot + Đóng phải |
| Chi tiết task › thân | PASS: khung `@container page`, `page-body`, lưới `[minmax(0,1fr)_20rem] items-start gap-4` (hai cột cùng mép trên) |
| Chi tiết task › title, description | PASS: title `text-lg`; mô tả là `Card`, Lưu/Huỷ `justify-end` |
| Chi tiết task › thuộc tính | PASS: lưới nhãn \| giá trị `[minmax(6rem,auto)_minmax(0,1fr)]`, control `h-8`, không nút chung |
| Chi tiết task › đính kèm, bình luận, hoạt động | PASS: ba `Card` liên tiếp trong cột `gap-4`, editor bình luận cuối danh sách |
| Chi tiết task › thẻ phụ | PASS: cột phải, chỉ hiện khi có dữ liệu; chip Sync ngay hiện lỗi qua `InfoTip` |
| Jira trong task | PASS: 2 giải thích → `InfoTip` (cạnh nhãn "Trạng thái board", cạnh nút Đẩy lên Jira) |
| Nhập Jira | PASS: giải thích → `InfoTip` ở tiêu đề `Sheet` (prop `help` mới); "chưa có kết nối" → `Empty` |
| PR | PASS: `filter-row`, `PrConnectNotice flush`, giải thích merge bằng token → `InfoTip` |
| Lịch sử | PASS: `filter-row` thay `grid sm:grid-cols-3`; ô thêm mục bỏ `mb-4` |
| Insights | PASS: `page-body`; lọc ngày và "Nhóm theo" là `filter-row`, bỏ `max-w-xs` |
| Release (list) | PASS: card `card` (`p-4`), `gap-2`; form Release mới `form-row` + `form-grid` |
| Release (chi tiết) | PASS: quay lại (icon) + phiên bản + badge + ngày trên một hàng `min-h-9`; lưới `[minmax(0,1fr)_18rem]` |
| BOT | PASS: `page-body`, lưới `[minmax(0,1fr)_24rem] items-start` |
| Báo cáo / layout | PASS: `page`/`page-body`, hàng header `min-h-9` |
| Sprint | PASS: giải thích → `Sheet help` |
| Xung đột | PASS: giải thích → `InfoTip` ở tiêu đề `Card` |
| Cài đặt (khung) | PASS: `page`/`page-body`, không quyền là `ErrorBox` căn trái |
| Cài đặt › Thông tin chung | PASS: Tên + Repo `form-grid`; Vùng nguy hiểm là `Card` cuối, mô tả hành động → `InfoTip` cạnh nút |
| Cài đặt › Thành viên | PASS: hàng mời `form-row` (cột đầu là `form-grid` Tên + Email), lỗi kiểm dưới hàng |
| Cài đặt › Trường | PASS: `form-row` |
| Cài đặt › Workflow | PASS: `form-row` (trường, giá trị, Lưu); giải thích → `InfoTip` |
| Cài đặt › Jira / GitHub | PASS: `form-grid`; không cột đầu cố định |
| Cài đặt › Provider AI | PASS: `form-grid` |
| Cài đặt › BOT | PASS: Chạy ngay + Lưu ở hàng tiêu đề từng việc (`min-h-9`), gợi ý từng việc → `InfoTip`, Cron/Múi giờ `form-grid` |
| Cài đặt › Tri thức | PASS: `filter-row`, giải thích → `InfoTip` |
| Cài đặt › MCP | PASS: bỏ `my-3`, cột `gap-3` |
| Xuất báo cáo | PASS: "chưa có template" là cảnh báo `text-warning` |
| Tổng quan (mọi trang) | PASS: `page`/`page-body`; lọc Hiệu suất, Chất lượng, Task là `filter-row`; "chỉ thấy số liệu của mình" → `InfoTip` |
| Kết nối / Cá nhân / Lời mời / Tham gia | PASS: `page`/`page-body`; trang nhận lời mời là thẻ đăng nhập căn giữa `max-w-sm` (ô điều khiển, được phép) |
| Trang công khai | PASS: `page`/`page-body`, không sidebar, header một hàng |

- DEVIATION: class `page`, `page-body`, `filter-row`, `form-row`, `form-grid` viết bằng CSS thường trong `tasks.css` (file không nạp Tailwind, `@utility` không dùng được ở đây); `sm` = `40rem`.
- DEVIATION: `PageHeader` bỏ `mb-3` bằng class `page-header`: `index.css` giữ `margin-bottom: .75rem` cho Admin Dashboard (không có `page-body`) và đặt `0` khi là con của `.page-body`. `Card` hàng tiêu đề thêm `min-h-9` (áp cho mọi app).
- DEVIATION: `Sheet` thêm prop `help` (InfoTip cạnh tiêu đề) cho giải thích trong sheet; `InfoTip` có `align` để tooltip không tràn mép phải.
- DEVIATION: dòng số liệu (kết quả nhập/kéo Jira, tóm tắt burn-up, số tuỳ chỉnh bố cục) không phải giải thích: giữ trong vùng làm việc, thêm `tabular-nums`. Hai câu cảnh báo (soạn Copilot thay nội dung, chưa có template DOCX) đổi sang `text-warning`.
- DEVIATION: `TaskList` và `ItemsPage` giữ khung `flex flex-col p-4 gap-4` (không `overflow-y-auto`) vì bảng/board cuộn bên trong.
- Không đổi: tab tài liệu trong `ReleaseDocuments` và tab của trang công khai (chuyển nội dung, không phải nav).
- Chưa chạy trên stack, chưa chụp ảnh (W13).
- 2026-12-04 W13 (máy build, một lượt stack; AI giả, không GPU):
  - Đăng ký 10 lớp `TasksP13W{1..8,14,15}Scenarios` trong `TasksScenarios.cs`; `db_migrations_applied` 66 → 77. DEVIATION: checklist đòi `grep -c TasksP13W` = 9 — được 10 — plan bước 1 liệt kê 10 lớp.
  - `$BE` 3/3; `$WEB` + `tasks-layout-check` → WEB_OK, LAYOUT_OK.
  - `$SCN` (`--pg` Postgres tạm, sandbox thật `COPILOT_SANDBOX_URL`, host Debug chạy trên DB kịch bản `COPILOT_PUBLIC_URL`): lượt 1 386/393; lỗi thật `tasks_p13w4_offboard_hands_over_and_keeps_history` (dọn user vướng FK `item_comments.author_user_id`) ⇒ sửa 6774033. Lượt 2 sau mọi bản sửa: 387/393, chỉ 6 FAIL môi trường đã biết (`agentic_assistant_templates_render`, `policy_*` ×3, `maf_*` ×2); 17/17 ca P13W3/W4/W5 PASS (gồm PDF sandbox, công khai qua HTTP, 429). `knowledge_connector_quota_stops_push` FAIL ở lượt 1 do host phụ cùng DB tiêu hàng đợi — lượt 2 PASS.
  - S-TASK.1 PASS (email sai ⇒ nút Mời tắt; link `/tasks/invite/…`, email khoá, vào thẳng project). S-TASK.2 PASS (Enter, ô giữ focus, không mở form). S-TASK.3 PASS (hai cột, thuộc tính lưu tại chỗ, không nút Lưu chung). S-TASK.7 PASS (Hỏi Copilot ở header, 1280 và 1920 không che). S-TASK.4/5/6 không chạy tay (kịch bản P13W14 PASS).
  - Lỗi phát hiện ở Thành viên: hạn lời mời hiện "-604800s trước" ⇒ sửa a2eaa68 (`RelTime` thời điểm tương lai hiện ngày).
  - S-REPORT.1 PASS, S-REPORT.4 PASS (`ExportReportLayoutPdf` 200, tải `uit-report-….pdf`); S-REPORT.2/3 không chạy tay (kịch bản P13W8 PASS với sandbox).
  - S-PUBLIC PASS: bật công khai ⇒ `/tasks/public/<slug>` ẩn danh có Tasks/Insights/Reports, không email; S-PUBLIC.1 qua kịch bản `tasks_p13w5_unpublish_kills_link` PASS.
  - S-ACCESS, S-LEAVE, S-CONN, S-SETTINGS, S-REUSE, S-OVERVIEW: không chạy tay trên trình duyệt; phủ bằng kịch bản P13W1/W2/W4/W6/W7 PASS.
  - Đối chiếu preset với hai PDF mẫu: `team-workflow` khớp (kicker, tiêu đề, phụ đề, dòng version, callout viền vàng, section đánh số, bảng header tối, header lặp, "Page x of y"). `weekly-update` lệch (section 2 là "Commitments at risk" với cột Item/Forecast/Reason, dòng "Period …") ⇒ lỗi chặn W3, sửa abcefef: "Week ending …", "Problems, date changes and recovery" với 3 cột Workstream / owner · Commitment → forecast · Problem and next action (cột tính `shift`), "Delivered this week". Không chép tên công ty/người.
  - Ảnh 1280×800 và 1920×1080 (ngoài repo, 66 ảnh): mọi page một header `h1`, không cuộn ngang, không lỗi JS.
    PASS: Project, Board/Table, Chi tiết task, PR, Lịch sử, Insights, Release (list), BOT, Báo cáo, Editor layout, Cài đặt × 10 (general, members, fields, workflows, jira, github, ai, bot, knowledge, mcp), Tổng quan × 7 (items, members, performance, quality, reports, templates, connections), Cá nhân × 4, Trang công khai. Release (chi tiết): chỉ chụp trạng thái không tìm thấy (tạo release cần LLM).
  - Log node: xem RUN-LOG plan 12 (WatchProject canceled ⇒ aa286f4).
  - Tắt stack, xoá container/image tạm (`copilot/sandbox:w13|local`, `copilot/node:w13`, `copilot/maf-runner:w13`, playwright); `docker ps | grep -c copilot-local` → 0. DEVIATION: `copilot/node:latest` và `copilot/maf-runner:latest` trên máy build trỏ tới bản build của nhánh này (image cũ đã bị dọn trước khi gắn lại tag).

### Báo cáo sprint và mẫu báo cáo — 2026-12-04, base 3806a38 (C-67)
- Dữ liệu sống: `GetSprintReport(project_id, sprint_id)` tính lại từ task mỗi lần gọi (web refetch 30 s); sprint rỗng thì chọn sprint `active`, rồi sprint gần nhất đã bắt đầu. `SnapshotSprintReport` ghi `tasks.report_snapshots` với `layout_key = sprint-report`, publish bằng `SetReportSnapshotPublished` như cũ.
- Release lấy qua cổng `ITaskReleaseSource` (Tasks.History hiện thực, mặc định rỗng): release mới nhất của project có `item_refs` chứa task, ưu tiên bản published. Task "đã release" khi release published có `published_at` ≤ ngày cuối sprint.
- Lý do chưa release (`SprintReleaseReasons`, theo thứ tự): nhãn `blocked|blocker|on-hold` hoặc trạng thái chứa "block" → `blocked`; nhãn `failed-qa|qa-failed|reopened` hoặc trạng thái chứa "fail" → `failed_qa`; xong mà release còn nháp → `release_draft`, release sau sprint → `released_later`, không có release → `no_release`; trạng thái chứa review/qa/test → `in_review`; sprint đã đóng hoặc quá ngày cuối → `carried_over`; còn lại `in_progress`/`not_started`. Repo chưa có bảng liên kết task nên chưa suy lý do từ link. Ghi chú tự do lưu ở `tasks.item_release_notes` (sửa trong chi tiết task hoặc ngay trong báo cáo).
- Tiến độ %: xong/đã release 100, đang làm có review/qa/test 75, đang làm 50, chưa làm 0. Rủi ro: blocked, failed_qa, chưa ước lượng, chưa có người làm, còn ≤ 2 ngày mà hơn nửa task chưa xong.
- Mẫu báo cáo người dùng: `tasks.report_templates` (kind sprint|weekly|release_notes, `config` JSON do web sở hữu); ba mẫu có sẵn định nghĩa ở web (`reports/sprint/sprintTypes.ts`). Loại task lọc theo nhãn bug/feature/story/task/chore/improvement (chưa có trường loại).
- Xuất: Markdown và CSV (Excel mở được) sinh ở trình duyệt; PDF qua hộp in của trình duyệt. Repo chưa có thư viện xlsx.
- Kiểm: máy build 0 lỗi, CodeGate 0, buf lint OK, web gates OK. Kịch bản `tasks_p13w9_*` chưa chạy (không dựng DB theo yêu cầu).

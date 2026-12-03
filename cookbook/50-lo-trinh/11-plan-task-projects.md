# PLAN-task-projects — `/tasks/` thành "GitHub Projects" của riêng mình

## Mục tiêu

`/tasks/` trở thành một "GitHub Projects" của riêng mình. Người dùng cuối tự làm mọi thứ trong `/tasks/`, không qua Admin Dashboard, không có màn "chưa bật".

| # | Mục đích (nguyên văn người dùng, rút gọn) | Wave |
|---|---|---|
| M1 | Tạo project: mẫu Team planning, Kanban, Feature release, Bug tracker; tạo trống theo view Table, Board, Roadmap; mẫu tạo sẵn trường và view (Team planning có Status, Iteration, Estimate) | W1, W5, W10 |
| M2 | Cấu hình project: tên, repo mặc định, mô tả ngắn, README; Manage access (đọc/ghi/admin theo project); Fields (Status, Iteration, number, date, text, single select; mặc định Status và Sub-issues progress); Workflows (item mới vào Todo, PR merge thì Done); Jira và key GitHub theo từng project | W1, W2, W4, W6a, W6b, W10 |
| M3 | View Table, Board, Roadmap trên cùng dữ liệu; sprint là trường Iteration (thường 2 tuần) | W2, W3, W11 |
| M4 | Task là item của project: PR, worklog, bình luận, người làm, lịch sử, release chứa nó; trạng thái board tách khỏi Jira, người dùng tự kéo trạng thái Jira và tự chọn transition để đẩy | W2, W11 (dùng lại phần đã có) |
| M5 | Insights: burn-up, tiến độ theo sprint, thống kê theo trường và theo người; **xuất được báo cáo** | W7, W9, W12 |
| M6 | Release tự viết ba tài liệu (thay đổi, hướng dẫn sử dụng, bảng ghi nhớ); Copilot soạn từ PR, Jira, dữ liệu dev nhập; người dùng sửa nháp rồi publish | W8, W12 |
| M7 | Báo cáo sprint/roadmap ra PDF theo template DOCX cắt section (đã có) | W9, W12 |

## Khảo sát (số liệu có nguồn, đo 2026-12-03 trên `feat/task-projects` @ `9e33a79`)

### Đã có (PR #27, #28, #29)

| Khối | Bằng chứng |
|---|---|
| 6 module | `ls src/Modules \| grep -i task` → `Copilot.Modules.Tasks`, `.GitHub`, `.History`, `.Jira`, `.Quality`, `.Reports`; khai ở `modules.json:15-20` |
| 6 schema, 15 migration | `ls db/tasks*` → `db/tasks` 4 file (mới nhất `202612072000_sprints.sql`), `db/tasks_github` 3, `db/tasks_history` 3 (mới nhất `202612072300_release_items.sql`), `db/tasks_jira` 4, `db/tasks_quality` 1, `db/tasks_reports` 1 |
| 6 proto | `proto/copilot/v1/tasks.proto` (18 rpc, `:11-31`), `tasks_github.proto` (16 rpc), `tasks_history.proto` (12 rpc), `tasks_jira.proto` (12 rpc), `tasks_quality.proto` (4 rpc), `tasks_reports.proto` (6 rpc) |
| gRPC | `src/Channels/Copilot.Channels.Connect/Tasks*GrpcService.cs` (6 file), map ở `ConnectModule.cs:40-44` |
| Web | `web/apps/tasks/src` 49 file; mục nav `features.ts:9-16` (Task, PR, Lịch sử, Release, Template, Thống kê, Cài đặt) |
| Kịch bản | `tools/Copilot.Scenarios/TasksScenarios*.cs` 24 file, đăng ký từng dòng ở `TasksScenarios.cs:21-22` (`TasksW11SettingsScenarios`, `TasksW12DefaultsScenarios`) |
| Quyền | `src/Modules/Copilot.Modules.Identity/Access/Permissions.cs:11` (`tasks.read`, `tasks.write`, `tasks.admin`, `tasks.merge`, `tasks.quality.read`); cấp ở `db/iam/202612031010_tasks_permissions.sql` (admin: read/write/admin/quality.read; developer, member: read/write) |
| Plan cũ | `cookbook/50-lo-trinh/10-plan-quan-ly-task.md` D1–D37 (`:150-187`); quyết định cuối sổ là C-62 (`cookbook/00-tong-quan/03-quyet-dinh.md:68`) |
| Tài liệu | `cookbook/20-kien-truc/13-quan-ly-task.md` (246 dòng, mục 1–10), `cookbook/30-ui/04-trang-task.md` (147 dòng) |
| Lint plan | `kn-plan-lint` có ở `/Users/raiden/Workspace/knowledge/tools/plan-lint/bin/kn-plan-lint` |

### Theo từng mục đích: dùng lại / phải đổi / làm mới

**M1 Tạo project**
- Dùng lại: bảng `tasks.projects` (`db/tasks/202612031000_tasks.sql:6-12`: `id, workspace_id, key, name, created_at, updated_at`), `ListTaskProjects` (`src/Modules/Copilot.Modules.Tasks/Projects/ListTaskProjects.cs:9`, `tasks.read`).
- Phải đổi: project hiện chỉ sinh ngầm khi nhập Jira (`Sql/Tasks/EnsureProject.sql:3`, gọi từ `Items/TaskDirectory.cs` và `Tasks.Jira/Sync/JiraIssueSync.cs`); không có RPC tạo project (`proto/copilot/v1/tasks.proto:12` chỉ `ListTaskProjects`); `TaskProject` chỉ có `id, key, name, updated_at` (`tasks.proto:34-39`).
- Làm mới: `CreateTaskProject` theo mẫu hoặc trống theo view; bộ mẫu dựng sẵn.

**M2 Cấu hình project**
- Dùng lại: `SecretBox` niêm phong bí mật (D11 plan 10), lớp kết nối Jira (`tasks_jira.connections`, `db/tasks_jira/202612032000_tasks_jira.sql:7-35`), `tasks_jira.project_links` (`:37`), chế độ GitHub token/App (`db/tasks_github/202612072200_github_modes.sql:11-22`), repo (`db/tasks_github/202612032200_github.sql:27-45`).
- Phải đổi: Jira theo workspace (`connections.workspace_id`, `UNIQUE (workspace_id, name)`), GitHub theo workspace (`tasks_github.workspace_settings` PK `workspace_id`), quyền theo vai workspace (`db/iam/202612031010_tasks_permissions.sql`), bật/tắt theo workspace (`tasks.feature_policies`, `db/tasks/202612031000_tasks.sql:118-124`; mọi handler gọi `RequireEnabledAsync`, ví dụ `Journal/AddTaskComment.cs:18`). Web có màn `SettingsFeatureOff.tsx` (màn "chưa bật").
- Làm mới: mô tả ngắn, README, repo mặc định; thành viên project và vai `read/write/admin`; trường tuỳ chỉnh; workflow.

**M3 View**
- Dùng lại: danh sách `TaskList.tsx` (`TasksPage.tsx:1,11`), cột board `BoardColumn.tsx`, `BoardCard.tsx`; sprint `tasks.sprints` (`db/tasks/202612072000_sprints.sql`, `name, starts_on, ends_on, state planned/active/closed`, `items.sprint_id`), UI `SprintBar.tsx`, `SprintSelect.tsx`, `SprintSheet.tsx`.
- Phải đổi: sprint là bảng riêng, không thuộc trường nào; `project_id` của sprint cho phép NULL (thuộc workspace).
- Làm mới: view lưu được (layout, nhóm, lọc, sắp, cột), Roadmap.

**M4 Task là item**
- Dùng lại toàn bộ: `tasks.items` (`db/tasks/202612031000_tasks.sql:40-59`), sự kiện `item_events` (`:71`), bình luận (`:87`), worklog (`:102`, thêm `note` ở `202612060900_worklog_note.sql`), PR `tasks_github.item_prs`, release chứa task `ListTaskItemReleases` (`tasks_history.proto:29`, index `db/tasks_history/202612072300_release_items.sql`), trạng thái Jira tách (`db/tasks_jira/202612072100_link_jira_status.sql:4-7`, rpc `PullJiraStatus`, `ListJiraTransitions`, `PushJiraStatus` ở `tasks_jira.proto:25-32`; UI `TaskJira.tsx:52` "Trạng thái board").
- Phải đổi: `items.project_id` cho phép NULL (`:43`); `items.status` là chuỗi tự do 1–60 ký tự (`Items/ItemRules.cs:44`), không gắn danh sách lựa chọn của trường Status.
- Làm mới: giá trị trường tuỳ chỉnh, task cha/con (cho Sub-issues progress).

**M5 Insights**
- Dùng lại: module Quality (chỉ số theo người theo tháng, `Tasks.Quality/Metrics/*.cs`, `ExportTaskQualityPdf`), lịch sử thay đổi `item_events` để dựng burn-up.
- Làm mới: burn-up, tiến độ theo iteration, đếm theo trường và theo người cho một project; xuất CSV và PDF.

**M6 Release ba tài liệu**
- Dùng lại: `tasks_history.releases` (`db/tasks_history/202612032300_history.sql:47-75`: một `body`, `pr_refs`, `item_refs`, `manual_notes`, bất biến khi `published`), `ReleaseComposer` gọi `IChatClient` (`Tasks.History/Releases/ReleaseComposer.cs:10,29`), `CollectTaskRelease`, `DraftTaskRelease`, `PublishTaskRelease`.
- Phải đổi: một release chỉ có một `body`.
- Làm mới: ba tài liệu theo loại, mỗi loại một nháp do Copilot soạn, sửa rồi publish.

**M7 Báo cáo sprint/roadmap PDF**
- Dùng lại: template DOCX cắt section (`db/tasks_reports/202612032100_reports.sql`: `templates`, `template_sections`, `exports`), `ExportTaskPdf` nhận `template_id` + `item_ids` (`tasks_reports.proto:104-106`), `TemplateRenderer` (`src/Harness/Copilot.Harness/TemplateRenderer.cs`), PDF do sandbox (D12 plan 10).
- Làm mới: phạm vi xuất theo iteration/roadmap/insights của một project.

## QUYẾT ĐỊNH ĐÃ CHỐT

- D1 Ghi **C-63** cuối bảng `cookbook/00-tong-quan/03-quyet-dinh.md` ở W0: "Task theo mô hình GitHub Projects (plan 11)": project có cấu hình, thành viên, trường, view, workflow, Jira/GitHub riêng; thay phần "theo workspace" của C-57/C-60/C-61/C-62. Câu trả lời Q1–Q6 gộp vào D30 khi người dùng chốt.
- D2 Không thêm module mới. Project, thành viên, trường, view, workflow, insights nằm trong `Copilot.Modules.Tasks` (thư mục `Projects/`, `Access/`, `Fields/`, `Views/`, `Workflows/`, `Templates/`, `Insights/`). Jira theo project ở `Tasks.Jira`, GitHub theo project ở `Tasks.GitHub`, tài liệu release ở `Tasks.History`, PDF ở `Tasks.Reports`. Không sửa `*.slnx` vì không tạo project .NET.
- D3 Migration chỉ thêm (`ADD COLUMN`, `CREATE TABLE`, `INSERT … SELECT`). Không `DROP`, không đổi kiểu cột. Timestamp dùng dãy `20261210xxxx` theo thứ tự wave.
- D4 `tasks.projects` thêm cột: `short_description text NOT NULL DEFAULT ''` (≤ 300), `readme text NOT NULL DEFAULT ''` (≤ 100000), `default_repo_owner text`, `default_repo_name text` (cùng NULL hoặc cùng có), `template text NOT NULL DEFAULT 'none'` (`none`, `team_planning`, `kanban`, `feature_release`, `bug_tracker`, `blank_table`, `blank_board`, `blank_roadmap`), `visibility text NOT NULL DEFAULT 'private'` (`private`, `workspace`), `created_by uuid`, `closed_at timestamptz`. Repo mặc định lưu `owner/name` dạng chữ, không FK chéo schema `tasks_github`.
- D5 Project hiện có (sinh từ Jira) được migration đặt `visibility = 'workspace'` để giữ hành vi cũ. Item có `project_id IS NULL` được migration gom vào một project `GENERAL` (tên "Chung", `visibility = 'workspace'`) mỗi workspace có item mồ côi; sprint `project_id IS NULL` cũng vào `GENERAL`.
- D6 Bảng mới `tasks.project_members (workspace_id, project_id, user_id, role, added_by, added_at)`, PK `(project_id, user_id)`, `role IN ('read','write','admin')`. Người tạo project được thêm `admin` trong cùng giao dịch.
- D7 Quyền hiệu lực trên project = lớn nhất của: vai trong `project_members`; `read`+`write` nếu `visibility = 'workspace'` và người dùng có `tasks.write` của workspace (chỉ `read` nếu chỉ có `tasks.read`); `admin` nếu có `tasks.admin` của workspace. Một service `ProjectAccess.RequireAsync(workspaceId, projectId, userId, ProjectRole, ct)` trong `Access/` là cửa duy nhất; mọi handler có `project_id` hoặc `item_id` gọi nó sau `[RequiresPermission("tasks.read"|"tasks.write")]`. Không đổi bảng `iam.role_permissions`.
- D8 Tạo project: ai có `tasks.write` của workspace đều tạo được (theo Q2 đề xuất). Sửa cấu hình, thành viên, trường, view chung, workflow, Jira, GitHub của project: vai `admin` của project. Tạo/sửa item, giá trị trường, iteration: vai `write`. Đọc: `read`.
- D9 Bỏ màn "chưa bật": xoá `SettingsFeatureOff.tsx` khỏi luồng render (W10); không còn cửa nào hiện "chưa bật". `tasks.feature_policies` giữ nguyên (C-62: thiếu dòng = bật); `/tasks/settings` workspace chỉ còn danh sách project và bật/tắt tính năng con, tính năng tắt thì ẩn mục, không hiện màn chặn.
- D10 Trường: bảng `tasks.project_fields (id, workspace_id, project_id, name, kind, position, settings jsonb, created_at, updated_at)`, `kind IN ('status','iteration','number','date','text','single_select','sub_issues_progress','builtin')`, `UNIQUE (project_id, lower(name))`. Mỗi project đúng một trường `status` và tối đa một trường `iteration` (unique index một phần). `builtin` là cột có sẵn của item hiển thị như trường: `Title`, `Assignees`, `Labels`, `Repository`, `Linked pull requests`, `Story points`, `Parent issue`; không xoá được.
- D11 Lựa chọn của `status` và `single_select`: bảng `tasks.field_options (id, workspace_id, field_id, name, color, category, position)`; `category IN ('todo','in_progress','done')` chỉ bắt buộc với `status`. Trường Status **ghi vào chính `items.status` + `items.status_category`** (tên lựa chọn + category), không có dòng giá trị riêng; `ItemWriter` từ chối status không thuộc lựa chọn của project (nguồn `copilot`); nguồn `jira` không bao giờ ghi status board (D29 plan 10 giữ nguyên).
- D12 Trường Iteration dùng lại `tasks.sprints`: thêm cột `field_id uuid` (FK `project_fields`), `duration_days integer NOT NULL DEFAULT 14`; `items.sprint_id` là giá trị của trường Iteration. Trường iteration có `settings = {"duration_days":14,"start_weekday":1}`. "Thêm iteration" sinh dòng `sprints` kế tiếp (bắt đầu ngày sau `ends_on` của dòng cuối). RPC sprint cũ giữ nguyên, nhận thêm `field_id`.
- D13 Giá trị trường khác: bảng `tasks.item_field_values (workspace_id, item_id, field_id, text_value, number_value, date_value, option_id, updated_at)`, PK `(item_id, field_id)`, CHECK đúng một cột giá trị khác NULL theo kind. Đổi giá trị đi qua `ItemWriter.ApplyAsync` và ghi `item_events` với `field = 'field:<field_id>'`.
- D14 Sub-issues: thêm `items.parent_id uuid` (cùng project, FK `(workspace_id, parent_id)`), độ sâu tối đa 1 cấp con trực tiếp được đếm. `sub_issues_progress` = số con `status_category = 'done'` / tổng con, tính khi đọc, không lưu.
- D15 View: bảng `tasks.project_views (id, workspace_id, project_id, name, layout, position, config jsonb, created_by, created_at, updated_at)`, `layout IN ('table','board','roadmap')`. `config` có schema cố định (record C# + `JsonSerializerContext`): `filter` (chuỗi cú pháp `field:value` như GitHub, tối đa 500 ký tự), `sort` (danh sách `{field_id, desc}`), `group_by` (field_id), `column_field` (board: mặc định Status), `visible_fields` (table), `start_field`, `target_field`, `zoom` (`month|quarter|year`, roadmap). Roadmap dùng `start_field`/`target_field` là trường `date`, hoặc trường `iteration` (dải ngày của iteration).
- D16 Một RPC đọc dữ liệu cho mọi view: `ListProjectItems(project_id, view_id, page)` trả item + giá trị mọi trường hiển thị; lọc/sắp/nhóm làm ở server bằng SQL tham số hoá trong `.sql` (không ghép chuỗi SQL); nhóm trả về theo khoá nhóm. Board kéo thả gọi `UpdateTaskItem`/`SetItemFieldValue`.
- D17 Workflow: bảng `tasks.project_workflows (id, workspace_id, project_id, trigger, action jsonb, enabled, updated_at)`. Trigger cố định (theo Q6 đề xuất): `item_added`, `item_reopened`, `item_closed`, `pr_linked`, `pr_merged`, `review_approved`, `changes_requested`. Action duy nhất: `{"set_field": field_id, "option_id": …}` (đặt Status hoặc single select). Mỗi trigger tối đa một dòng mỗi project.
- D18 Workflow chạy đồng bộ trong cùng giao dịch, trong `ItemWriter`, không broker, không hàng đợi. GitHub gọi qua extension point mới `ITaskWorkflowTrigger.FireAsync(workspaceId, itemId, trigger, ct)` trong `Extensibility/`; thay đổi do workflow ghi `item_events.source = 'copilot'` với `actor_person_id NULL`. Workflow không kích hoạt workflow khác (chặn đệ quy bằng cờ trong `ItemWriter`).
- D19 Mẫu project là dữ liệu tĩnh trong mã (`Templates/ProjectTemplates.cs`, record bất biến), không là bảng. Nội dung:
  - Team planning: Status (Todo/In progress/Done), Iteration 14 ngày (3 iteration đầu), Estimate (number), Priority (single select P0/P1/P2), Size (single select XS/S/M/L/XL); view "Backlog" (table), "Team board" (board theo Status), "Current iteration" (table lọc `iteration:@current`), "Roadmap" (roadmap theo Iteration); workflow `item_added`→Todo, `item_closed`→Done, `pr_merged`→Done, `item_reopened`→Todo.
  - Kanban: Status (Backlog/Ready/In progress/In review/Done); view "Board" (board), "Table"; workflow `item_added`→Backlog, `pr_linked`→In review, `pr_merged`→Done, `item_closed`→Done.
  - Feature release: Status (Todo/In progress/Done), Iteration 14 ngày, Release (single select), Start date, Target date (date); view "Prioritized backlog" (table), "Status board" (board), "Roadmap" (roadmap theo Start/Target date), "Bugs" (table lọc `label:bug`); workflow `item_added`→Todo, `pr_merged`→Done.
  - Bug tracker: Status (Needs triage/Todo/In progress/Done), Severity (single select Critical/High/Medium/Low), Priority; view "Triage" (table lọc `status:"Needs triage"`), "Board", "My items" (lọc `assignee:@me`); workflow `item_added`→Needs triage, `pr_merged`→Done, `item_reopened`→Todo.
  - Trống Table/Board/Roadmap: Status (Todo/In progress/Done) + một view theo layout đã chọn; roadmap trống thêm Start date, Target date.
  - Mọi mẫu có thêm trường `sub_issues_progress` và các `builtin` của D10.
- D20 Tạo project và mọi thứ mẫu sinh ra chạy trong **một** giao dịch (`CreateTaskProject`); lỗi thì không còn gì.
- D21 Jira theo project: thêm `tasks_jira.connections.project_id uuid` (FK `tasks.projects`); unique tên đổi sang index mới `(workspace_id, project_id, name)` (giữ unique cũ vì migration chỉ thêm, tên vẫn duy nhất trong workspace). Migration gán `project_id` của kết nối hiện có = project đầu tiên trong `project_links` của nó; kết nối không có link giữ `NULL` và chỉ hiện ở `/tasks/settings` workspace với nút "Gán vào project". Tạo kết nối mới bắt buộc `project_id`, quyền `admin` của project.
- D22 GitHub theo project: bảng mới `tasks_github.project_settings (workspace_id, project_id, mode, token, token_login, webhook_secret, key_version, updated_by, updated_at)`, cùng CHECK như `workspace_settings`. Migration chép `workspace_settings` sang mọi project của workspace đó (`INSERT … SELECT`, cùng `bytea`, cùng `key_version`). Mã đọc project trước; không có dòng project thì đọc workspace (giữ để không gãy webhook cũ). `tasks_github.repos` thêm `project_id uuid`; repo mặc định của project (D4) tự gắn khi lưu. Chế độ App và GitHub App cấp máy chủ ở Admin Dashboard giữ nguyên.
- D23 Webhook GitHub chế độ token theo project: URL `/api/webhooks/github/p/{projectId}`, xác thực bằng `webhook_secret` của project; URL workspace cũ vẫn chạy.
- D24 Insights nằm ở `Copilot.Modules.Tasks/Insights/`, đọc-only, quyền `read` của project: `GetProjectBurnup(project_id, iteration_id | from,to)` (tổng phạm vi và số done theo ngày, dựng từ `item_events` field `status_category` và ngày tạo item), `GetIterationProgress(project_id)` (mỗi iteration: tổng, done, % theo số item và theo Estimate nếu có trường number tên `Estimate`), `GetProjectBreakdown(project_id, field_id, view_id)` (đếm và tổng Estimate theo giá trị trường; `field_id` = Assignees cho "theo người"). Không đụng module Quality.
- D25 Xuất Insights: CSV sinh ở server (`ExportProjectInsightsCsv`, trả file qua module `files`, UTF-8 có BOM để Excel mở đúng tiếng Việt) và PDF qua `Tasks.Reports` (D27). Biểu đồ trong PDF là SVG dựng bằng chuỗi trong C# (AOT, không thư viện vẽ).
- D26 Release ba tài liệu: bảng `tasks_history.release_documents (id, workspace_id, release_id, kind, body, draft_source jsonb, updated_by, updated_at)`, `kind IN ('changes','user_guide','cheat_sheet')`, `UNIQUE (release_id, kind)`; bất biến khi release `published` (trigger như `releases_frozen`). `DraftTaskRelease` thêm tham số `kind` (rỗng = soạn cả ba), `ReleaseComposer` có ba prompt; nguồn: PR (tiêu đề, mô tả, review), liên kết Jira (key, summary, trạng thái Jira đã kéo), mô tả task, ghi chú worklog, mục lịch sử, `manual_notes`. Nội dung nguồn bọc `UntrustedContent` (đã có ở `Extensibility/UntrustedContent.cs`). `SaveTaskReleaseDocument` lưu bản sửa. `PublishTaskRelease` publish release cùng cả ba tài liệu một lượt (theo Q3 đề xuất); tài liệu rỗng thì không chặn publish. `body` cũ giữ nguyên và bằng tài liệu `changes` khi publish.
- D27 Báo cáo sprint/roadmap/insights: rpc mới `ExportTaskProjectReport(workspace_id, project_id, kind, iteration_id, view_id, template_id, labels)` ở `tasks_reports.proto`, `kind IN ('sprint','roadmap','insights')`; dữ liệu cấp cho `TemplateRenderer` gồm `project`, `iteration`, `items` (theo view), `burnup_svg`, `breakdown`. Dùng lại template/section và đường PDF sandbox hiện có; quyền `read` của project.
- D28 Web: route mới `/` = danh sách project + nút "Tạo project"; `/p/$key/v/$viewId` = view; `/p/$key/i/$itemId` = chi tiết item (dùng lại `TaskDetail.tsx` và các khối `TaskPrs`, `TaskWorklogs`, `TaskComments`, `TaskEvents`, `TaskReleases`, `TaskJira`); `/p/$key/settings/{general,access,fields,workflows,integrations}`; `/p/$key/insights`; `/p/$key/releases`. Route cũ `/i/$itemId` chuyển hướng sang `/p/<key>/i/$itemId`. Màn tạo project có hai khối như GitHub: "Bắt đầu từ mẫu" (4 thẻ) và "Trống" (Table, Board, Roadmap), ô tên, ô mô tả ngắn.
- D29 Mỗi wave có kịch bản `(stack)` riêng, file `tools/Copilot.Scenarios/TasksScenarios.P11Wn.cs` + một dòng đăng ký ở `TasksScenarios.cs`; kịch bản tự dọn thứ tạo (project, kết nối, token) trong `finally`. Không có wave viết unit test.
- D30 Câu trả lời Q1–Q6: **chưa có**; trước khi giao wave có ghi "chờ Qn", phiên chính chép câu trả lời vào đây. Người dùng không trả lời thì dùng cột "Đề xuất".
- D31 Phiên chính chạy `(stack)` gom: lượt 1 sau W5 (W1–W5), lượt 2 sau W9 (W6a–W9), lượt 3 ở W13 (toàn bộ). Dựng `deploy/local/init.sh && docker compose -f compose.local.yaml up -d`, tắt `docker compose -f compose.local.yaml down` ngay sau lượt.

## Câu hỏi cho người dùng (hỏi một lượt trước W1)

| # | Câu hỏi | Lựa chọn và đánh đổi | Đề xuất | Wave chờ |
|---|---|---|---|---|
| Q1 | Project mới mặc định ai thấy | (a) Riêng tư, chỉ người được mời: an toàn, phải mời từng người. (b) Cả workspace đọc: nhanh, lộ cho mọi người trong workspace | (a), project cũ giữ `workspace` (D5) | W1 |
| Q2 | Ai được tạo project | (a) Mọi người có `tasks.write`: tự phục vụ như GitHub. (b) Chỉ `tasks.admin`: kiểm soát, nhưng người dùng cuối phải nhờ | (a) | W1 |
| Q3 | Ba tài liệu release publish thế nào | (a) Cùng lúc với release, một phiên bản: đơn giản, nhất quán. (b) Từng tài liệu riêng: linh hoạt, thêm trạng thái và màn | (a) | W8 |
| Q4 | Insights xuất định dạng nào | (a) PDF theo template + CSV: đủ báo cáo và dữ liệu thô. (b) Chỉ PDF. (c) Thêm XLSX: cần tự viết OpenXML AOT | (a) | W7, W9 |
| Q5 | Kết nối Jira/GitHub đã có (theo workspace) xử lý ra sao | (a) Tự chép sang project (D21, D22), giữ đường cũ làm dự phòng: không gãy đồng bộ. (b) Bắt cấu hình lại từng project: sạch hơn, đồng bộ dừng tới khi cấu hình | (a) | W6a, W6b |
| Q6 | Bộ workflow có sẵn | (a) 7 trigger của D17, một action "đặt trường": đủ ví dụ người dùng nêu. (b) Thêm auto-archive và auto-add từ repo như GitHub: thêm worker nền và lọc repo | (a), (b) vào BACKLOG | W4 |

## Luật xử lý mơ hồ

Gặp chỗ plan không nói: chọn theo **an toàn hơn > tiện hơn**, **đo được > suy diễn**, **ít bề mặt công khai > nhiều**; làm tiếp; ghi một dòng `DEVIATION: <wave> <việc> <lựa chọn> <lý do>` vào RUN-LOG. Không bao giờ dừng để hỏi.
Ngoại lệ duy nhất: wave ghi "chờ Qn" chưa được giao khi D30 chưa chép câu trả lời (phiên chính chép, không phải sub-agent).

## Đã biết, cố ý, KHÔNG phải bug

- Không có broker; workflow chạy đồng bộ trong giao dịch ghi item (D18).
- Server gọi Jira, GitHub qua HTTPS và sandbox qua HTTP nội bộ: được phép (giữ từ plan 10).
- Unique cũ `tasks_jira.connections (workspace_id, name)` vẫn còn (migration chỉ thêm): tên kết nối vẫn duy nhất trong workspace.
- `tasks_github.workspace_settings` vẫn còn và vẫn được đọc khi project không có dòng riêng (D22).
- `items.story_points` (từ Jira) và trường `Estimate` (number) là hai thứ khác nhau.
- Mỗi project tối đa một trường Iteration (GitHub cho nhiều): cố ý để dùng lại `items.sprint_id`.
- Sub-issues chỉ đếm con trực tiếp.
- Mẫu project là mã, không sửa được qua UI.
- Module Quality (chỉ số theo người theo tháng) giữ nguyên, không gộp vào Insights.
- Không có auto-archive, auto-add từ repo (Q6).
- Không viết unit test; kiểm bằng build, cổng, kịch bản trên stack với Jira/GitHub giả (`FakeJira.cs`, `FakeGitHub.cs`).

## Luật chung cho mọi prompt sub-agent

Đọc `CLAUDE.md`, `cookbook/00-tong-quan/04-them-tinh-nang.md`, mục QUYẾT ĐỊNH ĐÃ CHỐT của plan này và mục wave của mình. Mã tiếng Anh, không comment, mỗi type một file, hàm ≤ 40 dòng. SQL chỉ trong `.sql` có header `-- copilot:query`, mọi câu lọc `workspace_id`; migration chỉ thêm (D3). Command/Query có `[RequiresPermission]` và gọi `ProjectAccess.RequireAsync` khi có project/item (D7). AOT: `System.Text.Json` source-gen, không reflection. Chuỗi UI mới viết tiếng Việt trong `t()` kèm bản EN ở `web/packages/ui/src/locales/en.ts`. Không chạm file ngoài Ownership. Không dựng stack (phiên chính làm, D31). Xong thì chạy "Kiểm chung" + checklist wave, dán output vào RUN-LOG, đề xuất message commit.

Kiểm chung (mỗi dòng PASS khi đúng chú thích):
```bash
dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly 2>&1 | tail -1                  # PASS: "0 Error(s)"
dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . | tail -1          # PASS: "0 enforced violations"
(cd proto && buf lint) && echo OK                                                         # PASS: OK
for p in $(git ls-files '*.csproj' | grep -v '^tools/prototypes/'); do grep -q "Path=\"$p\"" Copilot.slnx || echo "MISSING $p"; done   # PASS: không in gì
git diff --name-only main... -- 'db/' | xargs -r grep -nE "DROP |ALTER COLUMN .* TYPE" ; echo done   # PASS: chỉ in "done"
```
Wave có web thêm:
```bash
(cd web && npm run gen && npm run build -w apps/tasks) 2>&1 | tail -3     # PASS: không có "error"
(cd web && node scripts/i18n-check.mjs)                                    # PASS: exit 0
(cd web && node scripts/strip-comments.mjs --assert)                       # PASS: exit 0
```

## Ownership (file độc quyền theo wave)

| Wave | File/thư mục độc quyền |
|---|---|
| W0 | `cookbook/00-tong-quan/03-quyet-dinh.md` (dòng C-63), `cookbook/README.md` (link plan 11), file plan này |
| W1 | `db/tasks/202612100100_project_settings.sql`, `db/tasks/202612100110_project_members.sql`, `src/Modules/Copilot.Modules.Tasks/Projects/**`, `src/Modules/Copilot.Modules.Tasks/Access/**`, `src/Modules/Copilot.Modules.Tasks/Sql/Tasks/Project*.sql`, `Persistence/ProjectRow.cs`, `Persistence/ProjectMemberRow.cs`, `Persistence/TasksSql.cs` |
| W2 | `db/tasks/202612100200_fields.sql`, `src/Modules/Copilot.Modules.Tasks/Fields/**`, `Sql/Tasks/Field*.sql`, `Persistence/Field*Row.cs`, `Items/ItemWriter.cs`, `Items/ItemRules.cs`, `Items/ItemPatching.cs`, `Sprints/**`, `Persistence/TasksSql.cs` |
| W3 | `db/tasks/202612100300_views.sql`, `src/Modules/Copilot.Modules.Tasks/Views/**`, `Sql/Tasks/View*.sql`, `Sql/Tasks/ListProjectItems*.sql`, `Persistence/View*Row.cs`, `Persistence/TasksSql.cs` |
| W4 | `db/tasks/202612100400_workflows.sql`, `src/Modules/Copilot.Modules.Tasks/Workflows/**`, `Extensibility/ITaskWorkflowTrigger.cs`, `Items/ItemWriter.cs`, `Sql/Tasks/Workflow*.sql`, `Persistence/TasksSql.cs` |
| W5 | `src/Modules/Copilot.Modules.Tasks/Templates/**`, `Projects/CreateTaskProject.cs` |
| W6a | `src/Modules/Copilot.Modules.Tasks.Jira/**`, `db/tasks_jira/202612100600_project_connections.sql`, `proto/copilot/v1/tasks_jira.proto`, `src/Channels/Copilot.Channels.Connect/TasksJiraGrpcService.cs` |
| W6b | `src/Modules/Copilot.Modules.Tasks.GitHub/**`, `db/tasks_github/202612100610_project_settings.sql`, `proto/copilot/v1/tasks_github.proto`, `src/Channels/Copilot.Channels.Connect/TasksGitHubGrpcService.cs`, `src/Hosts/Copilot.Server/Http/GitHubWebhookEndpoints.cs` |
| W7 | `src/Modules/Copilot.Modules.Tasks/Insights/**`, `Sql/Tasks/Insight*.sql`, `Persistence/Insight*Row.cs` |
| W8 | `src/Modules/Copilot.Modules.Tasks.History/**`, `db/tasks_history/202612100800_release_documents.sql`, `proto/copilot/v1/tasks_history.proto`, `src/Channels/Copilot.Channels.Connect/TasksHistoryGrpcService.cs` |
| W9 | `src/Modules/Copilot.Modules.Tasks.Reports/**`, `proto/copilot/v1/tasks_reports.proto`, `src/Channels/Copilot.Channels.Connect/TasksReportsGrpcService.cs` |
| W10 | `web/apps/tasks/src/Project*.tsx`, `web/apps/tasks/src/CreateProject*.tsx`, `web/apps/tasks/src/ProjectSettings*.tsx`, `web/apps/tasks/src/main.tsx`, `web/apps/tasks/src/Shell.tsx`, `web/apps/tasks/src/features.ts`, `web/apps/tasks/src/SettingsPage.tsx`, `web/apps/tasks/src/SettingsFeatureOff.tsx`, `web/apps/tasks/src/SettingsJira*.tsx`, `web/apps/tasks/src/SettingsGitHub*.tsx` |
| W11 | `web/apps/tasks/src/View*.tsx`, `web/apps/tasks/src/Roadmap*.tsx`, `web/apps/tasks/src/Board*.tsx`, `web/apps/tasks/src/TaskList.tsx`, `web/apps/tasks/src/TasksPage.tsx`, `web/apps/tasks/src/TaskDetail.tsx`, `web/apps/tasks/src/TaskFields.tsx`, `web/apps/tasks/src/Sprint*.tsx`, `web/apps/tasks/src/taskData.ts` |
| W12 | `web/apps/tasks/src/Insights*.tsx`, `web/apps/tasks/src/Release*.tsx`, `web/apps/tasks/src/ReportExport*.tsx` |
| W13 | `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/30-ui/04-trang-task.md`, `cookbook/00-tong-quan/03-quyet-dinh.md` (cập nhật C-63), file plan này |

**File chung** (mỗi wave chỉ thêm khối/dòng của mình; wave song song thì phiên chính gộp tuần tự khi commit): `proto/copilot/v1/tasks.proto` (W1, W2, W3, W4, W7 — các wave này đi tuần tự nên không xung đột), `src/Channels/Copilot.Channels.Connect/TasksGrpcService.cs` (cùng nhóm), `src/Modules/Copilot.Modules.Tasks/TasksModule.cs` (đăng ký DI), `src/Modules/Copilot.Modules.Tasks/Persistence/TasksSql.cs`, `tools/Copilot.Scenarios/TasksScenarios.cs` (một dòng mỗi wave), `tools/Copilot.Scenarios/TasksScenarios.P11W*.cs` (mỗi wave file riêng), `web/packages/ui/src/locales/en.ts`, `web/packages/client/src/gen/**` (sinh bởi `npm run gen`).

## Bảng phụ thuộc và đợt chạy

Người dùng muốn đi từng bước: mỗi wave xong, kiểm, commit, rồi mới giao wave kế. Song song chỉ áp dụng ở các đợt ghi dưới (không chung file, không chờ nhau).

| Đợt | Wave | Cần | Song song trong đợt | Chờ |
|---|---|---|---|---|
| 0 | W0 làm repo kiểm được + ghi quyết định | — | — | — |
| 1 | W1 project settings + access | W0 | — | Q1, Q2 |
| 2 | W2 fields + iteration + sub-issues | W1 | W8 (chỉ cần `releases.project_id` đã có) | — |
| 3 | W3 views | W2 | — | — |
| 4 | W4 workflows | W3 (chung `ItemWriter.cs` với W2, chung `tasks.proto`) | — | Q6 |
| 5 | W5 templates + `CreateTaskProject` theo mẫu | W4 | — | — |
| — | `(stack)` lượt 1 (W1–W5) do phiên chính | W5 | — | — |
| 6 | W6a Jira theo project · W6b GitHub theo project · W7 insights | W5 | W6a ∥ W6b ∥ W7 (W7 chạm `tasks.proto`, W6a/W6b không) | Q5, Q4 |
| 7 | W9 PDF sprint/roadmap/insights | W7, W8 | — | Q4 |
| — | `(stack)` lượt 2 (W6a–W9) | W9 | — | — |
| 8 | W10 web: danh sách + tạo project + settings | W6a, W6b | W11 sau khi W10 commit `main.tsx` | — |
| 9 | W11 web: views + item fields | W10 | W12 | — |
| 9 | W12 web: insights + release docs + xuất báo cáo | W10 | W11 | — |
| 10 | W13 tài liệu + `(stack)` lượt 3 + gác comment | mọi wave | — | — |

## Wave 0 — làm repo kiểm được, ghi quyết định

### Prompt sub-agent (vai `devops:devops` rồi `docs:docs-writer`)
1. Ở worktree sạch `feat/task-projects`, chạy "Kiểm chung" và khối web. Lỗi nào thì sửa tối thiểu cho build/cổng PASS, ghi `DEVIATION` nếu phải chạm file ngoài Ownership.
2. Build `tools/Copilot.CodeGate` và `tools/Copilot.Scenarios` (có trong `Copilot.slnx`) để các dll ở `bin/Debug/net11.0/` tồn tại.
3. Thêm dòng C-63 cuối bảng `cookbook/00-tong-quan/03-quyet-dinh.md` theo D1 (ngày 2026-12-03, trạng thái `Hiệu lực`, ghi "thay phần theo workspace của C-57, C-60, C-61, C-62").
4. Thêm link `[11 Plan task projects (GitHub Projects)](50-lo-trinh/11-plan-task-projects.md)` vào dòng `50-lo-trinh` của `cookbook/README.md` (`cookbook/README.md:16`).

### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly 2>&1 | tail -1` → PASS "0 Error(s)"
- `test -f tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll && test -f tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll && echo OK` → PASS OK
- `grep -c "^| C-63 " cookbook/00-tong-quan/03-quyet-dinh.md` → PASS 1
- `grep -c "11-plan-task-projects.md" cookbook/README.md` → PASS 1
- `kn-plan-lint cookbook/50-lo-trinh/11-plan-task-projects.md | tail -1` → PASS "Kết quả: 10/10 PASS"

Commit: `docs(tasks): 📝 plan 11 task projects, C-63`

## Wave 1 — project có cấu hình và thành viên (chờ Q1, Q2)

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks/202612100100_project_settings.sql`: thêm cột D4 vào `tasks.projects` (CHECK độ dài, CHECK repo cùng NULL); `UPDATE tasks.projects SET visibility = 'workspace'` cho dòng có sẵn (D5); tạo project `GENERAL` cho workspace có item hoặc sprint `project_id IS NULL` rồi gán (D5, `INSERT … SELECT … ON CONFLICT DO NOTHING` theo unique `(workspace_id, key)` đã có).
2. Migration `db/tasks/202612100110_project_members.sql`: bảng D6, index `(workspace_id, user_id)`.
3. `Access/ProjectRole.cs` (enum `Read=1, Write=2, Admin=3`), `Access/ProjectAccess.cs` theo D7: một câu SQL `Sql/Tasks/ProjectRoleOf.sql` trả vai thành viên + `visibility`; quyền workspace lấy từ `ICurrentUser`/permission đang dùng ở handler hiện có. Lỗi thiếu quyền: cùng exception `PermissionDenied` mà `[RequiresPermission]` dùng; project không thấy được thì trả NotFound (không lộ tồn tại).
4. Handler trong `Projects/`: `CreateTaskProject` (bản tối thiểu: key, name, short_description, `template = 'none'`, thêm người tạo `admin`; W5 mở rộng), `GetTaskProject`, `UpdateTaskProject` (tên, mô tả ngắn, README, repo mặc định, visibility; `admin`), `CloseTaskProject` (đặt `closed_at`), sửa `ListTaskProjects` chỉ trả project người gọi có `read`.
5. `Access/`: `ListProjectMembers` (`read`), `SetProjectMember` (thêm/đổi vai theo `user_id` hoặc email người trong workspace; `admin`), `RemoveProjectMember` (`admin`; không cho xoá admin cuối cùng).
6. Mọi handler có `item_id`/`project_id` sẵn có (`Items/*`, `Journal/*`, `Sprints/*`) gọi `ProjectAccess.RequireAsync` với vai đúng D8.
7. Proto `tasks.proto`: mở rộng `TaskProject` (thêm field số mới, không đổi số cũ), thêm 7 rpc trên + message; `TasksGrpcService.cs` nối rpc.
8. Kịch bản `TasksScenarios.P11W1.cs` + dòng đăng ký: tạo project ⇒ người tạo là admin; user thứ hai không thấy project private; mời `read` ⇒ đọc được, `UpdateTaskItem` bị từ chối; `write` ⇒ sửa được; xoá admin cuối bị từ chối; dọn project trong `finally`.

### Checklist
- `Kiểm chung` (5 lệnh ở mục Luật chung) → PASS
- `grep -c "ProjectAccess" -r src/Modules/Copilot.Modules.Tasks/Items src/Modules/Copilot.Modules.Tasks/Journal src/Modules/Copilot.Modules.Tasks/Sprints | awk -F: '{s+=$2} END {print (s>0)?"OK":"FAIL"}'` → PASS OK
- `grep -cE "rpc (CreateTaskProject|GetTaskProject|UpdateTaskProject|CloseTaskProject|ListProjectMembers|SetProjectMember|RemoveProjectMember)\(" proto/copilot/v1/tasks.proto` → PASS 7
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W1|Tasks" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project settings and per-project access`

## Wave 2 — trường, Iteration, sub-issues

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks/202612100200_fields.sql`: `tasks.project_fields`, `tasks.field_options`, `tasks.item_field_values` (D10, D11, D13); `tasks.sprints` thêm `field_id`, `duration_days` (D12); `tasks.items` thêm `parent_id` + FK + index (D14). Dữ liệu: mỗi project có sẵn sinh trường `status` với lựa chọn lấy từ `SELECT DISTINCT status, status_category FROM tasks.items` của project (nếu rỗng: Todo/In progress/Done), trường `iteration` "Iteration" và gán `sprints.field_id` cho sprint của project, trường `sub_issues_progress`, và 7 trường `builtin`.
2. `Fields/`: `ListProjectFields` (`read`, trả lựa chọn và iteration), `CreateProjectField`, `UpdateProjectField` (tên, thứ tự, settings), `DeleteProjectField` (không cho xoá `status`, `builtin`, `sub_issues_progress`), `SetFieldOptions` (thay danh sách lựa chọn, giữ id cũ theo tên), `AddIteration` (D12), `SetItemFieldValue` (`write`, kiểm kind, đi qua `ItemWriter`), `SetItemParent` (`write`, cùng project, không tự làm cha mình). Quyền `admin` cho thao tác cấu hình trường.
3. `Items/ItemRules.cs` + `ItemWriter.cs`: status nguồn `copilot` phải thuộc lựa chọn Status của project, `status_category` lấy từ lựa chọn (D11); ghi `item_events` cho giá trị trường (D13).
4. `Sprints/`: Create/Update nhận `field_id`; sprint mới bắt buộc thuộc project.
5. `GetTaskItem`/`ListTaskItems` trả thêm `field_values`, `parent_id`, `sub_issues {done,total}`.
6. Proto `tasks.proto`: message `TaskField`, `TaskFieldOption`, `TaskFieldValue`, 8 rpc; nối `TasksGrpcService.cs`.
7. Kịch bản `TasksScenarios.P11W2.cs`: tạo trường number/date/text/single select, đặt giá trị, đọc lại; status ngoài lựa chọn bị từ chối; xoá Status bị từ chối; thêm iteration sinh 14 ngày kế tiếp; 2 con, 1 done ⇒ `1/2`.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -cE "rpc (ListProjectFields|CreateProjectField|UpdateProjectField|DeleteProjectField|SetFieldOptions|AddIteration|SetItemFieldValue|SetItemParent)\(" proto/copilot/v1/tasks.proto` → PASS 8
- `grep -c "sub_issues_progress" db/tasks/202612100200_fields.sql` → PASS ≥ 2
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W2" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project fields, iteration field, sub-issues`

## Wave 3 — view Table, Board, Roadmap (dữ liệu)

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks/202612100300_views.sql`: `tasks.project_views` (D15); mỗi project có sẵn sinh view "Table" và "Board".
2. `Views/ViewConfig.cs` (record theo D15) + `ViewJsonContext.cs`; `Views/ViewFilter.cs` phân tích `filter` thành tham số (hỗ trợ `status:`, `assignee:` kể cả `@me`, `label:`, `iteration:` kể cả `@current`, `<tên trường>:<giá trị>`, `is:open|closed`, chữ tự do khớp tiêu đề); cú pháp sai trả lỗi validation có vị trí.
3. `Views/`: `ListProjectViews`, `CreateProjectView`, `UpdateProjectView`, `DeleteProjectView` (không xoá view cuối), `ListProjectItems` (D16; trả `groups[]` khi có `group_by`/`column_field`; roadmap trả `start`, `target` của từng item).
4. SQL `Sql/Tasks/ListProjectItems.sql` dùng tham số mảng cho lọc; không ghép chuỗi.
5. Proto + `TasksGrpcService.cs`: 5 rpc.
6. Kịch bản `TasksScenarios.P11W3.cs`: board nhóm theo Status đúng số cột; lọc `iteration:@current` chỉ trả item của iteration đang chạy; roadmap trả ngày theo trường date; filter sai trả lỗi.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -cE "rpc (ListProjectViews|CreateProjectView|UpdateProjectView|DeleteProjectView|ListProjectItems)\(" proto/copilot/v1/tasks.proto` → PASS 5
- `grep -rnE "\\$\"(SELECT|WITH|UPDATE|INSERT)" src/Modules/Copilot.Modules.Tasks/Views | wc -l` → PASS 0
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W3" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ saved views for table, board, roadmap`

## Wave 4 — workflow (chờ Q6)

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks/202612100400_workflows.sql`: `tasks.project_workflows` (D17), unique `(project_id, trigger)`; mỗi project có sẵn sinh `item_added`→lựa chọn Status category `todo` đầu tiên và `pr_merged`→category `done` đầu tiên, `enabled = true`.
2. `Extensibility/ITaskWorkflowTrigger.cs` + `Workflows/WorkflowEngine.cs` (cài interface, D18): đọc dòng, áp action qua `ItemWriter` với cờ `fromWorkflow`.
3. `Items/ItemWriter.cs`: sau tạo item ⇒ `item_added`; status_category đổi sang `done` ⇒ `item_closed`; từ `done` về khác ⇒ `item_reopened`; bỏ qua khi `fromWorkflow`.
4. `Workflows/`: `ListProjectWorkflows` (`read`), `SaveProjectWorkflow` (`admin`; kiểm `option_id` thuộc trường).
5. Proto + `TasksGrpcService.cs`: 2 rpc. GitHub gọi `pr_*` ở W6b.
6. Kịch bản `TasksScenarios.P11W4.cs`: tạo item ⇒ Status = Todo; đóng item ⇒ workflow `item_closed` đặt Done; tắt workflow ⇒ không đổi; không đệ quy (số `item_events` đúng).

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `test -f src/Modules/Copilot.Modules.Tasks/Extensibility/ITaskWorkflowTrigger.cs && echo OK` → PASS OK
- `grep -cE "rpc (ListProjectWorkflows|SaveProjectWorkflow)\(" proto/copilot/v1/tasks.proto` → PASS 2
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W4" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project workflows`

## Wave 5 — mẫu project

### Prompt sub-agent (vai `dev:dev`)
1. `Templates/ProjectTemplate.cs`, `TemplateField.cs`, `TemplateView.cs`, `TemplateWorkflow.cs` (record), `Templates/ProjectTemplates.cs` chứa đúng 7 mẫu của D19 (khoá ở D4).
2. `Projects/CreateTaskProject.cs`: nhận `template`; trong một giao dịch (D20) tạo project, admin, trường + lựa chọn + 3 iteration đầu (Team planning, Feature release: bắt đầu thứ Hai tuần hiện tại), view, workflow, `sub_issues_progress`, `builtin`.
3. Rpc `ListTaskProjectTemplates` (`read` workspace) trả tên, mô tả, danh sách trường và view để UI vẽ thẻ.
4. Kịch bản `TasksScenarios.P11W5.cs`: mỗi mẫu tạo đúng số trường/view/workflow của D19; Team planning có Status, Iteration, Estimate; lỗi giữa chừng (key trùng) không để lại trường hay view nào.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -cE "\"(team_planning|kanban|feature_release|bug_tracker|blank_table|blank_board|blank_roadmap)\"" src/Modules/Copilot.Modules.Tasks/Templates/ProjectTemplates.cs` → PASS 7
- `grep -c "rpc ListTaskProjectTemplates(" proto/copilot/v1/tasks.proto` → PASS 1
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W[1-5]|Tasks" | grep -c FAIL` → PASS 0 (lượt stack 1)

Commit: `feat(tasks): ✨ project templates`

## Wave 6a — Jira theo project (chờ Q5)

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks_jira/202612100600_project_connections.sql` theo D21 (cột, FK, index, gán dữ liệu cũ).
2. `SaveJiraConnection`, `ListJiraConnections`, `TestJiraConnection`, `RunJiraImport`, `ImportJiraIssues`, `ListJiraSyncRuns`, `ListJiraConflicts`, `ResolveJiraConflict` nhận `project_id`; quyền `admin` (cấu hình) hoặc `write` (nhập, kéo/đẩy trạng thái) của project qua `ProjectAccess`. Issue nhập vào đúng project của kết nối (không gọi `EnsureProject` sinh project mới khi kết nối có `project_id`).
3. Rpc `AssignJiraConnection(connection_id, project_id)` cho kết nối `project_id IS NULL` (`tasks.admin` workspace).
4. Kịch bản `TasksScenarios.P11W6a.cs` (dùng `FakeJira.cs`): hai project, hai kết nối; nhập chỉ vào project của mình; user `read` không lưu được kết nối; `PullJiraStatus` không đổi status board.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -c "project_id" proto/copilot/v1/tasks_jira.proto` → PASS ≥ 8
- `grep -c "rpc AssignJiraConnection(" proto/copilot/v1/tasks_jira.proto` → PASS 1
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W6a|Jira" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-jira): ✨ Jira connections per project`

## Wave 6b — GitHub theo project, trigger PR (chờ Q5)

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks_github/202612100610_project_settings.sql` theo D22 (bảng, chép dữ liệu, `repos.project_id`).
2. `GetTaskGitHubSettings`/`SaveTaskGitHubSettings`/`TestTaskGitHubConnection`/`ListTaskGitHubRepos`/`SaveTaskGitHubRepo` nhận `project_id`; đọc project trước, workspace sau (D22); quyền `admin` của project. Bí mật không trả về client.
3. `GitHubWebhookEndpoints.cs`: thêm route D23; giữ route cũ.
4. Khi PR gắn item ⇒ `ITaskWorkflowTrigger.FireAsync(..., "pr_linked")`; PR merged ⇒ `pr_merged`; review approved ⇒ `review_approved`; changes requested ⇒ `changes_requested` (D17, D18).
5. Kịch bản `TasksScenarios.P11W6b.cs` (dùng `FakeGitHub.cs`): token riêng từng project; webhook ký bằng secret project A gửi vào URL project B bị 401; PR merged ⇒ item về Done theo workflow; secret không có trong response.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -c "FireAsync" -r src/Modules/Copilot.Modules.Tasks.GitHub | awk -F: '{s+=$2} END {print (s>=4)?"OK":"FAIL"}'` → PASS OK
- `grep -c "github/p/" src/Hosts/Copilot.Server/Http/GitHubWebhookEndpoints.cs` → PASS ≥ 1
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W6b|GitHub" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-github): ✨ GitHub settings per project, PR workflow triggers`

## Wave 7 — Insights (dữ liệu + CSV) (chờ Q4)

### Prompt sub-agent (vai `dev:dev`)
1. `Insights/`: `GetProjectBurnup`, `GetIterationProgress`, `GetProjectBreakdown` theo D24; SQL trong `Sql/Tasks/Insight*.sql`, burn-up dựng bằng `generate_series` theo ngày, đọc `item_events` `field = 'status_category'`.
2. `Insights/ExportProjectInsightsCsv.cs`: CSV UTF-8 BOM (D25), lưu qua module `files` như `Tasks.Reports` đang lưu PDF, trả `file_id`.
3. `Insights/BurnupSvg.cs`: dựng SVG chuỗi (đường scope, đường done, trục ngày) cho W9 dùng; public trong module.
4. Proto + `TasksGrpcService.cs`: 4 rpc.
5. Kịch bản `TasksScenarios.P11W7.cs`: 3 item, 1 done hôm nay ⇒ burn-up ngày cuối `scope=3, done=1`; breakdown theo Assignees khớp; CSV bắt đầu bằng BOM `EF BB BF`.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -cE "rpc (GetProjectBurnup|GetIterationProgress|GetProjectBreakdown|ExportProjectInsightsCsv)\(" proto/copilot/v1/tasks.proto` → PASS 4
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W7" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project insights and CSV export`

## Wave 8 — release ba tài liệu (chờ Q3)

### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks_history/202612100800_release_documents.sql` theo D26 (bảng, trigger bất biến khi release `published`).
2. `Releases/ReleaseDocumentKind.cs`, `Releases/ReleaseDocumentPrompts.cs` (ba prompt: thay đổi theo nhóm tính năng/sửa lỗi; hướng dẫn sử dụng theo bước cho người dùng cuối; bảng ghi nhớ một trang dạng bảng/gạch đầu dòng), `ReleaseComposer` nhận `kind`; nguồn D26, mọi nội dung ngoài bọc `UntrustedContent`.
3. `DraftTaskRelease` thêm `kind`; rpc mới `ListTaskReleaseDocuments`, `SaveTaskReleaseDocument`; `PublishTaskRelease` chép ba tài liệu vào bản published và đặt `body` = `changes` (D26). Quyền: `write` của project để soạn/sửa, `admin` để publish.
4. Kịch bản `TasksScenarios.P11W8.cs` dùng `IChatClient` giả của bộ kịch bản (theo cách `TasksHistoryScenarios.cs` đang làm, không gọi Ollama thật): soạn cả ba ⇒ ba dòng; sửa `user_guide` ⇒ lưu; publish ⇒ sửa tài liệu bị từ chối.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -cE "'changes'|'user_guide'|'cheat_sheet'" db/tasks_history/202612100800_release_documents.sql` → PASS ≥ 1
- `grep -cE "rpc (ListTaskReleaseDocuments|SaveTaskReleaseDocument)\(" proto/copilot/v1/tasks_history.proto` → PASS 2
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W8|History" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-history): ✨ three release documents drafted by Copilot`

## Wave 9 — PDF sprint/roadmap/insights (chờ Q4)

### Prompt sub-agent (vai `dev:dev`)
1. `Tasks.Reports`: rpc `ExportTaskProjectReport` (D27); dựng dữ liệu bằng các query W3 (`ListProjectItems`) và W7 (`GetProjectBurnup`, `GetProjectBreakdown`, `BurnupSvg`) qua DI của module `tasks` (đã có trong `uses`), không đọc thẳng bảng `tasks`.
2. Ghép vào `TemplateRenderer` + đường PDF sandbox hiện có của `ExportTaskPdf`; quyền `read` của project.
3. Kịch bản `TasksScenarios.P11W9.cs` dùng `Fixtures/task-template.docx`: xuất `sprint` cho iteration hiện tại ⇒ có file PDF > 0 byte; `kind` sai ⇒ lỗi validation; user không thuộc project private ⇒ NotFound.

### Checklist
- `Kiểm chung` (mục Luật chung) → PASS
- `grep -c "rpc ExportTaskProjectReport(" proto/copilot/v1/tasks_reports.proto` → PASS 1
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -E "P11W(6a|6b|7|8|9)|Tasks" | grep -c FAIL` → PASS 0 (lượt stack 2)

Commit: `feat(tasks-reports): ✨ sprint, roadmap, insights PDF`

## Wave 10 — web: danh sách project, tạo project, cấu hình project

### Prompt sub-agent (vai `dev:dev`)
1. `main.tsx`: route D28; `/i/$itemId` chuyển hướng.
2. `ProjectList.tsx` (trang `/`): lưới project người dùng thấy, nút "Tạo project".
3. `CreateProjectDialog.tsx`: khối "Bắt đầu từ mẫu" (4 thẻ lấy từ `ListTaskProjectTemplates`, mỗi thẻ hiện trường và view) và khối "Trống" (Table, Board, Roadmap); ô tên (sinh key tự động, sửa được), mô tả ngắn; tạo xong vào view đầu.
4. `ProjectSettings.tsx` + các mục: `ProjectSettingsGeneral.tsx` (tên, mô tả ngắn, README dùng `MarkdownEditor.tsx`, repo mặc định, visibility, đóng project), `ProjectSettingsAccess.tsx` (bảng thành viên, mời theo email, chọn Read/Write/Admin, xoá), `ProjectSettingsFields.tsx` (danh sách trường, thêm theo kind, sửa lựa chọn có màu và category cho Status, cấu hình Iteration: độ dài, thêm iteration), `ProjectSettingsWorkflows.tsx` (7 trigger, bật/tắt, chọn giá trị đặt), `ProjectSettingsIntegrations.tsx` (dùng lại `SettingsJiraForm.tsx`, `SettingsJiraConnections.tsx`, `SettingsGitHubMode.tsx`, `SettingsGitHubTokenRepo.tsx`, `SettingsWebhookGuide.tsx` với `projectId`). Mục settings chỉ hiện với vai `admin` của project.
5. `Shell.tsx`, `features.ts`: nav theo project đang mở (Views, Insights, Release, Settings); bỏ render `SettingsFeatureOff.tsx` (D9) và xoá file; `/settings` workspace chỉ còn danh sách project + bật/tắt tính năng con + kết nối Jira chưa gán project.
6. Chạy khối kiểm web.

### Checklist
- `Kiểm chung` + `khối kiểm web` (mục Luật chung) → PASS
- `test ! -f web/apps/tasks/src/SettingsFeatureOff.tsx && ! grep -rn "SettingsFeatureOff" web/apps/tasks/src && echo OK` → PASS OK
- `grep -rlE "Team planning|Kanban|Feature release|Bug tracker" web/apps/tasks/src web/packages/ui/src/locales/en.ts | wc -l` → PASS ≥ 1
- `(stack)` `curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8090/tasks/` → PASS 200

Commit: `feat(tasks-web): ✨ project list, create from template, project settings`

## Wave 11 — web: Table, Board, Roadmap, trường trên item

### Prompt sub-agent (vai `dev:dev`)
1. `ViewTabs.tsx` (tab view như GitHub, thêm/đổi tên/xoá view, chọn layout), `ViewFilterBar.tsx` (ô filter cú pháp D15).
2. `ViewTable.tsx` (cột theo `visible_fields`, sửa giá trị tại ô, nhóm theo `group_by`), `ViewBoard.tsx` (dùng lại `BoardColumn.tsx`, `BoardCard.tsx`; cột theo `column_field`, kéo thả gọi `UpdateTaskItem`/`SetItemFieldValue`), `RoadmapView.tsx` (thanh theo start/target hoặc iteration, zoom tháng/quý/năm, kéo đầu thanh sửa ngày).
3. `TaskFields.tsx` trong `TaskDetail.tsx`: hiện và sửa mọi trường của project, task cha, danh sách con + tiến độ; giữ nguyên khối PR, worklog, bình luận, sự kiện, release, Jira.
4. `SprintBar.tsx`/`SprintSelect.tsx`/`SprintSheet.tsx` đọc iteration của trường Iteration (D12).
5. Chạy khối kiểm web.

### Checklist
- `khối kiểm web` (mục Luật chung) → PASS
- `ls web/apps/tasks/src/ViewTable.tsx web/apps/tasks/src/ViewBoard.tsx web/apps/tasks/src/RoadmapView.tsx web/apps/tasks/src/TaskFields.tsx | wc -l` → PASS 4
- `(stack)` `curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8090/tasks/` → PASS 200

Commit: `feat(tasks-web): ✨ table, board, roadmap views and item fields`

## Wave 12 — web: Insights, tài liệu release, xuất báo cáo

### Prompt sub-agent (vai `dev:dev`)
1. `InsightsPage.tsx`: burn-up (SVG trong React, không thư viện biểu đồ mới), tiến độ theo iteration, bảng/biểu đồ cột theo trường và theo người; nút "Xuất CSV" và "Xuất PDF" (`ReportExportDialog.tsx`: chọn template, kind `insights|sprint|roadmap`, iteration hoặc view).
2. `ReleasePage.tsx`: ba tab "Thay đổi", "Hướng dẫn sử dụng", "Bảng ghi nhớ"; nút "Copilot soạn" từng tab và "Soạn cả ba"; sửa bằng `MarkdownEditor.tsx`; nút Publish (vai admin) publish cả ba; bản published chỉ đọc. `ReleasesPage.tsx` lọc theo project đang mở.
3. Nút "Xuất PDF sprint" trên `SprintBar.tsx` và "Xuất PDF roadmap" trên `RoadmapView.tsx` mở `ReportExportDialog.tsx` (chỉ thêm nút, không đổi phần khác của hai file; nếu W11 chưa commit thì chờ).
4. Chạy khối kiểm web.

### Checklist
- `khối kiểm web` (mục Luật chung) → PASS
- `grep -cE "user_guide|cheat_sheet|USER_GUIDE|CHEAT_SHEET|UserGuide|CheatSheet" web/apps/tasks/src/ReleasePage.tsx` → PASS ≥ 2
- `grep -c "exportProjectInsightsCsv\|exportTaskProjectReport" web/apps/tasks/src/InsightsPage.tsx web/apps/tasks/src/ReportExportDialog.tsx | awk -F: '{s+=$2} END {print (s>=2)?"OK":"FAIL"}'` → PASS OK

Commit: `feat(tasks-web): ✨ insights, release documents, report export`

## Wave 13 — tài liệu, chạy toàn bộ, gác comment (đơn luồng, cuối cùng)

### Prompt sub-agent (vai `docs:docs-writer`, phiên chính giữ stack)
1. Viết lại `cookbook/20-kien-truc/13-quan-ly-task.md` mục 2–3 (project, quyền theo project), thêm mục Fields, Views, Workflows, Templates, Insights, Release documents; sửa `cookbook/30-ui/04-trang-task.md` theo route D28. Cập nhật C-63 với câu trả lời Q (D30).
2. Phiên chính: dựng stack (D31), chạy toàn bộ kịch bản, tắt stack.
3. Chạy `strip-comments.mjs --assert`, CodeGate lần hai sau mọi thay đổi.

### Checklist
- `Kiểm chung` + `khối kiểm web` → PASS
- `grep -cE "Workflows|Insights|Iteration" cookbook/20-kien-truc/13-quan-ly-task.md` → PASS ≥ 3
- `(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts 2>&1 | grep -c FAIL` → PASS 0 (lượt stack 3)
- `docker compose -f compose.local.yaml ps -q | wc -l` sau khi tắt → PASS 0

Commit: `docs(tasks): 📝 task projects architecture and UI`

## Review chéo (reviewer ↔ wave)

Wave commit ngay khi kiểm chung PASS; review chạy trong lúc wave kế được làm. Review chỉ trả lỗi chặn (sai nghiệp vụ so với Mục tiêu và D-list, lỗ quyền, mất/rò dữ liệu, checklist FAIL); nit vào BACKLOG (`cookbook/50-lo-trinh/05-can-sua.md`). Một vòng sửa ở commit `fix(...)` riêng, không hỏi người dùng.

| Wave | Người làm | Reviewer (khác người làm) | Review chạy trong lúc |
|---|---|---|---|
| W0 | `devops:devops`, `docs:docs-writer` | `review:plan-reader` | W1 |
| W1 | `dev:dev` | `review:reviewer` + `tester:authz-check` (mọi handler có `ProjectAccess`, project private không lộ) | W2 |
| W2 | `dev:dev` | `review:reviewer` (migration dữ liệu status, D11 không cho Jira ghi status) | W3 |
| W3 | `dev:dev` | `review:reviewer` (SQL injection ở filter) | W4 |
| W4 | `dev:dev` | `review:reviewer` (đệ quy workflow, giao dịch) | W5 |
| W5 | `dev:dev` | `review:reviewer` + `ba:ba` (mẫu khớp GitHub Projects và D19) | W6a/W6b/W7 |
| W6a, W6b | `dev:dev` | `review:reviewer` + `tester:authz-check` (bí mật, webhook chéo project) | W9 |
| W7 | `dev:dev` | `review:reviewer` (công thức burn-up) | W9 |
| W8 | `dev:dev` | `review:reviewer` + `dev:aot-auditor` (prompt injection qua `UntrustedContent`, bất biến) | W9 |
| W9 | `dev:dev` | `review:reviewer` + `dev:aot-auditor` | W10 |
| W10 | `dev:dev` | `review:reviewer` + `ba:ba` (không còn màn "chưa bật", mọi việc làm trong `/tasks/`) | W11, W12 |
| W11, W12 | `dev:dev` | `review:reviewer` | W13 |
| W13 | `docs:docs-writer` | `review:reviewer` | — |

## RUN-LOG

Mỗi wave một khối: `### Wn — <ngày>`, commit, output checklist, dòng `DEVIATION` nếu có.

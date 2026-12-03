# PLAN-task-projects — `/tasks/` thành "GitHub Projects" + ADE của riêng mình

## Mục tiêu

`/tasks/` trở thành một "GitHub Projects" của riêng mình và một ADE (Agentic Development Environment, kiểu Orca). Người dùng cuối tự làm mọi thứ trong `/tasks/`, không qua Admin Dashboard, không có màn "chưa bật". Mỗi project tự cắm provider AI để BOT của project làm việc hằng ngày.

| # | Mục đích (nguyên văn người dùng, rút gọn) | Wave |
|---|---|---|
| M1 | Tạo project: mẫu Team planning, Kanban, Feature release, Bug tracker; tạo trống theo view Table, Board, Roadmap; mẫu tạo sẵn trường và view (Team planning có Status, Iteration, Estimate) | W1, W5, W15 |
| M2 | Cấu hình project: tên, repo mặc định, mô tả ngắn, README; Manage access (đọc/ghi/admin); Fields; Workflows; Jira và key GitHub theo từng project | W1, W2, W4, W6, W7, W15 |
| M3 | View Table, Board, Roadmap trên cùng dữ liệu; sprint là trường Iteration (thường 2 tuần) | W2, W3, W16 |
| M4 | Task là item của project: PR, worklog, bình luận, người làm, lịch sử, release; trạng thái board tách khỏi Jira, người dùng tự kéo trạng thái Jira và tự chọn transition để đẩy | W2, W16 (dùng lại phần đã có) |
| M5 | Insights: burn-up, tiến độ theo sprint, thống kê theo trường và theo người; xuất được báo cáo | W8, W10, W17 |
| M6 | Release tự viết ba tài liệu (thay đổi, hướng dẫn sử dụng, bảng ghi nhớ); Copilot soạn từ PR, Jira, dữ liệu dev nhập; sửa nháp rồi publish | W9, W17 |
| M7 | Báo cáo sprint/roadmap ra PDF theo template DOCX cắt section (đã có) | W10, W17 |
| M8 | "lưu trữ và thông tin tái sử dụng những gì đã có s3, vector, graph_db, mcp, harness,... quan trọng tự cắm provider AI là chức năng cực kỳ quan trọng để BOT có thể sử dụng và làm việc hàng ngày. Hãy tưởng tượng đây là ADE tương tự orca." | W11–W14, W15, W17 |

## Khảo sát (số liệu có nguồn, đo 2026-12-03 trên `feat/task-projects` @ `eec0a24`)

### Khối task đã có (PR #27, #28, #29)

| Khối | Bằng chứng |
|---|---|
| 6 module | `ls src/Modules \| grep -i task` → `Copilot.Modules.Tasks`, `.GitHub`, `.History`, `.Jira`, `.Quality`, `.Reports`; `modules.json:15-20` |
| 6 schema, 16 migration | `db/tasks` 4 file (mới nhất `202612072000_sprints.sql`), `db/tasks_github` 3, `db/tasks_history` 3, `db/tasks_jira` 4, `db/tasks_quality` 1, `db/tasks_reports` 1 |
| 6 proto | `proto/copilot/v1/tasks.proto` (18 rpc, `:11-31`), `tasks_github.proto` (16), `tasks_history.proto` (12), `tasks_jira.proto` (12), `tasks_quality.proto` (4), `tasks_reports.proto` (6) |
| gRPC | `src/Channels/Copilot.Channels.Connect/Tasks*GrpcService.cs` (6 file), map ở `ConnectModule.cs:40-44` |
| Web | `web/apps/tasks/src` 49 file; nav `features.ts:9-16`; chọn workspace ở `Shell.tsx:31` |
| Admin Dashboard | trang task: `web/apps/admin-dashboard/src/pages/Tasks.tsx`, `pages/TasksGitHub.tsx`, route `router.tsx:27,36`, mục menu `Shell.tsx` |
| Kịch bản | `tools/Copilot.Scenarios/TasksScenarios*.cs` 24 file, đăng ký từng dòng ở `TasksScenarios.cs:21-22` |
| Quyền | `src/Modules/Copilot.Modules.Identity/Access/Permissions.cs:11`; cấp ở `db/iam/202612031010_tasks_permissions.sql`; vai `owner/admin/developer/member` ở `db/iam/202611272000_roles_v2.sql:16-17` |
| Plan cũ | `cookbook/50-lo-trinh/10-plan-quan-ly-task.md` D1–D37; sổ quyết định cuối là C-62 (`cookbook/00-tong-quan/03-quyet-dinh.md:68`) |
| Tài liệu | `cookbook/20-kien-truc/13-quan-ly-task.md` (246 dòng), `cookbook/30-ui/04-trang-task.md` (147 dòng) |

### Theo từng mục đích: dùng lại / phải đổi / làm mới

**M1 Tạo project.** Dùng lại: `tasks.projects` (`db/tasks/202612031000_tasks.sql:6-12`, chỉ `id, workspace_id, key, name, created_at, updated_at`), `ListTaskProjects` (`Projects/ListTaskProjects.cs:9`). Phải đổi: project chỉ sinh ngầm khi nhập Jira (`Sql/Tasks/EnsureProject.sql:3`, gọi từ `Items/TaskDirectory.cs`, `Tasks.Jira/Sync/JiraIssueSync.cs`); `TaskProject` chỉ 4 trường (`tasks.proto:34-39`). Làm mới: tạo project theo mẫu/trống.

**M2 Cấu hình project.** Dùng lại: `SecretBox`, kết nối Jira theo workspace (`db/tasks_jira/202612032000_tasks_jira.sql:7-35`), GitHub token theo workspace (`db/tasks_github/202612072200_github_modes.sql:11-22`), repo (`db/tasks_github/202612032200_github.sql:27-45`). Phải đổi: GitHub App là cấp máy chủ, một dòng (`tasks_github.app_settings`, `id smallint CHECK (id = 1)`, `202612032200_github.sql:7-15`); policy theo workspace (`tasks.feature_policies`, `202612031000_tasks.sql:118-124`, mọi handler gọi `RequireEnabledAsync`, ví dụ `Journal/AddTaskComment.cs:18`); màn `SettingsFeatureOff.tsx`. Làm mới: mô tả ngắn, README, repo mặc định, thành viên theo project, trường, workflow.

**M3 View.** Dùng lại: `TaskList.tsx`, `BoardColumn.tsx`, `BoardCard.tsx`, `tasks.sprints` (`202612072000_sprints.sql`), `SprintBar/Select/Sheet.tsx`. Phải đổi: sprint là bảng riêng, không thuộc trường. Làm mới: view lưu được, Roadmap.

**M4 Task là item.** Dùng lại toàn bộ: `tasks.items` (`202612031000_tasks.sql:40-59`), `item_events` (`:71`), bình luận (`:87`), worklog (`:102`), `tasks_github.item_prs`, `ListTaskItemReleases` (`tasks_history.proto:29`), trạng thái Jira tách (`db/tasks_jira/202612072100_link_jira_status.sql:4-7`; `tasks_jira.proto:25-32`; `TaskJira.tsx:52`). Phải đổi: `items.status` chuỗi tự do (`Items/ItemRules.cs:44`). Làm mới: giá trị trường, task cha/con.

**M5 Insights.** Dùng lại: `item_events` dựng burn-up; Quality giữ nguyên. Làm mới: burn-up, tiến độ iteration, thống kê theo trường/người, CSV + PDF.

**M6 Release ba tài liệu.** Dùng lại: `tasks_history.releases` (`db/tasks_history/202612032300_history.sql:47-75`, một `body`, bất biến khi published), `ReleaseComposer` gọi `IChatClient` (`Tasks.History/Releases/ReleaseComposer.cs:10,29`). Làm mới: ba tài liệu theo loại.

**M7 PDF.** Dùng lại: `tasks_reports.templates/template_sections/exports` (`db/tasks_reports/202612032100_reports.sql`), `ExportTaskPdf` (`tasks_reports.proto:104-106`), `TemplateRenderer` (`src/Harness/Copilot.Harness/TemplateRenderer.cs`), PDF ở sandbox. Làm mới: phạm vi sprint/roadmap/insights.

**M8 Hạ tầng dùng lại cho ADE (không viết lại):**

| Thành phần | Bằng chứng | Phạm vi hiện tại |
|---|---|---|
| Lưu file S3 / hàng DB | `src/Modules/Copilot.Modules.Files/Storage/FileStore.cs:14` (`SaveAsync(userId, workspaceId, …)`), `IFileBlobStore.cs`, `S3BlobStore.cs`, `RowBlobStore.cs`; bảng `db/files/202611261100_files.sql:5` | workspace |
| Vector store | `Knowledge/Stores/IVectorStore.cs:3`, `BuiltinVectorStore.cs`, `PgVectorStore.cs`, module `Copilot.Modules.Knowledge.Qdrant`; C-54 (`03-quyet-dinh.md:60`): một store mỗi workspace (`builtin`, `pgvector`, `qdrant`) | workspace |
| Đồ thị | `Knowledge/Stores/IGraphIndex.cs:8-17` (`MergeAsync(workspaceId, …)`, `NeighborsAsync`, `ViewAsync`), `PgGraphIndex.cs`; C-53 (`03-quyet-dinh.md:59`): đồ thị là bảng `knowledge.entities/relations`, **thay graph AGE `kgraph`** của C-31 | workspace |
| Nạp tri thức từ task | `Tasks.History/KnowledgeFeed/TimelineKnowledgeWorker.cs:6`, `TimelineKnowledgeSteps.cs:7-8` (dùng `Knowledge.Commands`, `Knowledge.Connectors`); connector `Knowledge/Connectors/IConnectorSource.cs` | workspace |
| Ngữ cảnh chung/riêng | `Knowledge/Context/*` (`IContextReader`, `IContextWriter`, `ContextScope`), plugin `Knowledge/Plugin/ContextTools.cs`, `KnowledgeTools.cs`; C-56 (`03-quyet-dinh.md:62`) | shared/workspace/personal |
| MCP server | `src/Channels/Copilot.Channels.Connect/Mcp/McpEndpoint.cs:21` (`POST /mcp`), `McpRpc.cs:30` (`tools/list` lấy từ `sessions.ToolsAsync(workspace, ct)`), OAuth `McpOAuthEndpoint.cs`, `Identity/OAuth/*Mcp*.cs`; key `iam.api_keys.workspace_id` (`db/iam/202611251010_iam.sql:30-36`) | workspace |
| MCP client | `src/Modules/Copilot.Modules.Tools/Mcp/McpToolSource.cs`, `McpConnections.cs`, `Catalog/ListMcpServers.cs` | workspace |
| Plugin tool | `ToolPlugin` (ví dụ `Tasks.History/Plugin/HistoryTools.cs:15-17`) | workspace |
| Harness | `src/Harness/Copilot.Harness.Abstractions/IAgentRunner.cs:3-8` (`RunAsync(RunRequest)`), bảng `runs.runs` (`db/runs/202611251810_runs.sql:5-7`, có `workspace_id`), `runs.threads`/`messages` (`db/runs/202611251900_threads.sql:3,16`); chuyên gia động `auto` (C-28, C-51) | workspace |
| MAF runner | `src/Hosts/Copilot.MafRunner/PluginLoader.cs:21,36` (`[CopilotAgent]`), `src/Modules/Copilot.Modules.Maf/MafEngine.cs` (C-30) | workspace |
| Provider AI | `llm.connections` (`db/llm/202611251600_llm.sql:5-26`): `owner_kind IN ('instance','workspace','user')`, `provider_type IN ('open_ai_compatible','anthropic','type_safe')`, `secret bytea` niêm phong, `default_model`; `llm.byok_policy` (`:38`), `llm.usage` (`:45`); `Providers/Connections/CreateConnection.cs`, `TestConnection.cs`, `ListMyModels.cs`, `TransferConnection.cs` (C-49); `Providers/Runtime/ConnectionResolver.cs:11` nhận `ProviderScope(WorkspaceId, UserId, …)` (`Harness.Abstractions/ProviderScope.cs:5`) | instance/workspace/user |
| Quyền workspace | `admin` có `provider.write`, `knowledge.manage`, `agent.write`, `tool.write` (`db/iam/202611272000_roles_v2.sql:21`); `developer` có `tool.write`, `knowledge.manage` (`:24`) | workspace |
| Workspace | `iam.workspaces (id, slug, name, created_at, deleted_at)` (`db/iam/202611251010_iam.sql:14-20`); `iam.members` (`:22`) | — |

Kết luận khảo sát M8: **mọi thành phần ADE đều có phạm vi workspace**. Vì vậy cách rẻ và an toàn nhất là mỗi project sở hữu một workspace ẩn (D3); không thêm cột scope project vào Files, Knowledge, Runs, Tools, Providers.

## QUYẾT ĐỊNH ĐÃ CHỐT

Trả lời của người dùng (2026-12-03), nguyên văn:
- U1 "không có project cũ. bạn có thể xoá toàn bộ. project được share cấp quyền cho user, không liên quan workspace"
- U2 "Mọi người, tự vào setting và cấu hình, gỡ bỏ [admin-dashboard]"
- U3 Ba tài liệu release publish cùng lúc với release.
- U4 Insights xuất cả PDF theo template và CSV.
- U5 Đã giải bằng câu 2 (cấu hình theo project, không chép từ workspace).
- U6 Workflow theo đề xuất (7 trigger, action đặt trường; auto-archive/auto-add vào BACKLOG).
- U7 "lưu trữ và thông tin tái sử dụng những gì đã có s3, vector, graph_db, mcp, harness,... quan trọng tự cắm provider AI là chức năng cực kỳ quan trọng để BOT có thể sử dụng và làm việc hàng ngày. Hãy tưởng tượng đây là ADE tương tự orca."

Quyết định:
- D1 Ghi **C-63** cuối bảng `cookbook/00-tong-quan/03-quyet-dinh.md` ở W0: "Task = project chia sẻ theo người dùng, mô hình GitHub Projects + ADE (plan 11)": U1–U7, D3 (workspace ẩn), xoá dữ liệu task cũ, gỡ task khỏi Admin Dashboard, provider AI và BOT theo project. Thay C-57 (bật/tắt theo workspace), C-61/C-62 (phần Admin Dashboard), D32/D34/D37 plan 10.
- D2 Không thêm project .NET mới; không sửa `*.slnx`. Thư mục mới trong `Copilot.Modules.Tasks`: `Projects/`, `Access/`, `Fields/`, `Views/`, `Workflows/`, `Templates/`, `Insights/`, `Bot/`, `Plugin/`.
- D3 **Mỗi project sở hữu một workspace ẩn** (1:1). Lý do: Files/S3, vector store, đồ thị, context, MCP, API key, runs/threads, MAF, provider đều theo `workspace_id` (bảng khảo sát M8); workspace ẩn cho project dùng nguyên các thứ đó mà không sửa module nào, và cô lập tri thức/khoá/chi phí giữa các project. Phương án "thêm cột scope project vào từng module" bị loại vì phải sửa 6 module và mọi câu SQL lọc workspace. Thực hiện: `iam.workspaces` thêm cột `kind text NOT NULL DEFAULT 'standard' CHECK (kind IN ('standard','project'))`; `tasks.projects.workspace_id` là workspace ẩn đó, `UNIQUE (workspace_id)`. Workspace `kind = 'project'` không hiện ở bộ chọn workspace của Chat, Admin Dashboard (`ListWorkspacesAdmin.cs`) và `GetMe` (lọc `kind = 'standard'`).
- D4 **Quyền theo người dùng, không liên quan workspace (U1).** Bảng `tasks.project_members (project_id, user_id, role, added_by, added_at)`, PK `(project_id, user_id)`, `role IN ('owner','admin','write','read')`. Người tạo là `owner`. Nguồn sự thật là `project_members`; `ProjectMembers.SyncAsync` ghi `iam.members` của workspace ẩn trong cùng giao dịch: `owner→owner`, `admin→admin`, `write→developer`, `read→viewer`. Vai workspace thường của người dùng không cho quyền gì trên project.
- D5 Vai `viewer` mới: migration `db/iam/202612100105_viewer_role.sql` thêm vào `iam.roles` (position 40) và cấp `tasks.read`, `knowledge.read` nếu permission đó có trong `Permissions.cs` (không có thì chỉ `tasks.read`). Cấp thêm `tasks.write` cho `developer` đã có (`202612031010_tasks_permissions.sql`).
- D6 Mọi handler task giữ `[RequiresPermission]` hiện có, áp lên workspace ẩn của project; `Access/ProjectAccess.RequireAsync(projectId, userId, ProjectRole, ct)` kiểm `project_members`, project không thấy được trả NotFound (không lộ tồn tại). Quyền: tạo project = **mọi người dùng đã đăng nhập** (U2), kể cả người tự đăng ký; cấu hình mọi thứ (Settings, thành viên, trường, view chung, workflow, Jira, GitHub token/App, webhook, provider AI, BOT, tri thức, MCP key) = `admin`/`owner`; item, giá trị trường, iteration, chạy BOT thủ công = `write`; đọc = `read`; xoá project và chuyển `owner` = `owner`.
- D7 **Xoá dữ liệu task cũ (U1), giữ luật migration chỉ thêm:** migration mới `db/tasks/202612100100_reset.sql` chỉ `TRUNCATE … CASCADE` các bảng dữ liệu của 6 schema `tasks*` (không `DROP`, không đổi kiểu cột). Lý do: `TRUNCATE` xoá dữ liệu nhưng giữ lược đồ, nên các migration cũ vẫn hợp lệ và migration sau thêm cột `NOT NULL` không cần giá trị dựng lại. Không có bước chép/tương thích dữ liệu cũ nào (U5).
- D8 **Bỏ policy theo workspace (U1):** xoá mọi lời gọi `RequireEnabledAsync` và rpc `ListTaskPolicies`/`SetTaskPolicy` khỏi proto và mã; bảng `tasks.feature_policies` để nguyên (migration chỉ thêm) và không còn được đọc. Mọi tính năng luôn bật; không có màn "chưa bật" (`SettingsFeatureOff.tsx` bị xoá).
- D9 **Gỡ toàn bộ task khỏi Admin Dashboard (U2):** xoá `pages/Tasks.tsx`, `pages/TasksGitHub.tsx`, route ở `router.tsx`, mục menu ở `Shell.tsx`; rpc chỉ phục vụ GitHub App cấp máy chủ (`GetTaskGitHubStatus`, `SaveTaskGitHubApp`) bị bỏ; bảng `tasks_github.app_settings` để nguyên, không đọc.
- D10 `tasks.projects` thêm cột: `short_description text NOT NULL DEFAULT ''` (≤ 300), `readme text NOT NULL DEFAULT ''` (≤ 100000), `default_repo_owner text`, `default_repo_name text` (cùng NULL hoặc cùng có), `template text NOT NULL DEFAULT 'none'` (`none`, `team_planning`, `kanban`, `feature_release`, `bug_tracker`, `blank_table`, `blank_board`, `blank_roadmap`), `created_by uuid NOT NULL`, `closed_at timestamptz`, `bot_connection_id uuid`, `bot_model text`. Key project duy nhất theo người tạo không cần: key chỉ duy nhất trong workspace ẩn (unique `(workspace_id, key)` có sẵn).
- D11 Trường: `tasks.project_fields (id, workspace_id, project_id, name, kind, position, settings jsonb, created_at, updated_at)`, `kind IN ('status','iteration','number','date','text','single_select','sub_issues_progress','builtin')`, `UNIQUE (project_id, lower(name))`; đúng một `status`, tối đa một `iteration` mỗi project. `builtin`: `Title`, `Assignees`, `Labels`, `Repository`, `Linked pull requests`, `Story points`, `Parent issue`, không xoá được.
- D12 Lựa chọn: `tasks.field_options (id, workspace_id, field_id, name, color, category, position)`, `category IN ('todo','in_progress','done')` bắt buộc với `status`. Trường Status ghi vào chính `items.status` + `items.status_category`; `ItemWriter` từ chối status ngoài lựa chọn (nguồn `copilot`); nguồn `jira` không ghi status board (D29 plan 10 giữ nguyên).
- D13 Iteration dùng lại `tasks.sprints`: thêm `field_id uuid`, `duration_days integer NOT NULL DEFAULT 14`; `items.sprint_id` là giá trị trường Iteration; "Thêm iteration" sinh dòng kế tiếp sau `ends_on` cuối.
- D14 Giá trị trường khác: `tasks.item_field_values (workspace_id, item_id, field_id, text_value, number_value, date_value, option_id, updated_at)`, PK `(item_id, field_id)`, CHECK đúng một cột giá trị; ghi qua `ItemWriter.ApplyAsync`, `item_events.field = 'field:<field_id>'`.
- D15 Sub-issues: `items.parent_id uuid` cùng project; `sub_issues_progress` = con `done` / tổng con trực tiếp, tính khi đọc.
- D16 View: `tasks.project_views (id, workspace_id, project_id, name, layout, position, config jsonb, created_by, created_at, updated_at)`, `layout IN ('table','board','roadmap')`; `config` là record C# + `JsonSerializerContext`: `filter` (cú pháp `field:value` như GitHub, ≤ 500 ký tự, hỗ trợ `@me`, `@current`), `sort`, `group_by`, `column_field`, `visible_fields`, `start_field`, `target_field`, `zoom` (`month|quarter|year`). Roadmap dùng hai trường `date` hoặc dải ngày của trường `iteration`.
- D17 Một rpc dữ liệu cho mọi view: `ListProjectItems(project_id, view_id, page)`; lọc/sắp/nhóm ở server bằng SQL tham số hoá trong `.sql`.
- D18 Workflow (U6): `tasks.project_workflows (id, workspace_id, project_id, trigger, action jsonb, enabled, updated_at)`, `UNIQUE (project_id, trigger)`; trigger `item_added`, `item_reopened`, `item_closed`, `pr_linked`, `pr_merged`, `review_approved`, `changes_requested`; action duy nhất `{"set_field": field_id, "option_id": …}`. Auto-archive, auto-add từ repo vào BACKLOG.
- D19 Workflow chạy đồng bộ trong giao dịch của `ItemWriter`, không broker; extension point `ITaskWorkflowTrigger.FireAsync(workspaceId, itemId, trigger, ct)` cho GitHub; cờ `fromWorkflow` chặn đệ quy.
- D20 Mẫu project là dữ liệu tĩnh `Templates/ProjectTemplates.cs`:
  - Team planning: Status (Todo/In progress/Done), Iteration 14 ngày (3 iteration đầu, bắt đầu thứ Hai tuần hiện tại), Estimate (number), Priority (P0/P1/P2), Size (XS/S/M/L/XL); view "Backlog" (table), "Team board" (board), "Current iteration" (table, `iteration:@current`), "Roadmap" (roadmap theo Iteration); workflow `item_added`→Todo, `item_closed`→Done, `pr_merged`→Done, `item_reopened`→Todo.
  - Kanban: Status (Backlog/Ready/In progress/In review/Done); view "Board", "Table"; workflow `item_added`→Backlog, `pr_linked`→In review, `pr_merged`→Done, `item_closed`→Done.
  - Feature release: Status (Todo/In progress/Done), Iteration 14 ngày, Release (single select), Start date, Target date; view "Prioritized backlog", "Status board", "Roadmap" (Start/Target date), "Bugs" (`label:bug`); workflow `item_added`→Todo, `pr_merged`→Done.
  - Bug tracker: Status (Needs triage/Todo/In progress/Done), Severity (Critical/High/Medium/Low), Priority; view "Triage" (`status:"Needs triage"`), "Board", "My items" (`assignee:@me`); workflow `item_added`→Needs triage, `pr_merged`→Done, `item_reopened`→Todo.
  - Trống Table/Board/Roadmap: Status (Todo/In progress/Done) + một view theo layout; roadmap thêm Start date, Target date.
  - Mọi mẫu thêm `sub_issues_progress` và các `builtin`.
- D21 `CreateTaskProject` chạy một giao dịch: tạo workspace ẩn (`kind='project'`, slug `p-<uuid rút gọn>`), project, `owner`, đồng bộ `iam.members`, trường, iteration, view, workflow theo mẫu. Lỗi thì không còn gì. Xoá project (`owner`) = `DeleteWorkspace` hiện có cho workspace ẩn (`Identity/Workspaces/DeleteWorkspace.cs`), không viết đường xoá riêng.
- D22 Jira theo project: kết nối Jira theo workspace hiện có **chính là** theo project vì workspace ẩn (D3); không thêm cột. Nhập issue đổ vào project của workspace ẩn, không gọi `EnsureProject` sinh project mới. Quyền theo D6.
- D23 GitHub theo project: chế độ token dùng nguyên `tasks_github.workspace_settings` (workspace ẩn). Chế độ App chuyển về project: bảng mới `tasks_github.workspace_apps (workspace_id PK, app_id, client_id, private_key bytea, webhook_secret bytea, client_secret bytea, key_version, updated_by, updated_at)`; đọc App của project thay cho `app_settings`. Webhook App theo project: `/api/webhooks/github/app/{workspaceId}` xác thực bằng `webhook_secret` của project; route App toàn máy bị bỏ. Trigger `pr_*` gọi `ITaskWorkflowTrigger` (D18).
- D24 Insights (`Insights/`, quyền `read`): `GetProjectBurnup`, `GetIterationProgress`, `GetProjectBreakdown` (theo trường, `Assignees` cho theo người), `ExportProjectInsightsCsv` (UTF-8 BOM, lưu qua `FileStore.SaveAsync` với workspace ẩn); `BurnupSvg` dựng SVG bằng chuỗi C#. Module Quality giữ nguyên.
- D25 Release ba tài liệu (U3): `tasks_history.release_documents (id, workspace_id, release_id, kind, body, draft_source jsonb, updated_by, updated_at)`, `kind IN ('changes','user_guide','cheat_sheet')`, `UNIQUE (release_id, kind)`, bất biến khi release published. `DraftTaskRelease` thêm `kind`; `ReleaseComposer` ba prompt, nguồn PR, Jira đã kéo, mô tả task, ghi chú worklog, mục lịch sử, `manual_notes`, **và tri thức project** (`knowledge_search` trên workspace ẩn); nội dung ngoài bọc `UntrustedContent`. `PublishTaskRelease` publish release cùng cả ba tài liệu một lượt; `body` = `changes`. Chat client lấy theo provider của project (D27).
- D26 PDF (U4): rpc `ExportTaskProjectReport(project_id, kind, iteration_id, view_id, template_id, labels)` ở `tasks_reports.proto`, `kind IN ('sprint','roadmap','insights')`; dữ liệu `project`, `iteration`, `items`, `burnup_svg`, `breakdown` cho `TemplateRenderer`; đường PDF sandbox có sẵn.
- D27 **Provider AI theo project (U7):** kết nối là `llm.connections` `owner_kind = 'workspace'` của workspace ẩn, tạo bằng `CreateConnection`/`TestConnection`/`RotateConnectionKey`/`DeleteConnection` có sẵn (key niêm phong `SecretBox`, giá và usage theo C-34 giữ nguyên). Project chọn `bot_connection_id` + `bot_model` (D10). Mọi lời gọi model của task (BOT, release, báo cáo, review) dùng `ProviderScope(WorkspaceId = workspace ẩn, UserId = người kích hoạt hoặc NULL với BOT)`; `ConnectionResolver` giữ thứ tự hiện có. Không có kết nối project thì dùng kết nối `user` của người kích hoạt; BOT chạy nền không có người dùng thì báo "Chưa cắm provider" trong luồng BOT, không dùng kết nối `instance`. Dev và kịch bản dùng provider giả (không gọi GPU, theo luật máy).
- D28 **BOT của project:** chuyên gia động `auto` (C-28) chạy qua `IAgentRunner.RunAsync` trên workspace ẩn, có plugin task (D29) + `knowledge_search`/context tools + tool GitHub/History có sẵn. Bảng `tasks.bot_jobs (id, workspace_id, project_id, kind, cron, timezone, enabled, settings jsonb, next_run_at, locked_at, lease_id, last_run_id, updated_by, updated_at)`, `kind IN ('daily_digest','triage','pr_review','release_draft','sprint_report')`; worker `BotJobWorker` theo mẫu C-55 (`FOR UPDATE SKIP LOCKED`, lease, không broker). Mỗi lần chạy ghi một `runs.runs` và thêm tin vào thread cố định "BOT" của project (`runs.threads` của workspace ẩn); mọi thay đổi BOT ghi `item_events.source = 'copilot'` với `actor_person_id` là person "BOT" của project. Tool có side-effect (đổi trạng thái, đẩy Jira, merge) đi qua cơ chế duyệt hiện có (`runs.approvals`), trừ `set_field` trên trường board và thêm bình luận. Chạy thủ công: `RunProjectBot(project_id, kind)` (`write`).
- D29 **Plugin task cho BOT và MCP:** `Plugin/TaskTools.cs` (`ToolPlugin` như `HistoryTools.cs:17`): `task_list` (theo view/filter), `task_get`, `task_create`, `task_update`, `task_set_field`, `task_comment`, `task_worklog_add`, `project_fields`, `project_insights`. Tool kiểm `ProjectAccess` theo người gọi (BOT: vai `write`).
- D30 **Tri thức project:** dùng Knowledge của workspace ẩn (vector store, đồ thị bảng C-53, context C-56). Nạp: README, mô tả task + bình luận, ba tài liệu release đã publish, dòng thời gian (đã có `TimelineKnowledgeWorker`), file đính kèm. Feeder `ProjectKnowledgeFeed` trong `Tasks.History/KnowledgeFeed/` theo mẫu `TimelineKnowledgeSteps.cs`; store vector chọn được trong Settings project bằng rpc Knowledge có sẵn (C-54).
- D31 **MCP của project:** dùng `/mcp` có sẵn; API key/OAuth gắn workspace ẩn ⇒ `tools/list` (`McpRpc.cs:30`) trả plugin task + tri thức của project. Settings project có mục MCP: URL, tạo/thu hồi key (rpc Identity có sẵn), đoạn cấu hình cho Claude Code/Codex. MCP client ngoài (`Tools/Mcp/McpConnections.cs`) cấu hình theo project để BOT gọi tool ngoài.
- D32 Web (D3, U2): `/` = danh sách project của người dùng + "Tạo project" (khối "Bắt đầu từ mẫu" 4 thẻ, khối "Trống" Table/Board/Roadmap); bỏ bộ chọn workspace (`Shell.tsx:31`). `/p/$key/v/$viewId`, `/p/$key/i/$itemId` (dùng lại `TaskDetail.tsx` + khối PR, worklog, bình luận, sự kiện, release, Jira), `/p/$key/insights`, `/p/$key/releases`, `/p/$key/bot` (thread BOT, dùng lại `ChatWidget.tsx`/`useTaskChat.ts`), `/p/$key/settings/{general,access,fields,workflows,integrations,ai,bot,knowledge,mcp}`. `$key` là key project duy nhất theo người dùng nên route dùng `project_id` khi trùng: route thật `/p/$projectId/…`, hiển thị key.
- D33 Mỗi wave có kịch bản `(stack)` riêng `tools/Copilot.Scenarios/TasksScenarios.P11Wn.cs` + một dòng ở `TasksScenarios.cs`; kịch bản xoá project tạo ra (kéo theo workspace ẩn, key, kết nối) trong `finally`. Kịch bản cũ dựa trên policy/Admin/GitHub App máy chủ (`TasksScenarios.W11Settings.cs`, `TasksScenarios.W12Defaults.cs`, phần App trong `TasksScenarios.GitHub*.cs`) sửa hoặc gỡ đăng ký ở wave làm đổi hành vi đó. Không có wave viết unit test.
- D34 Phiên chính chạy `(stack)` gom bốn lượt: sau W5, sau W10, sau W14, ở W18. Dựng `deploy/local/init.sh && docker compose -f compose.local.yaml up -d`, tắt `docker compose -f compose.local.yaml down` ngay sau lượt.

## Luật xử lý mơ hồ

Gặp chỗ plan không nói: chọn theo **an toàn hơn > tiện hơn**, **đo được > suy diễn**, **ít bề mặt công khai > nhiều**; làm tiếp; ghi một dòng `DEVIATION: <wave> <việc> <lựa chọn> <lý do>` vào RUN-LOG. Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug

- Mỗi project có một workspace ẩn (D3); bảng task vẫn có `workspace_id`.
- `iam.members` của workspace ẩn là bản sao do `project_members` sinh ra (D4).
- `tasks.feature_policies`, `tasks_github.app_settings` còn trong DB nhưng không được đọc (D8, D9; migration chỉ thêm).
- Migration `TRUNCATE` dữ liệu task cũ (D7): người dùng xác nhận không có project cũ.
- Không có broker; workflow đồng bộ, BOT là worker Postgres `SKIP LOCKED`.
- Server gọi Jira, GitHub, provider AI qua HTTPS và sandbox qua HTTP nội bộ.
- BOT không dùng kết nối `instance` (D27).
- `items.story_points` (Jira) khác trường `Estimate`.
- Tối đa một trường Iteration mỗi project; sub-issues chỉ đếm con trực tiếp; mẫu project là mã.
- Không có auto-archive, auto-add từ repo (U6).
- Đồ thị là bảng `knowledge.entities/relations` (C-53), không phải graph AGE `kgraph`.
- Không viết unit test; dev và kịch bản dùng Jira/GitHub/provider giả.

## Luật chung cho mọi prompt sub-agent

Đọc `CLAUDE.md`, `cookbook/00-tong-quan/04-them-tinh-nang.md`, mục QUYẾT ĐỊNH ĐÃ CHỐT và mục wave của mình. Mã tiếng Anh, không comment, mỗi type một file, hàm ≤ 40 dòng. SQL chỉ trong `.sql` có header `-- copilot:query`, mọi câu lọc `workspace_id`; migration chỉ thêm (ngoại lệ duy nhất `TRUNCATE` của D7). Handler giữ `[RequiresPermission]` và gọi `ProjectAccess.RequireAsync` khi có project/item (D6). AOT: `System.Text.Json` source-gen, không reflection. Dùng lại module có sẵn qua DI, không sao chép mã của Files/Knowledge/Providers/Runs/Tools. Chuỗi UI mới viết tiếng Việt trong `t()` kèm bản EN ở `web/packages/ui/src/locales/en.ts`. Không chạm file ngoài Ownership. Không dựng stack (D34). Xong thì chạy "Kiểm chung" + checklist wave, dán output vào RUN-LOG, đề xuất message commit.

Kiểm chung:
```bash
dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly 2>&1 | tail -1                  # PASS: "0 Error(s)"
dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . | tail -1          # PASS: "0 enforced violations"
(cd proto && buf lint) && echo OK                                                         # PASS: OK
for p in $(git ls-files '*.csproj' | grep -v '^tools/prototypes/'); do grep -q "Path=\"$p\"" Copilot.slnx || echo "MISSING $p"; done   # PASS: không in gì
git diff --name-only main... -- 'db/' | xargs -r grep -nE "DROP |ALTER COLUMN .* TYPE" ; echo done   # PASS: chỉ in "done"
```
Khối kiểm web:
```bash
(cd web && npm run gen && npm run build -w apps/tasks -w apps/admin-dashboard) 2>&1 | tail -3   # PASS: không có "error"
(cd web && node scripts/i18n-check.mjs)                                                         # PASS: exit 0
(cd web && node scripts/strip-comments.mjs --assert)                                            # PASS: exit 0
```
Lệnh kịch bản (ký hiệu `SCN` trong checklist):
```bash
dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts
```

## Ownership (file độc quyền theo wave)

| Wave | File/thư mục độc quyền |
|---|---|
| W0 | `cookbook/00-tong-quan/03-quyet-dinh.md` (dòng C-63), `cookbook/README.md`, file plan này |
| W1 | `db/tasks/202612100100_reset.sql`, `db/iam/202612100105_viewer_role.sql`, `db/iam/202612100106_workspace_kind.sql`, `db/tasks/202612100110_projects.sql`, `src/Modules/Copilot.Modules.Tasks/Projects/**`, `Access/**`, `Policies/**`, `Sql/Tasks/Project*.sql`, `Persistence/Project*Row.cs`, `src/Modules/Copilot.Modules.Identity/Workspaces/ListWorkspacesAdmin.cs`, `Identity/Workspaces/GetMe.cs`, `Identity/Access/Permissions.cs`, `Identity/Sql/**/` (chỉ câu lọc `kind`) |
| W2 | `db/tasks/202612100200_fields.sql`, `Tasks/Fields/**`, `Items/ItemWriter.cs`, `Items/ItemRules.cs`, `Items/ItemPatching.cs`, `Sprints/**`, `Sql/Tasks/Field*.sql`, `Persistence/Field*Row.cs` |
| W3 | `db/tasks/202612100300_views.sql`, `Tasks/Views/**`, `Sql/Tasks/View*.sql`, `Sql/Tasks/ListProjectItems*.sql` |
| W4 | `db/tasks/202612100400_workflows.sql`, `Tasks/Workflows/**`, `Extensibility/ITaskWorkflowTrigger.cs`, `Items/ItemWriter.cs`, `Sql/Tasks/Workflow*.sql` |
| W5 | `Tasks/Templates/**`, `Projects/CreateTaskProject.cs` |
| W6 | `src/Modules/Copilot.Modules.Tasks.Jira/**`, `proto/copilot/v1/tasks_jira.proto`, `src/Channels/Copilot.Channels.Connect/TasksJiraGrpcService.cs`, `tools/Copilot.Scenarios/TasksScenarios.Jira*.cs`, `TasksScenarios.W10Jira.cs` |
| W7 | `src/Modules/Copilot.Modules.Tasks.GitHub/**`, `db/tasks_github/202612100700_workspace_apps.sql`, `proto/copilot/v1/tasks_github.proto`, `TasksGitHubGrpcService.cs`, `src/Hosts/Copilot.Server/Http/GitHubWebhookEndpoints.cs`, `tools/Copilot.Scenarios/TasksScenarios.GitHub*.cs`, `TasksScenarios.W10GitHub*.cs` |
| W8 | `Tasks/Insights/**`, `Sql/Tasks/Insight*.sql`, `Persistence/Insight*Row.cs` |
| W9 | `src/Modules/Copilot.Modules.Tasks.History/Releases/**`, `db/tasks_history/202612100900_release_documents.sql`, `proto/copilot/v1/tasks_history.proto`, `TasksHistoryGrpcService.cs` |
| W10 | `src/Modules/Copilot.Modules.Tasks.Reports/**`, `proto/copilot/v1/tasks_reports.proto`, `TasksReportsGrpcService.cs` |
| W11 | `Tasks/Ai/**`, `Sql/Tasks/ProjectAi*.sql` |
| W12 | `src/Modules/Copilot.Modules.Tasks.History/KnowledgeFeed/**` |
| W13 | `Tasks/Plugin/**` |
| W14 | `db/tasks/202612101400_bot_jobs.sql`, `Tasks/Bot/**`, `Sql/Tasks/Bot*.sql`, `Persistence/Bot*Row.cs` |
| W15 | `web/apps/tasks/src/Project*.tsx`, `CreateProject*.tsx`, `main.tsx`, `Shell.tsx`, `features.ts`, `Settings*.tsx`, `web/apps/admin-dashboard/src/pages/Tasks.tsx`, `pages/TasksGitHub.tsx`, `web/apps/admin-dashboard/src/router.tsx`, `web/apps/admin-dashboard/src/Shell.tsx` |
| W16 | `web/apps/tasks/src/View*.tsx`, `Roadmap*.tsx`, `Board*.tsx`, `TaskList.tsx`, `TasksPage.tsx`, `TaskDetail.tsx`, `TaskFields.tsx`, `Sprint*.tsx`, `taskData.ts` |
| W17 | `web/apps/tasks/src/Insights*.tsx`, `Release*.tsx`, `ReportExport*.tsx`, `Bot*.tsx`, `ChatWidget.tsx`, `useTaskChat.ts` |
| W18 | `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/30-ui/04-trang-task.md`, `cookbook/00-tong-quan/03-quyet-dinh.md` (C-63), file plan này |

Đường dẫn ngắn `Tasks/…`, `Items/…`, `Sql/…`, `Persistence/…`, `Extensibility/…` nằm dưới `src/Modules/Copilot.Modules.Tasks/`.

**File chung** (mỗi wave chỉ thêm khối của mình; phiên chính gộp tuần tự): `proto/copilot/v1/tasks.proto`, `src/Channels/Copilot.Channels.Connect/TasksGrpcService.cs`, `src/Modules/Copilot.Modules.Tasks/TasksModule.cs`, `Persistence/TasksSql.cs` (W1–W5, W8, W11, W13, W14 — các wave này không chạy song song với nhau), `tools/Copilot.Scenarios/TasksScenarios.cs` (một dòng mỗi wave), `web/packages/ui/src/locales/en.ts`, `web/packages/client/src/gen/**`.

## Bảng phụ thuộc và đợt chạy

Người dùng muốn đi từng bước: mỗi wave xong, kiểm, commit, rồi mới giao wave kế. Song song chỉ ở các đợt ghi dưới (không chung file, không chờ nhau).

| Đợt | Wave | Cần | Song song trong đợt |
|---|---|---|---|
| 0 | W0 repo kiểm được + C-63 | — | — |
| 1 | W1 project = workspace ẩn, thành viên, xoá dữ liệu cũ, bỏ policy | W0 | — |
| 2 | W2 trường, Iteration, sub-issues | W1 | — |
| 3 | W3 view | W2 | — |
| 4 | W4 workflow | W3 | — |
| 5 | W5 mẫu project | W4 | — |
| — | `(stack)` lượt 1 (W1–W5) | W5 | — |
| 6 | W6 Jira · W7 GitHub + App theo project · W8 insights | W5 | W6 ∥ W7 ∥ W8 |
| 7 | W9 ba tài liệu release · W10 PDF | W8 | W9 ∥ W10 |
| — | `(stack)` lượt 2 (W6–W10) | W10 | — |
| 8 | W11 provider AI theo project | W10 | — |
| 9 | W12 tri thức project · W13 plugin task + MCP | W11 | W12 ∥ W13 |
| 10 | W14 BOT | W12, W13 | — |
| — | `(stack)` lượt 3 (W11–W14) | W14 | — |
| 11 | W15 web: project, tạo, Settings, gỡ Admin Dashboard | W14 | — |
| 12 | W16 web view · W17 web insights/release/BOT | W15 | W16 ∥ W17 |
| 13 | W18 tài liệu + `(stack)` lượt 4 + gác comment | mọi wave | — |

## Wave 0 — làm repo kiểm được, ghi quyết định

### Prompt sub-agent (vai `devops:devops` rồi `docs:docs-writer`)
1. Ở worktree `feat/task-projects`, chạy "Kiểm chung" và "Khối kiểm web"; lỗi thì sửa tối thiểu cho PASS, ghi `DEVIATION` nếu chạm file ngoài Ownership.
2. Build để có `tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll` và `tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll`.
3. Thêm dòng C-63 cuối bảng `cookbook/00-tong-quan/03-quyet-dinh.md` theo D1, ngày 2026-12-03, trạng thái `Hiệu lực`.
4. Đảm bảo `cookbook/README.md:16` có link `[11 Plan task projects (GitHub Projects + ADE)](50-lo-trinh/11-plan-task-projects.md)`.

### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly 2>&1 | tail -1` → PASS "0 Error(s)"
- `test -f tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll && test -f tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll && echo OK` → PASS OK
- `grep -c "^| C-63 " cookbook/00-tong-quan/03-quyet-dinh.md` → PASS 1
- `grep -c "11-plan-task-projects.md" cookbook/README.md` → PASS 1
- `kn-plan-lint cookbook/50-lo-trinh/11-plan-task-projects.md | tail -1` → PASS "Kết quả: 10/10 PASS"

Commit: `docs(tasks): 📝 C-63 task projects and ADE`

## Wave 1 — project = workspace ẩn, thành viên, xoá dữ liệu cũ, bỏ policy

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks/202612100100_reset.sql`: `TRUNCATE` mọi bảng dữ liệu của `tasks`, `tasks_jira`, `tasks_github`, `tasks_history`, `tasks_quality`, `tasks_reports` bằng một lệnh `TRUNCATE … CASCADE` (D7). Lấy danh sách bảng bằng `grep -hE "CREATE TABLE tasks" db/tasks*/*.sql`.
2. `db/iam/202612100106_workspace_kind.sql`: cột `kind` (D3). `db/iam/202612100105_viewer_role.sql`: vai `viewer` (D5).
3. `db/tasks/202612100110_projects.sql`: cột D10, `UNIQUE (workspace_id)` cho `tasks.projects`, bảng `tasks.project_members` (D4).
4. `Access/ProjectRole.cs`, `Access/ProjectAccess.cs`, `Access/ProjectMembers.cs` (`SyncAsync` ghi `iam.members` qua SQL của module Tasks trong `.sql`, cùng giao dịch).
5. `Projects/`: `CreateTaskProject` (bản tối thiểu, template `none`, theo D21 phần workspace ẩn + owner), `GetTaskProject`, `UpdateTaskProject`, `CloseTaskProject`, `DeleteTaskProject` (owner, gọi `DeleteWorkspace` có sẵn), `ListTaskProjects` (chỉ project người gọi là thành viên, mọi workspace ẩn). `[RequiresPermission]` của `CreateTaskProject`: chỉ cần đăng nhập (D6).
6. `Access/`: `ListProjectMembers`, `SetProjectMember` (mời theo email người dùng có tài khoản), `RemoveProjectMember` (không xoá `owner`), `TransferProjectOwner`.
7. Xoá `Policies/**`, mọi `RequireEnabledAsync` trong 6 module task, rpc `ListTaskPolicies`/`SetTaskPolicy` (D8). Gọi `ProjectAccess.RequireAsync` ở `Items/*`, `Journal/*`, `Sprints/*`.
8. Identity: `ListWorkspacesAdmin.cs`, `GetMe.cs` lọc `kind = 'standard'` (D3).
9. Proto `tasks.proto` + `TasksGrpcService.cs`: 9 rpc trên. Gỡ đăng ký `TasksW11SettingsScenarios`, `TasksW12DefaultsScenarios` khỏi `TasksScenarios.cs` (dựa trên policy).
10. `TasksScenarios.P11W1.cs`: user A tạo project ⇒ owner, workspace ẩn không có trong `GetMe`; user B không thấy; mời B `read` ⇒ đọc được, sửa bị từ chối; `write` ⇒ sửa được; B là admin workspace thường khác cũng không thấy project; xoá project dọn workspace ẩn.

### Checklist
- `Kiểm chung` → PASS
- `grep -rn "RequireEnabledAsync" src/Modules | grep -v /obj/ | wc -l` → PASS 0
- `grep -cE "rpc (CreateTaskProject|GetTaskProject|UpdateTaskProject|CloseTaskProject|DeleteTaskProject|ListProjectMembers|SetProjectMember|RemoveProjectMember|TransferProjectOwner)\(" proto/copilot/v1/tasks.proto` → PASS 9
- `grep -c "TRUNCATE" db/tasks/202612100100_reset.sql` → PASS ≥ 1
- `(stack)` `SCN 2>&1 | grep -E "P11W1" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ projects shared per user on hidden workspaces`

## Wave 2 — trường, Iteration, sub-issues

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks/202612100200_fields.sql`: `project_fields`, `field_options`, `item_field_values` (D11, D12, D14); `sprints` thêm `field_id`, `duration_days` (D13); `items.parent_id` + FK + index (D15).
2. `Fields/`: `ListProjectFields`, `CreateProjectField`, `UpdateProjectField`, `DeleteProjectField` (không xoá `status`, `builtin`, `sub_issues_progress`), `SetFieldOptions`, `AddIteration`, `SetItemFieldValue`, `SetItemParent`. Cấu hình: `admin`; giá trị: `write`.
3. `ItemRules.cs`, `ItemWriter.cs`: status theo lựa chọn (D12), ghi `item_events` cho giá trị (D14).
4. `Sprints/` nhận `field_id`; `GetTaskItem`/`ListTaskItems` trả `field_values`, `parent_id`, `sub_issues {done,total}`.
5. Proto + gRPC: 8 rpc. `TasksScenarios.P11W2.cs`: trường các kind, status ngoài lựa chọn bị từ chối, xoá Status bị từ chối, thêm iteration 14 ngày, 2 con 1 done ⇒ `1/2`.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (ListProjectFields|CreateProjectField|UpdateProjectField|DeleteProjectField|SetFieldOptions|AddIteration|SetItemFieldValue|SetItemParent)\(" proto/copilot/v1/tasks.proto` → PASS 8
- `(stack)` `SCN 2>&1 | grep -E "P11W2" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project fields, iteration field, sub-issues`

## Wave 3 — view Table, Board, Roadmap (dữ liệu)

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks/202612100300_views.sql`: `project_views` (D16).
2. `Views/ViewConfig.cs` + `ViewJsonContext.cs`; `Views/ViewFilter.cs` phân tích filter thành tham số (`status:`, `assignee:@me`, `label:`, `iteration:@current`, `<tên trường>:<giá trị>`, `is:open|closed`, chữ tự do); sai cú pháp trả lỗi validation có vị trí.
3. `Views/`: `ListProjectViews`, `CreateProjectView`, `UpdateProjectView`, `DeleteProjectView` (không xoá view cuối), `ListProjectItems` (D17; trả `groups[]`; roadmap trả `start`, `target`).
4. SQL tham số mảng, không ghép chuỗi. Proto + gRPC: 5 rpc. `TasksScenarios.P11W3.cs`: board đúng số cột, `iteration:@current`, roadmap theo date, filter sai.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (ListProjectViews|CreateProjectView|UpdateProjectView|DeleteProjectView|ListProjectItems)\(" proto/copilot/v1/tasks.proto` → PASS 5
- `grep -rnE '\$"(SELECT|WITH|UPDATE|INSERT)' src/Modules/Copilot.Modules.Tasks/Views | wc -l` → PASS 0
- `(stack)` `SCN 2>&1 | grep -E "P11W3" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ saved views for table, board, roadmap`

## Wave 4 — workflow

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks/202612100400_workflows.sql`: `project_workflows` (D18).
2. `Extensibility/ITaskWorkflowTrigger.cs`, `Workflows/WorkflowEngine.cs` (D19).
3. `ItemWriter.cs`: `item_added` sau tạo; sang `done` ⇒ `item_closed`; rời `done` ⇒ `item_reopened`; bỏ qua khi `fromWorkflow`.
4. `Workflows/ListProjectWorkflows` (`read`), `SaveProjectWorkflow` (`admin`). Proto + gRPC: 2 rpc.
5. `TasksScenarios.P11W4.cs`: item mới ⇒ Todo; đóng ⇒ Done; tắt ⇒ không đổi; không đệ quy.

### Checklist
- `Kiểm chung` → PASS
- `test -f src/Modules/Copilot.Modules.Tasks/Extensibility/ITaskWorkflowTrigger.cs && echo OK` → PASS OK
- `grep -cE "rpc (ListProjectWorkflows|SaveProjectWorkflow)\(" proto/copilot/v1/tasks.proto` → PASS 2
- `(stack)` `SCN 2>&1 | grep -E "P11W4" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project workflows`

## Wave 5 — mẫu project

### Prompt sub-agent (vai `dev:dev`)
1. `Templates/ProjectTemplate.cs`, `TemplateField.cs`, `TemplateView.cs`, `TemplateWorkflow.cs`, `Templates/ProjectTemplates.cs` đúng 7 mẫu D20.
2. `Projects/CreateTaskProject.cs` nhận `template`, làm đủ D21 trong một giao dịch.
3. Rpc `ListTaskProjectTemplates` (đăng nhập là đủ).
4. `TasksScenarios.P11W5.cs`: mỗi mẫu đúng số trường/view/workflow; Team planning có Status, Iteration, Estimate; key trùng không để lại gì (kể cả workspace ẩn).

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "\"(team_planning|kanban|feature_release|bug_tracker|blank_table|blank_board|blank_roadmap)\"" src/Modules/Copilot.Modules.Tasks/Templates/ProjectTemplates.cs` → PASS 7
- `grep -c "rpc ListTaskProjectTemplates(" proto/copilot/v1/tasks.proto` → PASS 1
- `(stack)` `SCN 2>&1 | grep -E "P11W[1-5]" | grep -c FAIL` → PASS 0 (lượt stack 1)

Commit: `feat(tasks): ✨ project templates`

## Wave 6 — Jira theo project

### Prompt sub-agent (vai `dev:dev`)
1. Bỏ `RequireEnabledAsync` còn sót; mọi handler Jira gọi `ProjectAccess` theo D6 (cấu hình `admin`, nhập/kéo/đẩy `write`).
2. `JiraIssueSync.cs`: nhập vào project của workspace ẩn (D22), không sinh project qua `EnsureProject`.
3. Sửa `TasksScenarios.Jira*.cs`, `TasksScenarios.W10Jira.cs` để tạo project bằng `CreateTaskProject` thay cho bật policy.
4. `TasksScenarios.P11W6.cs` (dùng `FakeJira.cs`): hai project hai kết nối, nhập đúng project; `read` không lưu kết nối; `PullJiraStatus` không đổi status board.

### Checklist
- `Kiểm chung` → PASS
- `grep -rn "EnsureProject" src/Modules/Copilot.Modules.Tasks.Jira | grep -v /obj/ | wc -l` → PASS 0
- `(stack)` `SCN 2>&1 | grep -E "P11W6|Jira" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-jira): ✨ Jira per project`

## Wave 7 — GitHub theo project, App theo project, trigger PR

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks_github/202612100700_workspace_apps.sql`: bảng D23.
2. Đọc App từ `workspace_apps`; bỏ rpc `GetTaskGitHubStatus`, `SaveTaskGitHubApp` (D9); thêm `SaveTaskGitHubProjectApp`, `GetTaskGitHubProjectApp` (`admin`, không trả bí mật).
3. `GitHubWebhookEndpoints.cs`: route `/api/webhooks/github/app/{workspaceId}`, bỏ route App toàn máy; route token giữ.
4. PR gắn item ⇒ `pr_linked`; merged ⇒ `pr_merged`; approved ⇒ `review_approved`; changes requested ⇒ `changes_requested` qua `ITaskWorkflowTrigger`.
5. Sửa `TasksScenarios.GitHub*.cs`, `TasksScenarios.W10GitHub*.cs` theo App theo project. `TasksScenarios.P11W7.cs` (dùng `FakeGitHub.cs`): webhook ký bằng secret project A gửi URL project B ⇒ 401; PR merged ⇒ Done; bí mật không có trong response.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (GetTaskGitHubStatus|SaveTaskGitHubApp)\(" proto/copilot/v1/tasks_github.proto` → PASS 0
- `grep -rc "FireAsync" src/Modules/Copilot.Modules.Tasks.GitHub --include="*.cs" | awk -F: '{s+=$2} END {print (s>=4)?"OK":"FAIL"}'` → PASS OK
- `(stack)` `SCN 2>&1 | grep -E "P11W7|GitHub" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-github): ✨ GitHub token and App per project, PR workflow triggers`

## Wave 8 — Insights + CSV

### Prompt sub-agent (vai `dev:dev`)
1. `Insights/`: `GetProjectBurnup`, `GetIterationProgress`, `GetProjectBreakdown`, `ExportProjectInsightsCsv` (D24); SQL `Insight*.sql`, burn-up bằng `generate_series` + `item_events` `field = 'status_category'`.
2. `Insights/BurnupSvg.cs` public cho W10.
3. Proto + gRPC: 4 rpc. `TasksScenarios.P11W8.cs`: 3 item, 1 done ⇒ ngày cuối `scope=3, done=1`; CSV mở đầu bằng `EF BB BF`.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (GetProjectBurnup|GetIterationProgress|GetProjectBreakdown|ExportProjectInsightsCsv)\(" proto/copilot/v1/tasks.proto` → PASS 4
- `(stack)` `SCN 2>&1 | grep -E "P11W8" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ project insights and CSV export`

## Wave 9 — release ba tài liệu

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks_history/202612100900_release_documents.sql` theo D25, trigger bất biến.
2. `Releases/ReleaseDocumentKind.cs`, `Releases/ReleaseDocumentPrompts.cs` (thay đổi theo nhóm tính năng/sửa lỗi; hướng dẫn theo bước cho người dùng cuối; bảng ghi nhớ một trang); `ReleaseComposer` nhận `kind`, nguồn D25, bọc `UntrustedContent`; chat client theo `ProviderScope` của workspace ẩn.
3. `DraftTaskRelease` thêm `kind`; rpc `ListTaskReleaseDocuments`, `SaveTaskReleaseDocument`; `PublishTaskRelease` publish cả ba (U3). Soạn/sửa `write`, publish `admin`.
4. `TasksScenarios.P11W9.cs` dùng chat giả như `TasksHistoryScenarios.cs`: soạn cả ba ⇒ ba dòng; sửa ⇒ lưu; sau publish sửa bị từ chối.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (ListTaskReleaseDocuments|SaveTaskReleaseDocument)\(" proto/copilot/v1/tasks_history.proto` → PASS 2
- `(stack)` `SCN 2>&1 | grep -E "P11W9|History" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-history): ✨ three release documents drafted by Copilot`

## Wave 10 — PDF sprint/roadmap/insights

### Prompt sub-agent (vai `dev:dev`)
1. `Tasks.Reports`: rpc `ExportTaskProjectReport` (D26), dữ liệu lấy qua DI từ module `tasks` (`ListProjectItems`, `GetProjectBurnup`, `GetProjectBreakdown`, `BurnupSvg`), không đọc thẳng bảng.
2. Ghép `TemplateRenderer` + sandbox PDF có sẵn; quyền `read`.
3. `TasksScenarios.P11W10.cs` dùng `Fixtures/task-template.docx`: PDF sprint > 0 byte; `kind` sai ⇒ validation; người ngoài project ⇒ NotFound.

### Checklist
- `Kiểm chung` → PASS
- `grep -c "rpc ExportTaskProjectReport(" proto/copilot/v1/tasks_reports.proto` → PASS 1
- `(stack)` `SCN 2>&1 | grep -E "P11W(6|7|8|9|10)" | grep -c FAIL` → PASS 0 (lượt stack 2)

Commit: `feat(tasks-reports): ✨ sprint, roadmap, insights PDF`

## Wave 11 — provider AI theo project

### Prompt sub-agent (vai `dev:dev`)
1. `Ai/GetProjectAi.cs`, `Ai/SetProjectAi.cs` (`admin`): đọc/ghi `bot_connection_id`, `bot_model` (D10); kết nối phải là `llm.connections` của workspace ẩn, chưa xoá, `protocol = 'chat'`; model phải có trong `ListMyModels` của kết nối đó.
2. `Ai/ProjectChatClients.cs`: trả `IChatClient` cho project bằng `ProviderScope(workspace ẩn, user|null)` + `Model = bot_model`, theo thứ tự D27; không có kết nối ⇒ lỗi `ProjectAiMissing`.
3. Tạo/test/xoay key/xoá kết nối dùng rpc `ProvidersService` có sẵn với `workspace_id` = workspace ẩn (không thêm rpc mới); kiểm bằng vai `admin` của project có `provider.write` (D4 ánh xạ `admin→admin`).
4. Proto + gRPC: 2 rpc. `TasksScenarios.P11W11.cs` dùng endpoint OpenAI-compatible giả của bộ kịch bản: admin tạo kết nối trong project, chọn model, gọi thử trả lời; `write` không đổi được; kết nối project A không chọn được ở project B.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (GetProjectAi|SetProjectAi)\(" proto/copilot/v1/tasks.proto` → PASS 2
- `(stack)` `SCN 2>&1 | grep -E "P11W11" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ bring-your-own AI provider per project`

## Wave 12 — tri thức project

### Prompt sub-agent (vai `dev:dev`)
1. `KnowledgeFeed/ProjectKnowledgeFeed.cs`, `ProjectKnowledgeSteps.cs` theo mẫu `TimelineKnowledgeSteps.cs`: nạp README, mô tả + bình luận task, ba tài liệu release đã publish vào Knowledge của workspace ẩn (D30), nạp gia tăng theo `updated_at`, xoá nguồn khi item/release bị xoá.
2. Đăng ký worker trong module History; không sửa module Knowledge.
3. `TasksScenarios.P11W12.cs` với embedding giả: sửa README ⇒ `knowledge_search` trên workspace ẩn tìm thấy; project khác không thấy.

### Checklist
- `Kiểm chung` → PASS
- `git diff --name-only HEAD~1 -- src/Modules/Copilot.Modules.Knowledge | wc -l` → PASS 0
- `(stack)` `SCN 2>&1 | grep -E "P11W12" | grep -c FAIL` → PASS 0

Commit: `feat(tasks-history): ✨ project knowledge feed`

## Wave 13 — plugin task cho BOT và MCP

### Prompt sub-agent (vai `dev:dev`)
1. `Plugin/TaskTools.cs` theo D29, mẫu `Tasks.History/Plugin/HistoryTools.cs`; tool ghi đánh dấu `ToolMetadata.SideEffectKey` trừ `task_comment`, `task_set_field`.
2. Đăng ký plugin trong `TasksModule.cs` để `McpRpc.cs:30` (`sessions.ToolsAsync(workspace)`) trả về khi key gắn workspace ẩn.
3. `TasksScenarios.P11W13.cs`: tạo API key cho workspace ẩn, gọi `POST /mcp` `tools/list` ⇒ có `task_list`; `tools/call task_list` trả item của project; key project B không đọc được project A.

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "\"task_(list|get|create|update|set_field|comment|worklog_add)\"|\"project_(fields|insights)\"" src/Modules/Copilot.Modules.Tasks/Plugin/TaskTools.cs` → PASS 9
- `(stack)` `SCN 2>&1 | grep -E "P11W13" | grep -c FAIL` → PASS 0

Commit: `feat(tasks): ✨ task tools for project bot and MCP`

## Wave 14 — BOT của project

### Prompt sub-agent (vai `dev:dev`)
1. `db/tasks/202612101400_bot_jobs.sql`: `bot_jobs` (D28); thêm person "BOT" mỗi project khi tạo (sửa `CreateTaskProject` chỉ một dòng gọi `Bot/BotPerson.EnsureAsync`).
2. `Bot/BotJobWorker.cs` (BackgroundService, `SKIP LOCKED`, lease, giữ 50 lần chạy), `Bot/BotRunner.cs`: dựng `RunRequest` cho chuyên gia `auto` trên workspace ẩn, prompt theo `kind` (`daily_digest`: tóm tắt thay đổi 24h + rủi ro; `triage`: gợi ý trường cho item mới; `pr_review`: review PR mở có gắn task; `release_draft`: gọi `DraftTaskRelease`; `sprint_report`: gọi `ExportTaskProjectReport`), ghi kết quả vào thread "BOT".
3. Rpc `ListProjectBotJobs`, `SaveProjectBotJob` (`admin`), `RunProjectBot` (`write`), `ListProjectBotRuns` (`read`). Không có provider ⇒ ghi lỗi vào thread BOT, không dùng `instance` (D27).
4. `TasksScenarios.P11W14.cs` với provider giả: `RunProjectBot daily_digest` ⇒ có run + tin trong thread BOT; BOT đổi trường qua `task_set_field` ghi `item_events` actor BOT; không có kết nối ⇒ thông báo "Chưa cắm provider".

### Checklist
- `Kiểm chung` → PASS
- `grep -cE "rpc (ListProjectBotJobs|SaveProjectBotJob|RunProjectBot|ListProjectBotRuns)\(" proto/copilot/v1/tasks.proto` → PASS 4
- `grep -c "SKIP LOCKED" src/Modules/Copilot.Modules.Tasks/Sql/Tasks/Bot*.sql | awk -F: '{s+=$2} END {print (s>=1)?"OK":"FAIL"}'` → PASS OK
- `(stack)` `SCN 2>&1 | grep -E "P11W1[1-4]" | grep -c FAIL` → PASS 0 (lượt stack 3)

Commit: `feat(tasks): ✨ project bot with scheduled jobs`

## Wave 15 — web: project, tạo project, Settings, gỡ Admin Dashboard

### Prompt sub-agent (vai `dev:dev`)
1. `main.tsx`: route D32; bỏ bộ chọn workspace ở `Shell.tsx`.
2. `ProjectList.tsx`, `CreateProjectDialog.tsx` (4 thẻ mẫu từ `ListTaskProjectTemplates`, 3 lựa chọn trống, tên, key, mô tả ngắn).
3. `ProjectSettings*.tsx`: General (tên, mô tả, README bằng `MarkdownEditor.tsx`, repo mặc định, đóng/xoá), Access (mời email, Read/Write/Admin, chuyển owner), Fields, Workflows, Integrations (dùng lại `SettingsJira*.tsx`, `SettingsGitHub*.tsx`, `SettingsWebhookGuide.tsx` với workspace ẩn; thêm form App theo project), AI (danh sách kết nối, thêm OpenAI-compatible/Anthropic, test, chọn model), Bot (job, cron, bật/tắt, chạy ngay), Knowledge (store, nguồn đã nạp), MCP (URL, key, đoạn cấu hình).
4. Xoá `SettingsFeatureOff.tsx`, `SettingsFeatures.tsx`; `features.ts` bỏ cờ policy.
5. Admin Dashboard: xoá `pages/Tasks.tsx`, `pages/TasksGitHub.tsx`, route `router.tsx`, mục menu `Shell.tsx` (D9).

### Checklist
- `Kiểm chung` + `Khối kiểm web` → PASS
- `ls web/apps/tasks/src/SettingsFeatureOff.tsx web/apps/admin-dashboard/src/pages/Tasks.tsx web/apps/admin-dashboard/src/pages/TasksGitHub.tsx 2>/dev/null | wc -l` → PASS 0
- `grep -rn "tasks" web/apps/admin-dashboard/src/router.tsx | wc -l` → PASS 0
- `(stack)` `curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8090/tasks/` → PASS 200

Commit: `feat(tasks-web): ✨ projects, templates, project settings; remove tasks from admin dashboard`

## Wave 16 — web: Table, Board, Roadmap, trường trên item

### Prompt sub-agent (vai `dev:dev`)
1. `ViewTabs.tsx`, `ViewFilterBar.tsx`, `ViewTable.tsx` (sửa tại ô, nhóm), `ViewBoard.tsx` (dùng lại `BoardColumn.tsx`, `BoardCard.tsx`, kéo thả), `RoadmapView.tsx` (zoom, kéo đầu thanh).
2. `TaskFields.tsx` trong `TaskDetail.tsx`: trường, task cha, con + tiến độ; giữ khối PR, worklog, bình luận, sự kiện, release, Jira.
3. `Sprint*.tsx` đọc iteration của trường Iteration.

### Checklist
- `Khối kiểm web` → PASS
- `ls web/apps/tasks/src/ViewTable.tsx web/apps/tasks/src/ViewBoard.tsx web/apps/tasks/src/RoadmapView.tsx web/apps/tasks/src/TaskFields.tsx | wc -l` → PASS 4

Commit: `feat(tasks-web): ✨ table, board, roadmap views and item fields`

## Wave 17 — web: Insights, tài liệu release, xuất báo cáo, BOT

### Prompt sub-agent (vai `dev:dev`)
1. `InsightsPage.tsx`: burn-up SVG, tiến độ iteration, theo trường/người; "Xuất CSV", "Xuất PDF" (`ReportExportDialog.tsx`: template, kind, iteration/view).
2. `ReleasePage.tsx`: ba tab, "Copilot soạn" từng tab và cả ba, sửa bằng `MarkdownEditor.tsx`, Publish (admin) cả ba; `ReleasesPage.tsx` theo project.
3. `BotPage.tsx` (`/p/$projectId/bot`): thread BOT dùng lại `ChatWidget.tsx`/`useTaskChat.ts` với workspace ẩn, danh sách lần chạy, nút chạy job; người dùng chat trực tiếp với BOT của project.
4. Nút xuất PDF sprint/roadmap đặt trong `ReportExportDialog.tsx` mở từ `InsightsPage.tsx` (không sửa file của W16).

### Checklist
- `Khối kiểm web` → PASS
- `grep -cE "user_guide|cheat_sheet|USER_GUIDE|CHEAT_SHEET|UserGuide|CheatSheet" web/apps/tasks/src/ReleasePage.tsx` → PASS ≥ 2
- `test -f web/apps/tasks/src/BotPage.tsx && echo OK` → PASS OK

Commit: `feat(tasks-web): ✨ insights, release documents, report export, project bot`

## Wave 18 — tài liệu, chạy toàn bộ, gác comment (đơn luồng, cuối)

### Prompt sub-agent (vai `docs:docs-writer`, phiên chính giữ stack)
1. Viết lại `cookbook/20-kien-truc/13-quan-ly-task.md` (project + workspace ẩn, quyền theo người, trường, view, workflow, mẫu, insights, release documents, provider AI, BOT, tri thức, MCP) và `cookbook/30-ui/04-trang-task.md` theo D32; cập nhật C-63.
2. Phiên chính dựng stack (D34), chạy toàn bộ kịch bản, tắt stack.
3. Chạy `strip-comments.mjs --assert` và CodeGate lần hai.

### Checklist
- `Kiểm chung` + `Khối kiểm web` → PASS
- `grep -cE "workspace ẩn|BOT|MCP|Workflows|Insights" cookbook/20-kien-truc/13-quan-ly-task.md` → PASS ≥ 5
- `(stack)` `SCN 2>&1 | grep -c FAIL` → PASS 0 (lượt stack 4)
- `docker compose -f compose.local.yaml ps -q | wc -l` sau khi tắt → PASS 0

Commit: `docs(tasks): 📝 task projects and ADE architecture`

## Review chéo (reviewer ↔ wave)

Wave commit ngay khi kiểm chung PASS; review chạy trong lúc wave kế được làm. Chỉ trả lỗi chặn (sai so với U1–U7 và D-list, lỗ quyền, rò bí mật, mất/rò dữ liệu, checklist FAIL); nit vào BACKLOG (`cookbook/50-lo-trinh/05-can-sua.md`). Một vòng sửa ở commit `fix(...)`, không hỏi người dùng.

| Wave | Người làm | Reviewer (khác người làm) | Review chạy trong lúc |
|---|---|---|---|
| W0 | `devops:devops`, `docs:docs-writer` | `review:plan-reader` | W1 |
| W1 | `dev:dev` | `review:reviewer` + `tester:authz-check` (quyền không dựa workspace, workspace ẩn không lộ) | W2 |
| W2 | `dev:dev` | `review:reviewer` | W3 |
| W3 | `dev:dev` | `review:reviewer` (SQL injection ở filter) | W4 |
| W4 | `dev:dev` | `review:reviewer` (đệ quy, giao dịch) | W5 |
| W5 | `dev:dev` | `review:reviewer` + `ba:ba` (mẫu khớp GitHub Projects, D20) | W6–W8 |
| W6, W7 | `dev:dev` | `review:reviewer` + `tester:authz-check` (bí mật, webhook chéo project) | W9, W10 |
| W8 | `dev:dev` | `review:reviewer` (công thức burn-up) | W9, W10 |
| W9, W10 | `dev:dev` | `review:reviewer` + `dev:aot-auditor` (prompt injection, bất biến) | W11 |
| W11 | `dev:dev` | `review:reviewer` + `tester:authz-check` (key provider không rò, không dùng `instance` cho BOT) | W12, W13 |
| W12, W13 | `dev:dev` | `review:reviewer` + `tester:authz-check` (tri thức/MCP không chéo project) | W14 |
| W14 | `dev:dev` | `review:reviewer` + `ba:ba` (BOT làm đúng việc hằng ngày, side-effect qua duyệt) | W15 |
| W15 | `dev:dev` | `review:reviewer` + `ba:ba` (không còn màn "chưa bật", không còn task ở Admin Dashboard) | W16, W17 |
| W16, W17 | `dev:dev` | `review:reviewer` | W18 |
| W18 | `docs:docs-writer` | `review:reviewer` | — |

## RUN-LOG

Mỗi wave một khối: `### Wn — <ngày>`, commit, output checklist, dòng `DEVIATION` nếu có.

### W1 — 2026-12-03
- Kiểm chung: build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK; csproj đủ trong slnx; không có `DROP`/`ALTER COLUMN … TYPE` trong 4 migration mới.
- Checklist: `RequireEnabledAsync` trong `src/Modules` = 0; 9 rpc project/member trong `tasks.proto` = 9; `TRUNCATE` trong `202612100100_reset.sql` = 1.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w1-pg`, đã xoá): `PASS db_migrations_applied` (60), `PASS tasks_p11w1_owner_project_hidden_workspace`, `PASS tasks_p11w1_member_roles_read_then_write`, `PASS tasks_p11w1_workspace_role_grants_nothing`, `PASS tasks_p11w1_owner_rules_and_delete` → P11W1 FAIL = 0. Tổng 252/300: 29 FAIL `tasks_jira_*`/`tasks_w10_jira_*` (nhập Jira còn gọi `EnsureProject`, nay vướng `created_by NOT NULL` + `UNIQUE (workspace_id)` — việc của W6, D22), 19 FAIL môi trường (`bge-m3`, `../policies` ngoài worktree).
- Web: `npm run typecheck` OK, `build:chat` OK, `strip-comments --assert` OK, `i18n-check` OK.
- DEVIATION: W1 SQL chạm `iam.*` đặt ở `Sql/Iam/Project*.sql` (CodeGate CPSQL020 cấm folder `Tasks` chạm schema `iam`, và cấm query trộn hai schema); truy vấn project tách khỏi `iam.workspaces`, độ "kind" kiểm bằng `ProjectWorkspaceKind.sql` riêng.
- DEVIATION: W1 DeleteTaskProject không gửi `DeleteWorkspaceCommand` (chỉ `InstanceAdmin` gọi được) mà soft-delete workspace ẩn bằng `ProjectDeleteWorkspace.sql` (cùng câu `UPDATE … deleted_at`, chỉ dòng `kind = 'project'`) và xoá `project_members`.
- DEVIATION: W1 `ProjectAccess.RequireWorkspaceAsync` chỉ áp lên workspace `kind = 'project'`; workspace thường giữ nguyên kiểm `[RequiresPermission]` để luồng cũ (GitHub, History, Reports, Quality) chạy tới khi W6/W7 chuyển sang project. Quản trị viên máy chủ không được miễn: thiếu `project_members` là NotFound.
- DEVIATION: W1 xoá `TasksScenarios.W11Settings.cs`, `TasksScenarios.W12Defaults.cs` (không còn biên dịch được khi bỏ `Policies/**`), bỏ kịch bản `tasks_disabled_when_admin_switches_policy_off`; các khẳng định "tắt tính năng" ở Reports/History/Quality/Releases đổi thành "luôn bật" (D8); `PolicyAsync` của Jira thành no-op (xung đột Jira luôn `manual` vì cài đặt policy không còn được đọc).
- DEVIATION: W1 không chạy `npm run gen` (web là W15): client sinh vẫn còn `listTaskPolicies`; riêng `web/apps/chat/src/Sidebar.tsx` bỏ gọi rpc đã gỡ và luôn hiện link Task.
- DEVIATION: W1 worker History/Quality đọc mọi workspace còn sống qua `Projects/TaskWorkspaces` (thay `TaskPolicies.ListEnabledWorkspacesAsync`).

### W2 — 2026-12-03
- Kiểm chung: build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK; không có `DROP`/`ALTER COLUMN … TYPE` trong `202612100200_fields.sql`.
- Checklist: 8 rpc trường/iteration/sub-issues trong `tasks.proto` = 8.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w2-pg`, đã xoá; `--only runs_seed,tasks_,db_migrations_applied`): `PASS db_migrations_applied` (61), 4 P11W1 PASS, `PASS tasks_p11w2_field_kinds_and_values`, `PASS tasks_p11w2_status_outside_options_rejected`, `PASS tasks_p11w2_delete_status_rejected`, `PASS tasks_p11w2_add_iteration_14_days`, `PASS tasks_p11w2_sub_issues_progress` → P11W2 FAIL = 0. Tổng 70 PASS / 29 FAIL, cả 29 là `tasks_jira_*`/`tasks_w10_jira_*` như W1 (việc W6).
- DEVIATION: W2 rpc theo project dùng `[Access(AccessKind.Authenticated)]` + `ProjectAccess.RequireAsync` (như rpc project của W1), vì `[RequiresPermission]` đòi `workspace_id` trong lệnh.
- DEVIATION: W2 tạo item với status mặc định "To Do" trong project đã có lựa chọn Status thì lấy lựa chọn đầu tiên; status gõ tay khớp lựa chọn không phân biệt hoa thường, category lấy theo lựa chọn. Project chưa có lựa chọn Status nhận mọi status như cũ.
- DEVIATION: W2 `field_values`, `parent_id`, `sub_issues` gắn vào `TaskItem` ở tầng gRPC qua `ListItemFieldDataQuery` (một query cho cả trang); `ItemRow` không đổi để không chạm Jira/GitHub/History.
- DEVIATION: W2 kind `builtin` không tạo được qua rpc (để mẫu W5 sinh); `sub_issues_progress` tối đa một mỗi project; iteration mới tên `Iteration N`, mặc định độ dài của iteration trước, không có thì 14 ngày từ thứ Hai tuần này.

### W3 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK; không có `DROP`/`ALTER COLUMN … TYPE` trong `202612100300_views.sql`.
- Checklist: 5 rpc view trong `tasks.proto` = 5; `$"SELECT|WITH|UPDATE|INSERT` trong `Tasks/Views` = 0.
- Kịch bản (Postgres tạm `copilot/postgres:age`, đã xoá; `--only runs_seed,tasks_p11,db_migrations_applied`): `PASS db_migrations_applied` (62), 4 P11W1 + 5 P11W2 PASS, `PASS tasks_p11w3_board_columns_from_status`, `PASS tasks_p11w3_filter_current_iteration`, `PASS tasks_p11w3_roadmap_by_date_fields`, `PASS tasks_p11w3_bad_filter_and_last_view` → 15/15.
- DEVIATION: W3 rpc view dùng `[Access(AccessKind.Authenticated)]` + `ProjectAccess` như W2; tạo/sửa/xoá view = `admin` (view chung, D6), đọc = `read`.
- DEVIATION: W3 `group_by`/`column_field` là id trường status, single select, iteration hoặc chữ `assignee`; board không có `column_field` thì lấy trường Status. Nhóm "không giá trị" (key rỗng) đứng đầu và chỉ có khi có item; cột option theo thứ tự option, nhóm iteration/người theo tên.
- DEVIATION: W3 roadmap: `start_field` là trường iteration (hoặc cả hai trống mà project có Iteration) thì dùng dải ngày của sprint; còn lại hai trường `date`. `sort` = `created|updated|title|key`, tiền tố `-` để giảm dần; mặc định `created` tăng dần.
- DEVIATION: W3 filter: các giá trị trong một khoá cách nhau bằng dấu phẩy là OR, các khoá là AND; khoá ngoài `status|assignee|label|iteration|is` phải là tên trường của project; chữ tự do khớp title hoặc key. Lỗi trả `filter: "Position N: …"` (vị trí 1-based). Không hỗ trợ phủ định `-key:`.
- DEVIATION: W3 `ListProjectItems` trang 200 item, `page` bắt đầu từ 0, `next_page` trống khi hết. Project mới chưa có view (mẫu view là W5).
- DEVIATION: W3 máy build `192.168.1.85` không vào được từ LAN; chạy `remote-build.sh` với `BUILD_SSH=admin@45.119.212.162 BUILD_SSH_OPTS="-p 2224"`.

### W4 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (chạy local, máy build không có `buf`); không có `DROP`/`ALTER COLUMN … TYPE` trong `202612100400_workflows.sql`.
- Checklist: `ITaskWorkflowTrigger.cs` có; 2 rpc workflow trong `tasks.proto` = 2.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w4-pg`, đã xoá; `--only runs_seed,tasks_p11,db_migrations_applied`): `PASS db_migrations_applied` (63), 4 P11W1 + 5 P11W2 + 4 P11W3 PASS, `PASS tasks_p11w4_item_added_sets_todo`, `PASS tasks_p11w4_item_closed_sets_done`, `PASS tasks_p11w4_disabled_does_nothing`, `PASS tasks_p11w4_no_recursion` → 19/19.
- DEVIATION: W4 `WorkflowEngine` chỉ đọc (tính bước cần làm); `ItemWriter.FireWorkflowAsync` áp bước với `fromWorkflow = true`; `ITaskWorkflowTrigger` hiện thực bởi `WorkflowTrigger` gọi `ItemWriter` (tránh vòng DI writer ↔ engine).
- DEVIATION: W4 action đặt được trường status, single select (option) hoặc iteration (id sprint của trường); thay đổi do workflow ghi nguồn `copilot`, không actor. Trigger `item_closed`/`item_reopened` theo `status_category` vào/rời `done`; workflow chạy với mọi nguồn (cả item nhập từ Jira/GitHub). Lưu workflow luôn cần `field_id` + `option_id`; tắt bằng `enabled = false`; không có rpc xoá.
- DEVIATION: W4 sửa `IdentityScenarios.cs` đếm migration 62 → 63 (ngoài Ownership, như W3).

### W5 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới.
- Checklist: 7 id mẫu trong `ProjectTemplates.cs` = 7; `rpc ListTaskProjectTemplates(` = 1.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w5-pg`, đã xoá; `--only runs_seed,tasks_p11,db_migrations_applied`): 4 P11W1 + 5 P11W2 + 4 P11W3 + 4 P11W4 PASS, `PASS tasks_p11w5_every_template_counts`, `PASS tasks_p11w5_team_planning_fields`, `PASS tasks_p11w5_rejected_create_leaves_nothing` → 22/22.
- DEVIATION: W5 `CreateTaskProjectCommand.Template` null = `none` (giữ kịch bản W1–W4); `none` không có trường nhưng có một view bảng "View 1" (project mới luôn có view). Rpc `CreateTaskProject` với `template` rỗng dùng `blank_table`.
- DEVIATION: W5 key project duy nhất trong mọi project còn sống (có thành viên), kiểm trước giao dịch bằng `Sql/Tasks/TemplateKeyTaken.sql`; không có ràng buộc DB (migration ngoài Ownership), hai lệnh đồng thời cùng key vẫn có thể lọt. Phần còn lại (workspace ẩn → project → owner → `iam.members` → trường → iteration → view → workflow) chạy trong một giao dịch `IWriteSession.BeginAsync`, lỗi thì rollback.
- DEVIATION: W5 mẫu có trường thêm builtin `Title`, `Assignees` (đầu), `Labels`, `Repository`, `Linked pull requests`, `Story points`, `Parent issue` và `Sub-issues progress` (cuối); `none` không thêm. Trường Iteration (Team planning, Feature release) đều sinh 3 iteration 14 ngày từ thứ Hai tuần này. `Release` là single select không có lựa chọn. Workflow mẫu đặt trường Status.
- DEVIATION: W5 sửa `TasksScenarios.P11W3.cs` (`bad_filter_and_last_view` xoá view mặc định thay cho view tự tạo) vì project mới đã có view; ngoài Ownership. Client web chưa sinh lại (`npm run gen` là W15).

### W8 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới.
- Checklist: 4 rpc insights trong `tasks.proto` = 4.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w8-pg`, đã xoá; `--only runs_seed,tasks_p11,db_migrations_applied`): P11W1–W5 PASS, `PASS tasks_p11w8_burnup_last_day`, `PASS tasks_p11w8_breakdown_and_iterations`, `PASS tasks_p11w8_csv_bom_and_outsider` → 25/25.
- DEVIATION: W8 burn-up theo ngày UTC; `done` = sự kiện `status_category` cuối cùng trước hết ngày (không có sự kiện thì lấy giá trị hiện tại); mặc định từ ngày tạo project tới hôm nay, tối đa 366 ngày. Rpc trả cả `svg` (`BurnupSvg.Render`). Logic dùng chung ở `Insights/ProjectInsights` (scoped) để W10 gọi qua DI.
- DEVIATION: W8 `GetProjectBreakdown.group_by` nhận `status`, `assignee` hoặc id trường status/single select/iteration/builtin `Assignees`; trường khác trả validation. Nhóm rỗng có key `""`.
- DEVIATION: W8 `ExportProjectInsightsCsv.kind` = `burnup|iterations|breakdown`; CSV UTF-8 BOM, CRLF, ô mở đầu `= + - @` được thêm `'` (chống formula injection); lưu `FileStore.SaveAsync(..., "generated")` vào workspace ẩn và trả cả `content`. Rpc insights dùng `[Access(Authenticated)]` + `ProjectAccess` vai `read` như W2–W5.
### W6 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới, proto không đổi.
- Checklist: `EnsureProject` trong `Tasks.Jira` = 0.
- Kịch bản (Postgres tạm `copilot/postgres:age`, đã xoá; `--only runs_seed,tasks_,db_migrations_applied`): `114/114 passed`, gồm mọi `tasks_jira_*`, `tasks_w10_jira_*` (29 FAIL trước đây nay PASS) và `PASS tasks_p11w6_two_projects_two_connections`, `PASS tasks_p11w6_read_member_cannot_save_connection`, `PASS tasks_p11w6_pull_keeps_board_status`.
- DEVIATION: W6 nhập Jira gắn item vào project của workspace ẩn (`Sql/Tasks/ProjectOfWorkspace.sql`); workspace thường (không có project) nhập item không project. `project_links` vẫn ghi key Jira đầu tiên cho project.
- DEVIATION: W6 `ImportJiraIssues`, `PullJiraStatus` đổi `[RequiresPermission]` từ `tasks.admin` sang `tasks.write` để khớp D6 (nhập/kéo = `write`); Save/Test kết nối `admin`, list/link/conflict đọc `read`, còn lại `write` qua `ProjectAccess.RequireWorkspaceAsync`.
- DEVIATION: W6 issue Jira có key trùng item local lấy key kế tiếp theo tiền tố Jira (`T-1` → `T-2`) thay cho key của project, để không chiếm dãy số của project (trước W6 hành vi này có sẵn vì project sinh theo key Jira).
- DEVIATION: W6 kịch bản Jira dùng project `JRA` (Gina owner, Frank `write`, Erin `read`) tạo ở `tasks_jira_project_setup`, xoá ở `tasks_jira_cleanup`; `tasks_w10_jira_import_and_pull_admin_only` đổi thành `..._need_write` (Erin `read` bị từ chối); `conflicts_follow_policy` giải xung đột bằng tay vì policy luôn `manual` (W1). `TasksScenarios.P11W6.cs` đăng ký trong `TasksScenarios.Jira.cs` (dùng chung FakeJira), không chạm `TasksScenarios.cs`; sửa thêm `JiraScenarioState.cs` (ngoài Ownership, chỉ thêm `Workspace`).
### W7 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có `DROP`/`ALTER COLUMN … TYPE` trong `202612100700_workspace_apps.sql`; không có csproj mới.
- Checklist: `rpc (GetTaskGitHubStatus|SaveTaskGitHubApp)(` = 0; `FireAsync` trong `Tasks.GitHub` = 10 → OK.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w7-pg`, đã xoá; `--only runs_seed,tasks_p11,tasks_github,db_migrations_applied`): 22 P11W1–W5 PASS, 19 `tasks_github_*` PASS, `PASS tasks_p11w7_webhook_signed_for_other_project_401`, `PASS tasks_p11w7_app_secrets_hidden_admin_only`, `PASS tasks_p11w7_pr_triggers_set_status`; `FAIL db_migrations_applied — applied 64` (số mong đợi trong `IdentityScenarios.cs` để phiên chính sửa); `FAIL tasks_github_w10_token_mode_reads_reviews_merges_as_owner` chỉ ở lượt lọc này (key `T-1` của workspace token trùng key item Setup khi bỏ các kịch bản `tasks_` khác). Lượt `--only runs_seed,tasks_,db_migrations_applied`: 83/113, mọi FAIL là 29 `tasks_jira_*`/`tasks_w10_jira_*` (W6) + `db_migrations_applied`; kịch bản token và `tasks_history_cross_*` PASS.
- DEVIATION: W7 thêm bảng `tasks_github.workspace_user_tokens (workspace_id, user_id)` và cột `user_logins.workspace_id` trong `202612100700_workspace_apps.sql`: token người dùng (device flow) do App của từng project cấp và làm mới bằng client secret của App đó, nên lưu theo workspace; `user_tokens` không còn được đọc. `StartTaskGitHubLogin` nhận `workspace_id` (`tasks.read` + `read`), sign-in cũ không có workspace coi như hết hạn.
- DEVIATION: W7 rpc App mới nhận `workspace_id` (workspace ẩn) như mọi rpc GitHub khác, không nhận `project_id`; `GetTaskGitHubProjectApp` trả cờ đã lưu, `user_login` của người gọi qua App này và `webhook_path`; bí mật niêm phong `SecretBox` với owner = workspace.
- DEVIATION: W7 route token giữ `/hooks/github?workspace=<id>` (thiếu/hỏng `workspace` → 400); route App toàn máy `POST /hooks/github` bỏ; route App mới `POST /api/webhooks/github/app/{workspaceId}` chỉ nhận chữ ký bằng `webhook_secret` của App workspace đó. Delivery không có workspace không áp vào repo nào (`FindReposByName.sql` bị xoá).
- DEVIATION: W7 mọi handler GitHub có `WorkspaceId` gọi `ProjectAccess.RequireWorkspaceAsync`: đọc `read`; liên kết/bỏ liên kết/review/merge `write` (merge vẫn cần `tasks.merge`); App, token, repo, installation, test kết nối `admin`.
- DEVIATION: W7 trigger: `pr_linked` khi liên kết mới (tự động theo key hoặc thủ công), `pr_merged` khi ghi bản merge (GitHub hoặc site), `review_approved`/`changes_requested` khi review mới (GitHub hoặc site) có verdict `approve`/`changes`; chạy qua `Linking/PrWorkflow` → `ITaskWorkflowTrigger` trong cùng session ghi.
- DEVIATION: W7 `TasksP11W7Scenarios` đăng ký cuối `TasksGitHubScenarios.All` (không ở `TasksScenarios.cs`): repo bind trong project W7 sẽ bị `SyncNextRepoAsync` của `tasks_github_setup_*` nhận trước nếu chạy sớm hơn. Kịch bản `tasks_github_w10_app_ids_saved_in_admin` đổi thành `tasks_github_w10_project_app_ids_saved`.
- Chưa làm (ngoài Ownership): client web chưa sinh lại, `web/apps/admin-dashboard/src/pages/TasksGitHub.tsx` và `web/apps/tasks/src/SettingsWebhookGuide.tsx` còn dùng rpc/route cũ (W15); `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/30-ui/04-trang-task.md`, `cookbook/60-van-hanh/02-k3s-prod.md:104-111` còn mô tả App máy chủ và `/hooks/github` (W18).

### W10 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới.
- Checklist: `rpc ExportTaskProjectReport(` trong `tasks_reports.proto` = 1.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w10-pg`, đã xoá; `--only runs_seed,tasks_p11,db_migrations_applied`): P11W1–W5, W8 PASS, `PASS tasks_p11w10_sprint_roadmap_insights_pdf`, `PASS tasks_p11w10_bad_kind_and_outsider` → 27/27 (sandbox PDF giả của bộ kịch bản).
- DEVIATION: W10 rpc dùng `[Access(Authenticated)]` + `ProjectAccess` vai `read`; mẫu là mẫu DOCX của workspace ẩn (upload bằng rpc mẫu có sẵn). Dữ liệu lấy qua `IMediator` (`ListProjectViews`, `ListProjectItems` mọi trang, tối đa 1000 item, `ListTaskPeople`) và `ProjectInsights` (burn-up, breakdown theo status); không đọc bảng task trực tiếp. Ghi `tasks_reports.exports` như `ExportTaskPdf`, không ghi timeline.
- DEVIATION: W10 `view_id` trống = view đầu của project; `labels` lọc item có ít nhất một nhãn (không phân biệt hoa thường). `sprint`: `iteration_id` trống = iteration chứa hôm nay, không có thì iteration đã bắt đầu gần nhất, không có thì iteration đầu; project không có iteration ⇒ validation; item lọc theo `items.sprint_id`; burn-up trong dải ngày sprint. Dữ liệu mẫu: `kind`, `title`, `generated_at`, `project`, `iteration`, `items` (+ `tasks` để mẫu cũ chạy, mỗi item có `start`/`target`), `count`, `task`, `burnup_svg` (SVG thô), `breakdown`, `labels`. Tên file `<key>-<kind>.pdf`.

### W9 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`, `BUILD_SSH=admin@45.119.212.162 -p 2224`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có `DROP`/`ALTER COLUMN … TYPE` trong `202612100900_release_documents.sql`.
- Checklist: 2 rpc `ListTaskReleaseDocuments`/`SaveTaskReleaseDocument` trong `tasks_history.proto` = 2.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w9-pg`, đã xoá; `--only runs_seed,tasks_p11,db_migrations_applied`): P11W1–W5, W8 PASS, `PASS tasks_p11w9_three_documents_drafted`, `PASS tasks_p11w9_publish_freezes_documents` → 26/27; FAIL duy nhất `db_migrations_applied — applied 64` (migration W9 mới; theo lệnh không sửa số đếm trong `IdentityScenarios.cs`, phiên chính gộp số).
- Lượt thêm `--only tasks_history,tasks_w10_release`: mọi `tasks_history_*` release PASS; `tasks_history_cross_merge_reaches_timeline_and_release` FAIL ở chữ ký webhook GitHub (`X-Hub-Signature-256 does not match`), đường GitHub W7, W9 không chạm.
- DEVIATION: W9 SQL mới (`Sql/Tasks_History/*ReleaseDocument*.sql`, `SetReleaseDraftBody.sql`, `Sql/Tasks/ListReleaseItemDetails.sql`, `Sql/Tasks_Jira/ListReleaseJiraLinks.sql`) và một dòng `AddScoped<ReleaseDocuments>` trong `HistoryModule.cs` nằm ngoài `Releases/**`; partial `ReleaseDocumentSql` và các row đặt trong `Releases/`. Không wave song song nào chạm History.
- DEVIATION: W9 publish đóng băng mọi tài liệu đang có của release cùng lúc (trigger `release_documents_frozen` chặn INSERT/UPDATE/DELETE khi release `published`); không bắt buộc đủ ba tài liệu để giữ luồng release chỉ có `body` (kịch bản History cũ), nhưng tài liệu đã có mà rỗng thì từ chối. Có tài liệu `changes` thì `body` = `changes` lúc publish.
- DEVIATION: W9 `DraftTaskReleaseCommand.Kind` là tham số cuối có mặc định (`null` = `changes`). Soạn `user_guide`/`cheat_sheet` giữ `title`/`body` của bản nháp cùng version nếu có, chưa có thì tạo nháp `body` rỗng. Mọi lần soạn với `changes` cũng ghi tài liệu `changes`.
- DEVIATION: W9 nguồn soạn: PR, task chạm trong khoảng (mô tả + ghi chú worklog từ `tasks.items`/`item_worklogs`), key + trạng thái Jira đã kéo (`tasks_jira.links`), mục lịch sử, `manual_notes`, `KnowledgeSearch` trên workspace ẩn (6 đoạn + quan hệ đồ thị); cả khối bọc `UntrustedContent.Tag("release_data", …)`. Lỗi tìm tri thức (không có embedding) chỉ log cảnh báo và soạn tiếp. `draft_source` lưu số đếm từng nguồn + khoảng thời gian.
- DEVIATION: W9 handler release (Collect, Get, List, SaveDraft, Draft, Publish, tài liệu) thêm `ProjectAccess.RequireWorkspaceAsync` (read/write/admin) bên cạnh `[RequiresPermission]`; người ngoài project bị chặn ở pipeline quyền với `ForbiddenException` trước khi tới `ProjectAccess` (kịch bản chấp nhận NotFound hoặc Forbidden).

### W11 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới (số mong đợi giữ 65 sau khi gộp W9).
- Checklist: `rpc (GetProjectAi|SetProjectAi)(` trong `tasks.proto` = 2.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w11-pg`, đã xoá): `--only runs_seed,tasks_p11,db_migrations_applied` → `PASS db_migrations_applied`, `PASS tasks_p11w11_admin_picks_connection_and_chats`, `PASS tasks_p11w11_write_cannot_change`, `PASS tasks_p11w11_connection_of_other_project_rejected`, `PASS tasks_p11w11_bot_without_provider_missing`, 38/39 (FAIL duy nhất `tasks_p11w6_read_member_cannot_save_connection` vì cần `tasks_jira_project_setup` không nằm trong bộ lọc); `--only runs_seed,tasks_,db_migrations_applied` → 128/128.
- DEVIATION: W11 `Copilot.Modules.Tasks` tham chiếu `Copilot.Modules.Providers` (csproj ngoài Ownership) để gửi `ListConnectionsQuery`/`ListMyModelsQuery` qua `IMediator`; CodeGate CPARCH002 cấm gọi SQL của providers trực tiếp.
- DEVIATION: W11 model hợp lệ = model mặc định của kết nối hoặc dòng `ListMyModels(workspace ẩn)` có `owner_kind = workspace` và tên kết nối trùng (`ModelChoiceRow` không có id kết nối). Model trống = model mặc định; `connection_id` trống xoá lựa chọn. Get/Set đều vai `admin`.
- DEVIATION: W11 `ProjectChatClients.ForProjectAsync(workspace, project, user|null)`: có kết nối ⇒ `ProviderScope(ws, user, Model = bot_model)` (thứ tự resolver giữ nguyên); không có ⇒ dùng key `user` của người kích hoạt nếu `ListMyModels` có dòng `user`, còn lại (gồm BOT) ném `TASKS_PROJECT_AI_MISSING`, không rơi về `instance`.
- DEVIATION: W11 `RunsFixture` đăng ký `ProvidersModule` (trước `IChatClient` giả để stub vẫn thắng) với `ProviderHttp(StubProviders)`; kịch bản gọi thử thay `Model.Current` bằng `ByokChatClient` thật trên endpoint `https://openai.test/v1` giả.
- Sửa: `ProviderScope.ConnectionId`; có id thì `ConnectionResolver` chỉ trả đúng kết nối `workspace` của scope (không khớp ⇒ `PROVIDER_NO_ELIGIBLE_MODEL`), `ByokChatClient` không rơi về `instance`; `ProjectChatClients` truyền `bot_connection_id`. Kịch bản `tasks_p11w11_chat_pinned_to_chosen_connection` (A chọn, B tạo trước) PASS; `--only runs_seed,tasks_,db_migrations_applied` 129/129, `--only runs_,providers,chat` 16/16.

### W12 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới (số mong đợi giữ 65).
- Checklist: không đổi file nào trong `src/Modules/Copilot.Modules.Knowledge` (0).
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w12-pg`, đã xoá; `--only runs_seed,tasks_,db_migrations_applied`): `PASS db_migrations_applied`, `PASS tasks_p11w12_readme_and_items_searchable_in_project_only` → 129/129.
- DEVIATION: W12 SQL của feeder nằm ngoài `KnowledgeFeed/**` (`Sql/Iam/ProjectKnowledgeWorkspaces.sql`, `Sql/Tasks/ProjectKnowledge{Projects,Items,Comments}.sql`, `Sql/Tasks_History/ProjectKnowledgeReleases.sql`, vì `AdditionalFiles` chỉ đọc `Sql/**` và CPSQL020 tách schema) cùng hai dòng đăng ký trong `HistoryModule.cs`; partial `ProjectKnowledgeSql` và row đặt trong `KnowledgeFeed/`.
- DEVIATION: W12 `ProjectKnowledgeSteps` chỉ nạp workspace `kind = 'project'`; tự tạo (một lần) connector push phạm vi workspace tên `tasks-project` trong workspace ẩn, đứng tên `created_by` của project (chạy hệ thống); connector cùng tên đang tắt thì bỏ qua project đó (người dùng tắt được nạp). Store vector theo `GetWorkspaceStore`/`SetWorkspaceStore` có sẵn.
- DEVIATION: W12 tài liệu: `tasks-project/readme.md` (tên, mô tả ngắn, README; cả hai rỗng ⇒ xoá), `tasks-project/items/<id>.md` (mô tả + bình luận; `deleted_remote_at` ⇒ xoá nguồn; item/release không có đường xoá cứng), `tasks-project/releases/<release>-<kind>.md` (tài liệu của release đã publish). Nạp gia tăng theo mốc `(updated_at|max(comment.at), id)` và `(published_at, id)` giữ trong bộ nhớ; khởi động lại thì quét lại, version = SHA-256 nội dung nên Knowledge trả `unchanged`. Lỗi ⇒ dừng project 10 phút (`ConflictException` 1 phút), mốc không tiến.
- DEVIATION: W12 `RunsFixture` dùng embedding giả trong tiến trình (`tools/Copilot.Scenarios/FakeEmbeddings.cs`, túi từ băm 1024 chiều) khi không có `Knowledge:EmbeddingEndpoint`; đặt biến đó thì dùng endpoint thật như cũ.
- Commit: `feat(tasks-history): ✨ project knowledge feed`

### W13 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); không có migration mới (số mong đợi giữ 65).
- Checklist: grep tên tool trong `Plugin/TaskTools.cs` = 9 (danh sách plugin dùng mẫu `task_*`, `project_*`).
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w13-pg`, đã xoá): `--only runs_seed,tasks_,db_migrations_applied` → 130/130, gồm `PASS tasks_p11w13_mcp_key_lists_and_calls_task_tools`, `PASS tasks_p11w13_key_of_other_project_cannot_read`. Chạy toàn bộ: 317/335; 18 FAIL do môi trường (Ollama `localhost:11434`, thư mục `policies/`), cùng tập FAIL `knowledge_context_*` khi bỏ thay đổi `RunsFixture`.
- DEVIATION: W13 tool lấy project từ workspace của `ProviderScope` (workspace ẩn 1:1, D3) thay vì tham số `project`; `TaskToolRunner` đăng nhập lại với `keyWorkspaceId = workspace` để `ProjectAccess` chặn chéo project, rồi kiểm `read`, handler tự kiểm `write`.
- DEVIATION: W13 `RunsFixture` (ngoài Ownership) thêm tool `task_*`/`project_*` vào `ToolCatalog` của fixture để kịch bản MCP thấy plugin; kịch bản xác thực bằng API key thật qua `RequestAuthenticator`.
- DEVIATION: W13 `task_worklog_add` nhận `minutes`, kết thúc lúc hiện tại (`IClock`); `task_set_field` nhận tên hoặc id trường, giá trị là tên lựa chọn / id iteration / số / `yyyy-MM-dd` / text.

### W14 — 2026-12-03
- Kiểm chung (máy build qua `tools/remote-build.sh`): build `0 Error(s)`; CodeGate `0 enforced violations`; `buf lint` OK (local); migration mới `db/tasks/202612101400_bot_jobs.sql`, số mong đợi 66.
- Checklist: 4 rpc `ListProjectBotJobs|SaveProjectBotJob|RunProjectBot|ListProjectBotRuns`; `SKIP LOCKED` trong `Sql/Tasks/Bot*.sql` OK.
- Kịch bản (Postgres tạm `copilot/postgres:age` `p11w14-pg`, đã xoá; `--only runs_seed,tasks_,knowledge,db_migrations_applied`) → 186/186, gồm `PASS tasks_p11w14_daily_digest_runs_in_bot_thread`, `PASS tasks_p11w14_without_provider_posts_notice`, `PASS tasks_p11w14_jobs_admin_and_schedule`; P11W11–W13 vẫn PASS.
- DEVIATION: W14 BOT là một `iam.users` không mật khẩu theo project (`tasks.projects.bot_user_id`, email `bot-<project>@project.invalid`) gắn person "BOT": tạo cùng project (`BotPerson.EnsureAsync`); vai `write` trong `project_members` (iam `developer`) chỉ thêm lúc lưu job hoặc chạy lần đầu, để BOT không hiện trong danh sách thành viên của project mới. Nhờ vậy tool `task_*`, `ProjectAccess`, `[RequiresPermission]` và `actor_person_id` dùng nguyên đường có sẵn; `ProviderScope.UserId` của run là user BOT (không có key `user` nào).
- DEVIATION: W14 thread "BOT" là `runs.threads` của user BOT trong workspace ẩn (`tasks.projects.bot_thread_id`); run đi `RunQueue` của Runs (ghi `runs.runs`, `ThreadWriter` ghi câu trả lời). `Copilot.Modules.Tasks` tham chiếu `Copilot.Modules.Runs` và `Cronos`; `modules.json` `tasks.uses` thêm `providers`, `runs`. SQL schema `runs`/`iam` nằm ở `Sql/Runs/Bot*.sql`, `Sql/Iam/Bot*.sql` (CPSQL020).
- DEVIATION: W14 lịch sử chạy là bảng `tasks.bot_runs` (giữ 50 mới nhất mỗi project); trạng thái `pending|queued|missing_provider|failed`, `ListProjectBotRuns` thay `queued` bằng trạng thái của `runs.runs` và kèm câu trả lời trong thread.
- DEVIATION: W14 không có kết nối project ⇒ không chạy agent, ghi tin "Chưa cắm provider AI…" vào thread BOT. Có kết nối ⇒ `RunRequest.Model = bot_model`; `RunRequest.ConnectionId = bot_connection_id` (lưu trong checkpoint JSON, không cần migration) → `ProviderScope.ConnectionId`, ghim cứng kết nối như `ProjectChatClients`.
- DEVIATION: W14 `release_draft`/`sprint_report` chạy qua extension point `Bot/IBotJobStep`, hiện thực ở `Tasks.History/Releases/BotReleaseDraftStep.cs` (`DraftTaskRelease`, settings `version`, `instructions`) và `Tasks.Reports/Projects/BotSprintReportStep.cs` (`ExportTaskProjectReport`, settings bắt buộc `template_id`, tuỳ chọn `iteration_id`), đăng ký một dòng mỗi module; kết quả bước đưa vào prompt trong `UntrustedContent.Tag`. Cron tối thiểu 15 phút. `RunProjectBot` từ chối project đã đóng.
- DEVIATION: W14 `RunsFixture` thêm agent `auto` (tool `task_*`, `project_*`) vào catalog của fixture.
- Sửa chặn W14 (run BOT ghim kết nối project): build `0 Error(s)`, CodeGate `0 enforced violations`; kịch bản (Postgres tạm `w14fix-pg`, đã xoá; `--only runs_,tasks_,knowledge,providers,chat,db_migrations_applied`) → 202/202, gồm `PASS tasks_p11w14_bot_run_pinned_to_chosen_connection`.
- Commit: `feat(tasks): ✨ project bot with scheduled jobs`

### W15 — 2026-12-03
- Client web sinh lại bằng `buf generate` (local, `protoc-gen-es` 2.17.0): `tasks_pb`, `tasks_github_pb`, `tasks_history_pb`, `tasks_reports_pb`. Không sửa backend, proto không đổi; `buf lint` OK (local).
- Khối kiểm web (máy build qua `tools/remote-build.sh`): `npm ci` OK; `i18n: 1797 keys, 179 files, ok`; `comments: 0 (--assert)`; `tsc --noEmit` tasks/chat/admin-dashboard = 0 lỗi; `vite build` tasks và admin-dashboard `✓ built`.
- Checklist: `ls SettingsFeatureOff.tsx pages/Tasks.tsx pages/TasksGitHub.tsx | wc -l` = 0; `grep tasks router.tsx | wc -l` = 0. `(stack)` curl `/tasks/` chưa chạy (D34: lượt stack của phiên chính ở W18).
- DEVIATION: W15 page task cũ (W16/W17) vẫn đọc `useWorkspaceId()`; `@copilot/ui` thêm `WorkspaceScope` đặt workspace ẩn của project vào session, quyền suy từ vai project (`owner` = `*`, `admin` = tasks.read/write/admin/quality.read, `write` = read/write, `read` = read) vì `GetMe` không trả workspace `kind = 'project'`. Server vẫn kiểm `ProjectAccess`.
- DEVIATION: W15 route `/p/$projectId/{, i/$itemId, prs, history, releases, releases/$releaseId, templates, stats, settings/$section}`; link tuyệt đối cũ trong file W16/W17 (`/i/$itemId`, `/releases…`) chuyển hướng sang project mở gần nhất (localStorage `copilot.task-project`), chưa có thì về `/`. Chưa có `/v/$viewId`, `/insights`, `/bot` (W16/W17).
- DEVIATION: W15 Settings gồm general, access, fields, workflows, integrations (Jira, cách nối GitHub, App theo project, repo, hướng dẫn webhook), ai, bot; chưa làm mục Knowledge và MCP của D32 (ngoài danh sách việc của lệnh W15). Workflow cho trường iteration lấy iteration từ `ListTaskSprints` (`field_id`).
- DEVIATION: W15 sửa ngoài Ownership: `packages/ui/src/GitHub.tsx` (`useGitHubStatus` đọc `GetTaskGitHubProjectApp` của workspace, device flow gửi `workspace_id`), `session.tsx`/`index.tsx` (`WorkspaceScope`), `TaskDetail.tsx`/`JiraImport.tsx` (bỏ `usePolicies`, luôn bật theo D8). Xoá thêm `SettingsJiraConflict.tsx` (policy xung đột đã bỏ) và `SettingsPage.tsx` (thay bằng `ProjectSettings*.tsx`).
- Commit: `feat(tasks-web): ✨ projects, templates, project settings; remove tasks from admin dashboard`

### W17 — 2026-12-03
- Khối kiểm web (máy build qua `tools/remote-build.sh`): `npm ci` OK; `i18n: 1878 keys, 186 files, ok`; `comments: 0 (--assert)`; `tsc --noEmit` tasks/chat/admin-dashboard = 0 lỗi; `vite build` tasks `✓ built`. Không sửa backend, proto, client sinh mã.
- Checklist: grep `user_guide|cheat_sheet…` trong `ReleasePage.tsx` = 2; `BotPage.tsx` OK. `(stack)` chưa chạy (D34: lượt stack của phiên chính ở W18).
- DEVIATION: W17 route `/p/$projectId/insights`, `/p/$projectId/bot`; Settings thêm `knowledge` (bật/tắt connector `tasks-project` của W12, chọn kho vector bằng `GetWorkspaceStore`/`SetWorkspaceStore`, tài liệu mới nhất, thử `Search`) và `mcp` (URL `/mcp`, tạo/thu hồi API key `key_workspace_id` = workspace ẩn, đoạn cấu hình Claude Code/Codex, MCP server ngoài cho BOT qua `AddMcpServer`/`RemoveMcpServer` của workspace ẩn). Sửa ngoài Ownership (W15 đã xong): `main.tsx`, `Shell.tsx`, `features.ts`, `ProjectSettings.tsx`, `ProjectSettingsBot.tsx` (export `botKinds`), thêm `ProjectSettingsKnowledge.tsx`, `ProjectSettingsMcp.tsx`.
- DEVIATION: W17 thread BOT (`runs.threads` của user BOT) không đọc được bằng `GetThread` của người dùng (chỉ chủ thread), nên `/bot` hiển thị câu trả lời của BOT từ `ListProjectBotRuns.answer`; "chat trực tiếp với BOT" là `BotChat` trong `ChatWidget.tsx`: thread của chính người dùng trong workspace ẩn, chuyên gia `auto` (plugin task, D29), `context_json` = project; thread nhớ ở localStorage `copilot.tasks.bot.<projectId>`.
- DEVIATION: W17 burn-up vẽ bằng SVG React từ `points` (không chèn `svg` của server vào DOM). CSV tải trực tiếp từ `content` của rpc. `ReportExportDialog.tsx` (mở từ Insights) xuất `sprint|roadmap|insights` với template DOCX của workspace ẩn, iteration (sprint có `field_id`), view (roadmap), nhãn.
- DEVIATION: W17 `ReleasePage.tsx`: ba tab `changes|user_guide|cheat_sheet` (`ReleaseDocuments.tsx`), mỗi tab sửa bằng `MarkdownEditor`, lưu bằng `SaveTaskReleaseDocument`, "Copilot soạn" từng tab hoặc cả ba (gọi `DraftTaskRelease` tuần tự theo `kind`), "Publish cả ba" (admin, một lần `PublishTaskRelease`); tiêu đề/ghi chú tay lưu bằng `SaveTaskReleaseDraft` giữ `body`. `ReleasesPage.tsx` lọc theo project hiện tại, bỏ bộ chọn dự án; link nội bộ dùng `/p/$projectId/…`.
- Commit: `feat(tasks-web): ✨ insights, release documents, report export, project bot`

### W16 — 2026-12-03
- Khối kiểm web (máy build qua `tools/remote-build.sh`): `npm ci` OK; `i18n: 1846 keys, 187 files, ok`; `comments: 0 (--assert)`; `tsc --noEmit` tasks/chat/admin-dashboard exit 0; `vite build` tasks `✓ built`.
- Checklist: `ls ViewTable.tsx ViewBoard.tsx RoadmapView.tsx TaskFields.tsx | wc -l` = 4. `(stack)` chưa chạy (D34: lượt stack của phiên chính ở W18).
- DEVIATION: W16 sửa ngoài Ownership một dòng mỗi file: `main.tsx` (route `/p/$projectId/v/$viewId`), `Shell.tsx` (mục Task sáng khi ở `v/…`); `SprintData.ts` (cùng nhóm `Sprint*`) bỏ `BACKLOG`/`useSelectedSprint`/`categoryPatch`, `useSprints(projectId)`.
- DEVIATION: W16 `/p/$projectId` mở view nhớ gần nhất (localStorage `copilot.tasks.view.<project>`), không có thì view đầu; `/i/$itemId` giữ view đó bên trái và mở task ở khung phải (dưới `xl` chỉ hiện task).
- DEVIATION: W16 bộ lọc server chỉ lưu vào view (rpc không nhận filter tạm): `admin` sửa và lưu bộ lọc, tuỳ chọn view (kiểu hiển thị, nhóm/cột, sắp xếp, trường hiện, trường ngày, zoom); vai khác tìm cục bộ theo key/tiêu đề trong dữ liệu đã tải.
- DEVIATION: W16 kéo thả board ghi `SetItemFieldValue` trên trường cột (cột rỗng = xoá giá trị); cột `assignee` ghi `UpdateTaskItem.assignee_person_id`. Roadmap kéo đầu thanh chỉ khi cả hai trường là `date`; roadmap theo iteration chỉ đọc.
- DEVIATION: W16 task cha/con trong `TaskFields.tsx` chọn từ 200 task đầu của project (`ListTaskItems`); con đếm ở client từ cùng danh sách. Iteration: thanh iteration mở (thêm qua `AddIteration`, sửa/đóng qua rpc sprint có sẵn); `SprintSelect` trong `TaskForm` chỉ liệt kê iteration của trường Iteration.

### W18 — 2026-12-03
- Tài liệu: `ab3c64b` (13-quan-ly-task, 04-trang-task, C-63, 02-k3s-prod §7).
- Máy build: build 0 lỗi; CodeGate 0; `strip-comments --assert` 0; i18n 1926 key ok.
- Toàn bộ kịch bản: 336/342. 6 FAIL do môi trường: lượt chạy truyền `none` thay cho thư mục Prompts của `../agentic-assistant` nên thiếu template và `policies/` (agentic_assistant_templates_render, policy_*, maf_*policy_deny_once). Không liên quan task.
- `(stack)` lượt 4: image AOT `p11s4`, `/chat/` `/tasks/` `/admin-dashboard/` 200, log node không lỗi; stack và image đã gỡ.

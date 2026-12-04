# 20/13 — Quản lý task: project và ADE

Quản lý task là các **project** chia sẻ theo người dùng, theo mô hình GitHub Projects, kèm BOT và tri thức riêng để
mỗi project thành một môi trường làm việc có AI (ADE). Đọc trang này khi sửa một trong sáu module `tasks*` hoặc cắm
feature mới vào lõi. Quyết định: [C-63](../00-tong-quan/03-quyet-dinh.md) (thay C-57); kế hoạch, RUN-LOG và các lệch:
[plan 50/11](../50-lo-trinh/11-plan-task-projects.md); giao diện: [30/04](../30-ui/04-trang-task.md).

## 1. Sơ đồ

```
web/apps/tasks (/tasks/, /projects/p/<project>/…)            Claude Code / Codex (MCP /mcp, key gắn workspace ẩn)
        │ gRPC-Web (proto/copilot/v1/tasks*.proto)                    │
        ▼                                                             ▼
Copilot.Modules.Tasks   project, quyền, trường, view, workflow, mẫu, insights, provider AI, BOT, plugin task
 ├─ Tasks.Jira      ITaskSyncTarget      ◄── webhook /hooks/jira/{id} ──────────────────► Jira Cloud
 ├─ Tasks.GitHub    ITaskPrSource        ◄── /hooks/github?workspace=<id> (token)
 │                                       ◄── /api/webhooks/github/app/{workspaceId} (App của project) ──► GitHub
 ├─ Tasks.History   dòng thời gian, release + ba tài liệu, nạp tri thức project ──► Knowledge của workspace ẩn
 ├─ Tasks.Reports   template DOCX → PDF (sandbox), báo cáo project sprint | roadmap | insights
 └─ Tasks.Quality   chỉ số theo người và tháng

mỗi project ──1:1──► workspace ẩn (iam.workspaces.kind = 'project')
                     └─ Files/S3, vector store, đồ thị, MCP, API key, runs/threads, kết nối AI dùng nguyên module có sẵn
```

Feature chỉ tham chiếu lõi, không tham chiếu nhau; dữ liệu của feature khác đi qua extension point (§10). Ngoại lệ đã ghi
trong `modules.json` (`uses`): History dùng `knowledge`; lõi `tasks` dùng `providers` và `runs` (provider AI, BOT).

## 2. Project và workspace ẩn

Người dùng đã đăng nhập nào cũng tạo được project. **Mỗi project sở hữu một workspace ẩn** (1:1, `tasks.projects.workspace_id`
`UNIQUE`). Lý do: Files/S3, vector store, đồ thị, context, MCP, API key, runs/threads, provider đều đã theo `workspace_id`;
workspace ẩn cho project dùng nguyên các thứ đó mà không sửa module nào, và tách tri thức, khoá, chi phí giữa các project.

- `iam.workspaces.kind` = `standard` | `project`. Workspace `project` không hiện ở bộ chọn workspace của Chat, Admin Dashboard
  và `GetMe`.
- `CreateTaskProject` chạy một giao dịch: workspace ẩn (slug `p-<uuid rút gọn>`) → project → `owner` → `iam.members` →
  trường → iteration → view → workflow theo mẫu. Lỗi thì rollback, không còn gì.
- Key project (tiền tố task, ví dụ `WEB`) duy nhất trong mọi project còn sống; kiểm trước giao dịch
  (`TemplateKeyTaken.sql`), chưa có ràng buộc DB.
- Cột thêm của project: `short_description` (≤ 300), `readme` (≤ 100 000), repo mặc định, `template`, `created_by`,
  `closed_at`, `bot_connection_id`, `bot_model`, `bot_user_id`, `bot_thread_id`.
- Đóng project: `CloseTaskProject`. Xoá (`owner`): `DeleteTaskProject` soft-delete workspace ẩn (`ProjectDeleteWorkspace.sql`,
  chỉ dòng `kind = 'project'`) và xoá `project_members`.
- Dữ liệu task trước C-63 đã bị xoá bằng migration `TRUNCATE` (`db/tasks/202612100100_reset.sql`); lược đồ giữ nguyên.
- Không còn bật/tắt theo workspace: rpc `ListTaskPolicies`/`SetTaskPolicy` và `RequireEnabledAsync` đã gỡ, mọi tính năng
  luôn bật. Bảng `tasks.feature_policies` còn đó nhưng không ai đọc.

## 3. Quyền theo người

Quyền nằm ở `tasks.project_members (project_id, user_id, role)`, `role` ∈ `owner | admin | write | read`; người tạo là
`owner`. Vai workspace thường của người dùng **không** cho quyền gì trên project. `ProjectMembers.SyncAsync` ghi
`iam.members` của workspace ẩn trong cùng giao dịch để `[RequiresPermission]` của module có sẵn vẫn đúng.

| Vai project | Vai `iam` ở workspace ẩn | Được làm |
|---|---|---|
| `owner` | `owner` | Mọi thứ của `admin`, xoá project, chuyển chủ sở hữu (`TransferProjectOwner`) |
| `admin` | `admin` | Settings, thành viên, trường, view chung, workflow, Jira, GitHub (token/App/webhook/repo), provider AI, BOT, tri thức, MCP key, publish release |
| `write` | `developer` | Tạo, sửa item, giá trị trường, iteration, chạy BOT thủ công, liên kết/review PR |
| `read` | `viewer` (vai mới, `db/iam/202612100105_viewer_role.sql`) | Đọc item, view, insights, release |

- `Access/ProjectAccess.RequireAsync` (theo project) và `RequireWorkspaceAsync` (theo workspace ẩn) kiểm `project_members`.
  Không phải thành viên thì trả **NotFound**, không lộ project tồn tại. Quản trị viên máy chủ không được miễn.
- Rpc theo project dùng `[Access(AccessKind.Authenticated)]` + `ProjectAccess`; rpc có `workspace_id` (Jira, GitHub, History,
  Reports) giữ `[RequiresPermission]` và gọi thêm `RequireWorkspaceAsync`. Merge PR vẫn cần `tasks.merge` (chỉ `owner`).

## 4. Trường

`tasks.project_fields`, `kind` ∈ `status`, `iteration`, `number`, `date`, `text`, `single_select`, `sub_issues_progress`,
`builtin`. Mỗi project đúng một `status`, tối đa một `iteration` và một `sub_issues_progress`; tên duy nhất không phân biệt hoa thường.

- **Status** ghi thẳng vào `items.status` + `status_category`; lựa chọn (`tasks.field_options`) bắt buộc có `category`
  `todo | in_progress | done`. Status ngoài lựa chọn bị từ chối (khớp không phân biệt hoa thường); Jira không ghi status board.
- **Iteration** dùng lại `tasks.sprints` (`field_id`, `duration_days`); `AddIteration` sinh `Iteration N` nối sau iteration cuối,
  độ dài bằng iteration trước (không có thì 14 ngày từ thứ Hai tuần này). Giá trị là `items.sprint_id`.
- **Trường khác**: `tasks.item_field_values`, đúng một cột giá trị mỗi dòng; ghi qua `ItemWriter`, sự kiện `field:<field_id>`.
- **Sub-issues**: `items.parent_id` cùng project (`SetItemParent`); tiến độ = con `done` / tổng con trực tiếp, tính khi đọc.
- **Builtin** (`Title`, `Assignees`, `Labels`, `Repository`, `Linked pull requests`, `Story points`, `Parent issue`) do mẫu sinh,
  không tạo hay xoá qua rpc.

## 5. View: table, board, roadmap

`tasks.project_views`, `layout` ∈ `table | board | roadmap`, `config` (JSON source-gen, `ViewConfig`): `filter`, `sort`,
`group_by`, `column_field`, `visible_fields`, `start_field`, `target_field`, `zoom` (`month | quarter | year`). Tạo, sửa, xoá
view cần `admin` (view dùng chung); đọc cần `read`.

Một rpc dữ liệu cho mọi view: `ListProjectItems(project_id, view_id, page)`, trang 200 item, lọc/sắp/nhóm ở server bằng SQL
tham số hoá.

| Cấu hình | Luật |
|---|---|
| `filter` (≤ 500 ký tự) | Cú pháp `key:value` như GitHub; khoá `status`, `assignee`, `label`, `iteration`, `is` hoặc tên trường; dấu phẩy = OR, các khoá = AND; `@me`, `@current`; chữ tự do khớp title/key; không có phủ định. Lỗi trả `Position N: …` |
| `sort` | `created` (mặc định), `updated`, `title`, `key`; tiền tố `-` để giảm dần |
| `group_by`, `column_field` | Id trường status, single select, iteration hoặc `assignee`; board không chọn thì theo Status. Nhóm rỗng đứng đầu |
| Roadmap | `start_field` là trường iteration (hoặc để trống khi project có Iteration) thì dùng dải ngày sprint; còn lại hai trường `date` |

## 6. Workflows

`tasks.project_workflows`, mỗi project một dòng mỗi trigger: `item_added`, `item_reopened`, `item_closed`, `pr_linked`,
`pr_merged`, `review_approved`, `changes_requested`. Action duy nhất: đặt một trường status, single select hoặc iteration
về một giá trị (`field_id` + `option_id`). Tắt bằng `enabled = false`; không có rpc xoá.

- Chạy đồng bộ trong giao dịch của `ItemWriter`, không qua broker. `WorkflowEngine` chỉ tính bước; `ItemWriter.FireWorkflowAsync`
  áp với cờ `fromWorkflow` để chặn đệ quy. Thay đổi do workflow ghi nguồn `copilot`, không actor.
- `item_closed`/`item_reopened` theo `status_category` vào/rời `done`; chạy với mọi nguồn, kể cả item nhập từ Jira/GitHub.
- Trigger `pr_*`/review đến từ Tasks.GitHub qua extension point `ITaskWorkflowTrigger` (`Linking/PrWorkflow`).

## 7. Mẫu project

Dữ liệu tĩnh ở `Templates/ProjectTemplates.cs`, áp bằng `ProjectTemplateApplier` trong giao dịch tạo project.

| Mẫu | Trường chính | View | Workflow |
|---|---|---|---|
| `team_planning` | Status, Iteration 14 ngày (3 iteration), Estimate, Priority, Size | Backlog, Team board, Current iteration, Roadmap | thêm → Todo; đóng, PR merge → Done; mở lại → Todo |
| `kanban` | Status Backlog/Ready/In progress/In review/Done | Board, Table | thêm → Backlog; PR liên kết → In review; PR merge, đóng → Done |
| `feature_release` | Status, Iteration, Release, Start date, Target date | Prioritized backlog, Status board, Roadmap, Bugs | thêm → Todo; PR merge → Done |
| `bug_tracker` | Status Needs triage/Todo/In progress/Done, Severity, Priority | Triage, Board, My items | thêm → Needs triage; PR merge → Done; mở lại → Todo |
| `blank_table`, `blank_board`, `blank_roadmap` | Status (+ Start/Target date với roadmap) | Một view theo layout | — |

Mọi mẫu thêm các trường `builtin` và `Sub-issues progress`. Rpc tạo với `template` rỗng dùng `blank_table`;
`ListTaskProjectTemplates` trả danh sách cho web.

## 8. Insights và CSV

Thư mục `Insights/`, quyền `read`; logic chung ở `ProjectInsights` để Reports gọi lại.

- `GetProjectBurnup`: theo ngày UTC, mặc định từ ngày tạo project tới hôm nay, tối đa 366 ngày; trả cả `svg` (`BurnupSvg`).
- `GetIterationProgress`: tiến độ từng iteration.
- `GetProjectBreakdown`: nhóm theo `status`, `assignee` hoặc id trường status/single select/iteration/`Assignees`.
- `ExportProjectInsightsCsv` (`burnup | iterations | breakdown`): UTF-8 BOM, CRLF, ô bắt đầu bằng `= + - @` được thêm `'`
  (chống formula injection); lưu bằng `FileStore.SaveAsync` vào workspace ẩn và trả cả `content`.

## 9. Release và ba tài liệu

Release theo phiên bản và khoảng thời gian, như trước (`CollectTaskRelease` → nháp → `PublishTaskRelease`, bản publish bất
biến). Mỗi release có thêm tối đa ba tài liệu trong `tasks_history.release_documents`: `changes`, `user_guide`, `cheat_sheet`.

1. `DraftTaskRelease(kind)` (mặc định `changes`) cho model soạn từ: PR, task chạm trong khoảng (mô tả, ghi chú worklog),
   trạng thái Jira đã kéo, mục lịch sử, `manual_notes`, và `KnowledgeSearch` trên workspace ẩn. Cả khối bọc
   `UntrustedContent.Tag("release_data", …)`. Tìm tri thức lỗi thì chỉ cảnh báo và soạn tiếp. Model lấy theo provider của
   project (§11).
2. `SaveTaskReleaseDocument` sửa tay từng tài liệu.
3. `PublishTaskRelease` publish release và đóng băng mọi tài liệu đang có trong một lượt (trigger `release_documents_frozen`).
   Không bắt buộc đủ ba, nhưng tài liệu có mà rỗng thì bị từ chối. Có `changes` thì `body` = `changes`.

## 10. Lõi: ghi item và extension point

Mọi thay đổi item đi qua `ItemWriter` (`CreateAsync`, `ApplyAsync`) kèm nguồn `copilot`, `jira` hoặc `github`. Trong cùng
giao dịch: ghi `item_events`, chạy workflow, gọi mọi `ITaskSyncTarget` và `ITaskTimelineSink`. Sửa với `version` cũ trả
`CONCURRENCY_CONFLICT`.

| Interface (`Extensibility/`, `Bot/`) | Việc | Ai cài |
|---|---|---|
| `ITaskSyncTarget` | Đẩy thay đổi, bình luận, worklog ra ngoài | Jira |
| `ITaskTimelineSink` | Ghi một mục dòng thời gian | History |
| `ITaskPrSource` | PR đã merge trong khoảng, PR của một task | GitHub (thiếu thì rỗng) |
| `ITaskWorkflowTrigger` | Bắn trigger workflow cho một item | Lõi (`WorkflowTrigger`), GitHub gọi |
| `ITaskExporter`, `ITaskDocumentExporter` | Xuất PDF | Reports (thiếu thì `TASKS_EXPORT_UNAVAILABLE`) |
| `ITaskMetricProvider` | Một chỉ số cho một tháng | Quality |
| `IBotJobStep` | Bước chạy trước agent cho một loại job BOT | History (`release_draft`), Reports (`sprint_report`) |

Lõi đăng ký bản rỗng bằng `TryAddScoped`; feature đăng ký `AddScoped` nên bản của feature thắng. Kind gửi sink theo luật
`<base>` hoặc `<base>.<snake_case>`; sai thì History bỏ qua mục đó, không rollback bên gửi.

## 11. Provider AI theo project

Kết nối là `llm.connections` `owner_kind = 'workspace'` của workspace ẩn, quản lý bằng rpc Providers có sẵn
(`CreateConnection`, `TestConnection`, `RotateConnectionKey`, `DeleteConnection`; key niêm phong `SecretBox`, giá và usage
theo C-34). Project chọn kết nối và model bằng `GetProjectAi`/`SetProjectAi` (`admin`); model trống = model mặc định của
kết nối. Lõi gọi Providers qua `IMediator`, không đọc SQL của Providers.

`ProjectChatClients.ForProjectAsync` dùng cho mọi lời gọi model của task (release, báo cáo, review):

1. Project có kết nối → `ProviderScope(workspace ẩn, người kích hoạt, ConnectionId, Model = bot_model)`: **ghim cứng** kết nối đã chọn.
2. Không có → khoá `user` của người kích hoạt nếu có.
3. Còn lại (kể cả BOT chạy nền) → lỗi `TASKS_PROJECT_AI_MISSING`; không rơi về kết nối `instance`.

## 12. BOT và job

BOT là một `iam.users` không mật khẩu riêng của project (`bot_user_id`, gắn person "BOT"), tạo cùng project. Vai `write`
chỉ thêm khi lưu job hoặc chạy lần đầu, nên BOT không hiện trong thành viên project mới. Vì là người dùng thật, tool `task_*`,
`ProjectAccess`, `[RequiresPermission]` và người ghi sự kiện dùng nguyên.

- Job: `tasks.bot_jobs`, `kind` ∈ `daily_digest`, `triage`, `pr_review`, `release_draft`, `sprint_report`; cron 5 trường
  (tối thiểu 15 phút) + múi giờ + `settings` JSON. Quản lý bằng `SaveProjectBotJob`, `ListProjectBotJobs` (`admin`);
  chạy tay bằng `RunProjectBot` (`write`).
- `BotJobWorker` theo mẫu C-55: `FOR UPDATE SKIP LOCKED`, lease, không broker.
- Mỗi lượt: bước `IBotJobStep` nếu có (`release_draft`: `DraftTaskRelease` với `version`, `instructions`; `sprint_report`:
  `ExportTaskProjectReport`, bắt buộc `template_id`), kết quả đưa vào prompt trong `UntrustedContent.Tag`; rồi chuyên gia
  động `auto` (C-28) chạy qua `RunQueue` của Runs trên workspace ẩn với plugin task, tool tri thức và tool GitHub/History.
  Câu trả lời ghi vào thread cố định "BOT" (`bot_thread_id`).
- Không có kết nối project: không chạy agent, ghi tin báo thiếu provider vào thread BOT. Có: `RunRequest.ConnectionId` +
  `Model` ghim kết nối như §11.
- Lịch sử: `tasks.bot_runs` (50 lượt mới nhất mỗi project), trạng thái `pending | queued | missing_provider | failed`;
  `ListProjectBotRuns` thay `queued` bằng trạng thái `runs.runs` và kèm câu trả lời.

## 13. Tri thức project

Knowledge của workspace ẩn (vector store, đồ thị C-53, context C-56). Feeder `ProjectKnowledgeSteps`
(`Tasks.History/KnowledgeFeed/`) chỉ nạp workspace `kind = 'project'`, qua connector push tên `tasks-project` tự tạo một lần;
người dùng tắt connector đó thì ngừng nạp project đó. Kho vector chọn bằng `GetWorkspaceStore`/`SetWorkspaceStore` có sẵn.

| Tài liệu | Nội dung |
|---|---|
| `tasks-project/readme.md` | Tên, mô tả ngắn, README (cả hai rỗng thì xoá) |
| `tasks-project/items/<id>.md` | Mô tả + bình luận của item (item bị xoá ở nguồn thì xoá) |
| `tasks-project/releases/<release>-<kind>.md` | Tài liệu của release đã publish |

Nạp gia tăng theo mốc trong bộ nhớ; khởi động lại thì quét lại, `version` theo nội dung nên không ghi trùng. Dòng thời gian
vẫn nạp riêng qua connector `tasks-history` (`TimelineKnowledgeWorker`, C-59).

## 14. Tool task và MCP

`Plugin/TaskTools.cs` (một `ToolPlugin`): `task_list`, `task_get`, `task_create`, `task_update`, `task_set_field`,
`task_comment`, `task_worklog_add`, `project_fields`, `project_insights`.

- Project lấy từ workspace của `ProviderScope` (workspace ẩn 1:1), không nhận tham số project. `TaskToolRunner` đăng nhập lại
  với `keyWorkspaceId` = workspace đó nên không gọi chéo project; tool kiểm `read`, handler ghi tự kiểm `write`.
- `task_set_field` nhận tên hoặc id trường; giá trị là tên lựa chọn, id iteration, số, `yyyy-MM-dd` hoặc text.
  `task_worklog_add` nhận `minutes`, kết thúc lúc hiện tại.
- **MCP vào**: `/mcp` có sẵn; API key tạo trong Settings → MCP gắn workspace ẩn nên `tools/list` trả plugin task + tri thức
  của project. Cấu hình client: [20/10 §5a](10-connector-tai-khoan.md#5a-đã-làm-mcp-0102-2026-11-27).
- **MCP ra**: MCP server ngoài cho BOT thêm bằng `AddMcpServer`/`RemoveMcpServer` của workspace ẩn.
- Tool cũ vẫn có: `pr_list`, `pr_get`, `pr_review_submit` (GitHub), `history_*`, `release_draft` (History), `template_*`,
  `tasks_export_pdf` (Reports).

## 15. Jira

Kết nối Jira theo workspace có sẵn chính là theo project (workspace ẩn); không thêm cột. Issue nhập vào project của workspace
ẩn; key trùng item local thì lấy key kế tiếp theo tiền tố Jira. Lưu/thử kết nối cần `admin`; nhập (`ImportJiraIssues`) và kéo
trạng thái (`PullJiraStatus`) cần `write`. Xung đột luôn `manual` (cài đặt policy không còn được đọc).

Phần còn lại giữ nguyên: webhook `POST /hooks/jira/{connectionId}`, `JiraWorker` (cron, inbox/outbox), gộp ba bên theo trường,
trạng thái tách đôi (Jira không ghi status board; trạng thái Jira lưu trên `tasks_jira.links`), transition bằng `PushJiraStatus`.

Nội dung issue (mọi đường đọc issue: poll, nhập, kéo theo key, webhook, đọc lại sau push): `JiraAttachmentFetch` tải tệp đính
kèm chưa có (`GET /attachment/content/{id}`, theo redirect, tối đa 10 MB và 50 tệp/task) vào kho file của workspace ẩn, chủ file
là người tạo kết nối (không có thì người tạo project); `JiraIssueContent` ghi `tasks.item_attachments` với `source='jira'`,
`external_id` = id attachment Jira (unique theo task, cả dòng đã xoá mềm nên xoá rồi không bị kéo lại). Ảnh trong mô tả ADF
(`media`) khớp attachment theo `alt` = tên tệp và thành `![tên](/files/<file_id>)`; media không khớp bị bỏ như trước. Comment
(tác giả + giờ), nhãn, priority, hạn, story point đã có từ trước. `parent` của issue đặt `parent_id` khi issue cha đã liên kết
trên cùng kết nối (không chặn vòng); issue link khác chưa có chỗ lưu nên chưa nhập.

Kéo theo key (`PullJiraIssues`) luôn để lại một task sống: link trỏ tới task đã xoá mềm thì tạo task mới trong project và trỏ
lại link (`RepointLink`, baseline mới, xoá conflict), báo `created` kèm lý do. Poll, webhook, nhập và `PullJiraStatus` vẫn coi
link tới task đã xoá là `unchanged` (không hồi sinh). Kéo theo key định tuyến qua kết nối chung bỏ project có workspace ẩn
đã xoá (`ListLiveWorkspaceIds`). Kết quả trả từng key (`items`: key, outcome `created|updated|unchanged|error`, reason) và UI liệt kê.

## 16. GitHub

Hai chế độ theo workspace ẩn (`tasks_github.workspace_settings`):

| | Token | App |
|---|---|---|
| Lưu ở | `workspace_settings` (token + webhook secret) | `tasks_github.workspace_apps` (App ID, Client ID, private key, webhook secret, client secret) |
| Ai nhập | `admin` của project | `admin` của project (không còn App cấp máy chủ) |
| Webhook | `POST /hooks/github?workspace=<id>` (thiếu/hỏng `workspace` → 400) | `POST /api/webhooks/github/app/{workspaceId}`, chỉ nhận chữ ký bằng `webhook_secret` của App đó |
| Merge | Dưới tài khoản chủ token | Nhân danh người bấm (device flow, token người dùng lưu theo workspace ở `workspace_user_tokens`) |

Bí mật niêm phong `SecretBox` với owner = workspace, chỉ ghi. `GetTaskGitHubProjectApp` trả cờ đã lưu, `user_login` của
người gọi và `webhook_path`. Route App toàn máy `POST /hooks/github`, rpc `GetTaskGitHubStatus`/`SaveTaskGitHubApp` và bảng
`app_settings` không còn dùng. Đọc PR cần `read`; liên kết, review, merge cần `write` (merge thêm `tasks.merge`); App, token,
repo, installation, thử kết nối cần `admin`. Gắn PR tự động theo key trong tiêu đề, nhánh, mô tả; liên kết, merge, review bắn
trigger workflow (§6). Cách dựng App và webhook trên prod: [60/02 §7](../60-van-hanh/02-k3s-prod.md).

## 17. Báo cáo PDF

Server AOT không sinh PDF; sandbox (mạng internal, C-28) cắt DOCX thành section (`/ops/template_split`) và render PDF
(`/ops/pdf_render`). Template là template DOCX của workspace ẩn.

- `ExportTaskPdf`: danh sách task theo template, như trước.
- `ExportTaskProjectReport(project_id, kind, iteration_id, view_id, template_id, labels)` (`read`), `kind` ∈ `sprint | roadmap | insights`.
  Dữ liệu lấy qua `IMediator` (view, `ListProjectItems` tối đa 1000 item, người) và `ProjectInsights`; mẫu nhận `project`,
  `iteration`, `items`, `burnup_svg`, `breakdown`. `sprint` với `iteration_id` trống chọn iteration chứa hôm nay, rồi
  iteration đã bắt đầu gần nhất, rồi iteration đầu; project không có iteration thì lỗi validation. `view_id` trống = view đầu.

## 18. Chỉ số chất lượng

Không đổi: theo người và tháng UTC, không có điểm tổng, mỗi số kèm cỡ mẫu (`done_count`, `cycle_time_median_hours`,
`on_time_rate`, `reopen_rate`, `changes_requested_rounds_avg`). Worker đọc mọi workspace còn sống qua `Projects/TaskWorkspaces`.
Người không có `tasks.quality.read` chỉ thấy số của chính mình.

## 19. Realtime theo project

- Ghi item, bình luận, trường, view, workflow gọi `TaskNotifier.NotifyAsync` trong cùng transaction: `pg_notify('copilot_task_event', {workspaceId,itemId,kind})` (`Sql/Tasks/NotifyTaskEvent.sql`). NOTIFY chỉ phát khi commit.
- `TaskNotifications` (hosted service) LISTEN kênh, đẩy vào `TaskEventHub` khoá theo workspace; lỗi thì log và nối lại sau 5 s.
- RPC stream `TasksService.WatchProject`: kiểm quyền đọc project trước, gửi `ping` mỗi 25 s; client đóng stream thì kết thúc im lặng. Sự kiện không mang dữ liệu, web (`useProjectLive.ts`) refetch query liên quan. Không có presence.

## 20. Quyền trên web

- `useProjectCan()` (`web/apps/tasks/src/projectCan.ts`) đọc `myRole` của project; mọi nút ghi đi qua `can("tasks.write")`/`can("tasks.admin")`. Gác: `web/scripts/tasks-perm-check.mjs` (chạy trong CI).
- Vào project chỉ bằng: lời mời của owner/admin (`/projects/invite/<token>`, token lưu hash, email khoá, có hạn, vai trò không vượt người mời) hoặc yêu cầu tham gia bằng mã (owner duyệt, có thể hạ vai trò). Signup mới ở trạng thái chờ duyệt; admin duyệt ở Admin Dashboard. Không gỡ được owner.
- **Offboard** (Admin Dashboard): một transaction; bắt chọn owner nhận các project người đó sở hữu; khoá đăng nhập, xoá API key và token GitHub; lịch sử giữ tên kèm "đã nghỉ". Tổng quan › Thành viên liệt kê việc treo.

## 21. Kết nối toàn cục, công khai, layout báo cáo, Tổng quan

- **Kết nối toàn cục** Jira/GitHub/MCP do quản trị tích hợp tạo (seal bằng `Security:SecretKeys`); project chỉ chọn kết nối + JQL hoặc repo. `IntegrationsMigrator` chạy một lần lúc khởi động, idempotent, chuyển credential cũ theo project sang kết nối toàn cục. Webhook toàn cục kiểm chữ ký trước khi parse rồi định tuyến theo project.
- **Công khai**: `/api/public/p/{slug}/…` (rate limit, 429), mọi SQL lọc theo slug + `published`; tắt là 404 ngay; chỉ báo cáo đã publish snapshot; bình luận chỉ khi bật "Hiện bình luận".
- **Layout báo cáo**: JSON khai báo (`schema: 1`, `page` với header/footer lặp, `page_numbers: page_x_of_y`, `blocks`), binding tới nguồn `items`, `decisions`, `commitments` (có cột tính `shift` = "commitment → forecast"), `delivered`, `next_commitments`, `changes`, `insights`, `portfolio_overview`… Version chỉ INSERT. PDF dựng HTML rồi sandbox in. Preset nhúng: `weekly-update`, `team-workflow`, `performance`, không mang tên riêng. Ngôn ngữ trình bày: `language` (`vi`|`en`) trong body là mặc định của layout/mẫu; `RenderReportLayout`/`ExportReportLayoutPdf` nhận `language` để ghi đè mỗi lần xuất (rỗng: theo body, không có thì `en` để layout cũ giữ nguyên). Nhãn cố định (cột mặc định, `None`, stat_line mặc định, tóm tắt tĩnh) theo `LayoutLabels`; prompt tóm tắt AI thêm "Write the summary in …". Báo cáo sprint dựng phía web dùng `config.language` của mẫu, chọn lại được cạnh nút xuất.
- **Tổng quan**: tập project người dùng thấy (D28) quyết định mọi số liệu: Task (lọc "Việc của tôi", board có nhãn project), Thành viên (đổi vai trò hàng loạt), Hiệu suất (tuần/sprint, CSV, PDF), Chất lượng, Báo cáo hợp nhất (mỗi project một dòng).

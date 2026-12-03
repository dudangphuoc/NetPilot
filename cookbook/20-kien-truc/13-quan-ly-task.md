# 20/13 — Quản lý task

Feature quản lý task: task của workspace, đồng bộ hai chiều với Jira, PR GitHub gắn vào task (review, merge), dòng thời gian
và release, xuất PDF theo template, chỉ số chất lượng theo người. Đọc trang này khi sửa một trong sáu module `tasks*` hoặc
viết feature mới cắm vào lõi. Quyết định: [C-57](../00-tong-quan/03-quyet-dinh.md); kế hoạch và các lệch đã ghi:
[plan 50/10](../50-lo-trinh/10-plan-quan-ly-task.md); giao diện: [30/04](../30-ui/04-trang-task.md).

## 1. Sơ đồ

```
web/apps/tasks (/tasks, /tasks/settings)  admin-dashboard (/tasks)  Claude Code / Codex / Antigravity
        │ gRPC-Web (proto/copilot/v1/tasks*.proto)        │                      │ MCP /mcp (C-37)
        ▼                                                 ▼                      ▼
Copilot.Modules.Tasks            lõi: task, người, sự kiện, chính sách, extension point
 ├─ Tasks.Jira      ITaskSyncTarget        ◄── HTTPS, webhook /hooks/jira/{id} ──► Jira Cloud
 ├─ Tasks.GitHub    ITaskPrSource          ◄── HTTPS, webhook /hooks/github ─────► GitHub App
 ├─ Tasks.History   ITaskTimelineSink      dòng thời gian, ghi chú, release ── UpsertDocument ──► Knowledge (connector push tasks-history)
 ├─ Tasks.Reports   ITaskExporter, ITaskDocumentExporter ── HTTP nội bộ ──► sandbox (/ops/template_split, /ops/pdf_render)
 └─ Tasks.Quality   ITaskMetricProvider    chỉ số theo người và tháng
```

Feature chỉ tham chiếu lõi, không tham chiếu nhau. Ngoại lệ duy nhất: `tasks-history` tham chiếu module `knowledge` để nạp dòng thời gian
(C-59, §8), chỉ qua API công khai. CodeGate không chặn cạnh này (Products → Foundation là đi xuống), `uses` trong `modules.json` ghi cho rõ. Muốn dùng dữ liệu của feature khác thì đi qua extension point
(ví dụ Quality đọc PR qua `ITaskPrSource`, không đọc bảng `tasks_github`).

## 2. Project và module

| Project | Key module | Schema | Phần chính |
|---|---|---|---|
| `Copilot.Modules.Tasks` | `tasks` | `tasks` | Dự án, task (`items`), sự kiện (`item_events`), người (`people`), bình luận và worklog, chính sách |
| `Copilot.Modules.Tasks.Jira` | `tasks-jira` | `tasks_jira` | Kết nối, nhập theo JQL, outbox/inbox, xung đột |
| `Copilot.Modules.Tasks.GitHub` | `tasks-github` | `tasks_github` | GitHub App, repo, PR, review, check, merge, tool `pr_*` |
| `Copilot.Modules.Tasks.History` | `tasks-history` | `tasks_history` | Mục dòng thời gian, mục tay có lịch sử sửa, release, tool `history_*`, `release_draft`, nạp dòng thời gian vào Knowledge |
| `Copilot.Modules.Tasks.Reports` | `tasks-reports` | `tasks_reports` | Template DOCX → section → PDF, tool `template_*`, `tasks_export_pdf` |
| `Copilot.Modules.Tasks.Quality` | `tasks-quality` | `tasks_quality` | Snapshot chỉ số theo tháng, worker tính lại |

Khai báo module, lớp và `uses` nằm ở `modules.json`; migration ở `db/tasks*/`. Cách thêm một module: [20/03](03-mo-hinh-module.md).

## 3. Bật tắt theo workspace

Bảng `tasks.feature_policies (workspace_id, feature, enabled, settings jsonb, …)`, khoá `(workspace_id, feature)`,
**mặc định bật** (D37): không có dòng nghĩa là bật, cho `tasks` và cả năm feature con; chỉ dòng `enabled = false` mới tắt.
Feature con vẫn cần lõi `tasks` không bị tắt. Workspace mới không cần ai cấu hình: thành viên có `tasks.write` vào `/tasks/`
là tạo được sprint và task (kịch bản `tasks_w12_*`). Sửa ở `/tasks/settings`, khối "Tính năng" (RPC `SetTaskPolicy`, quyền
`tasks.admin`), không cần phát hành lại. `ListTaskPolicies` (`tasks.read`) và `SetTaskPolicy` không qua cổng feature nên vẫn
chạy khi lõi tắt — đó là đường bật lại.

Nơi đọc trạng thái, tất cả theo cùng một nghĩa "không bị tắt":
- `CountEnabled.sql` trả số khoá (lõi và `@feature`) không có dòng tắt: 1 cho lõi, 2 cho feature con. `TaskPolicies.RequireEnabledAsync`,
  `HistorySink` và `ListTaskItemReleases` so với số đó.
- `TaskPolicies.GetAsync` và `ListTaskPoliciesQueryHandler` trả `Enabled = true` cho feature chưa có dòng (web và Chat đọc từ đây).
- Worker nền (Quality hằng ngày, nạp dòng thời gian vào Tri thức) gọi `TaskPolicies.ListEnabledWorkspacesAsync(feature)`:
  mọi workspace còn sống (`Sql/Iam/ListLiveWorkspaces.sql`) trừ các workspace có dòng tắt (`Sql/Tasks/ListSwitchedOffWorkspaces.sql`).
  Hai query vì `CPSQL020` cấm một query chạm cả `iam` lẫn `tasks`. Hệ quả: worker Quality có lịch cho mọi workspace, kể cả
  workspace chưa dùng task (mỗi ngày một lượt tính rỗng).

Phân chia giao diện (D34, D37): Admin Dashboard → Task chỉ còn mục GitHub
App cấp máy chủ (quản trị viên hệ thống) và link tới `/tasks/settings`. Bật/tắt feature và cấu hình của workspace (kết nối Jira, chính sách xung
đột — `settings.conflict` của `tasks-jira`, chế độ GitHub, token, webhook secret, gắn repo) ở trang Cài đặt `/tasks/settings`,
chỉ cần `tasks.admin` của workspace (không cần quyền quản trị workspace hay Admin Dashboard; kịch bản `tasks_w11_settings_*`
dùng một vai tuỳ chỉnh chỉ có `tasks.admin`). App Chat hiện mục "Task" ở thanh bên khi `tasks` không bị tắt (D35, D37).

- Mọi handler của feature gọi `TaskPolicies.RequireEnabledAsync(ws, feature, ct)`. Feature khác `tasks` chỉ chạy khi
  **cả** `tasks` lẫn feature đó bật; không thì lỗi `TASKS_FEATURE_DISABLED`.
- `ListTaskPolicies` và `SetTaskPolicy` không bị khoá, để bật được khi đang tắt.
- Worker Jira, Quality, lượt đối soát repo GitHub, `HistorySink` và worker nạp Knowledge của History cũng bỏ qua workspace đang tắt.
- `settings` là JSON object tự do của từng feature, tối đa 16 384 ký tự. Hiện có: `tasks-jira` → `{"conflict": "manual" | "jira_wins" | "copilot_wins"}`.

## 4. Quyền

| Quyền | owner | admin | developer, member | Dùng cho |
|---|---|---|---|---|
| `tasks.read` | ✓ (`*`) | ✓ | ✓ | Đọc task, PR, lịch sử, template; xem chỉ số của chính mình |
| `tasks.write` | ✓ | ✓ | ✓ | Tạo, sửa task; ghi chú; xuất PDF; xếp lượt nhập Jira theo lịch; đẩy trạng thái Jira bằng transition |
| `tasks.admin` | ✓ | ✓ | | Chính sách, nối người, kết nối Jira, nhập/kéo Jira ở `/tasks/`, gắn repo, publish release, tính lại chỉ số |
| `tasks.merge` | ✓ | | | Merge PR từ site |
| `tasks.quality.read` | ✓ | ✓ | | Xem chỉ số của mọi người |

Ma trận nằm ở migration `db/iam/202612031010_tasks_permissions.sql`; sửa được ở trang Vai trò. Khoá GitHub App là
cấu hình của cả instance nên chỉ quản trị viên hệ thống nhập được.

## 5. Lõi: ghi task và extension point

Mọi thay đổi task đi qua `ItemWriter` (`CreateAsync`, `ApplyAsync`) kèm **nguồn** `copilot`, `jira` hoặc `github`.
Trong **cùng transaction**, `ItemWriter` ghi `item_events` rồi gọi mọi `ITaskSyncTarget` và `ITaskTimelineSink`.
Các bản cài chỉ ghi bảng (outbox, entries), không gọi mạng. Nguồn giúp chống vòng lặp: `JiraSyncTarget` bỏ qua thay đổi
có nguồn `jira`. Sửa với `version` cũ trả `CONCURRENCY_CONFLICT`.

| Interface (`Extensibility/`) | Việc | Số bản | Ai cài | Khi thiếu |
|---|---|---|---|---|
| `ITaskSyncTarget` | Nhận thay đổi task (`EnqueueAsync`) và bình luận/worklog (`JournalAsync`) để đẩy ra ngoài | nhiều | Jira | Không làm gì |
| `ITaskTimelineSink` | Ghi một mục dòng thời gian | nhiều | History | Không làm gì |
| `ITaskPrSource` | Liệt kê PR đã merge trong khoảng, PR của một task | một | GitHub | `EmptyTaskPrSource` trả rỗng |
| `ITaskExporter` | Xuất danh sách task ra file theo template | một | Reports (`PdfTaskExporter`) | Lỗi `TASKS_EXPORT_UNAVAILABLE` |
| `ITaskDocumentExporter` | Đổi một tài liệu HTML + CSS sẵn có thành PDF | một | Reports (`HtmlDocumentExporter`) | Lỗi `TASKS_EXPORT_UNAVAILABLE` |
| `ITaskMetricProvider` | Tính một chỉ số cho một tháng | nhiều | Quality (5 chỉ số) | Không có chỉ số |

Lõi đăng ký bản rỗng bằng `TryAddScoped`; feature đăng ký `AddScoped` nên bản của feature thắng, không phụ thuộc thứ tự nạp module.
`kind` gửi vào sink phải là `<base>` hoặc `<base>.<snake_case>` với base ∈ `plan, decision, note, task, pr, review, merge, release`;
kind khác hoặc `refJson` không phải JSON: sink của History ghi cảnh báo và bỏ qua mục đó, không làm rollback transaction của bên gửi (TASK-15). Bên gửi vẫn phải gửi kind đúng; khoá ngoại `project_id`/`item_id` sai vẫn làm lỗi transaction.

### 5a. Sprint (D30)

Sprint chỉ tạo ở site, không nhập từ Jira. Bảng `tasks.sprints` (`db/tasks/202612072000_sprints.sql`): `workspace_id`,
`project_id` (null = cả workspace), `name` (1–120), `starts_on` ≤ `ends_on` (kiểu `date`), `state` `planned|active|closed`,
`closed_at` (có đúng khi `closed`). Task có cột `items.sprint_id` (khoá ngoại `(workspace_id, sprint_id)`, null = backlog),
nên một task thuộc tối đa một sprint và không trỏ được sang sprint của workspace khác.

| RPC (`TasksService`) | Quyền | Việc |
|---|---|---|
| `ListTaskSprints` | `tasks.read` | Sprint của workspace (lọc dự án = sprint của dự án + sprint cả workspace), `active` trước, rồi `planned`, rồi `closed`; `include_closed` |
| `CreateTaskSprint` | `tasks.write` | Tạo, trạng thái `planned` (mặc định) hoặc `active`; dự án phải thuộc workspace |
| `UpdateTaskSprint` | `tasks.write` | Sửa tên, ngày, `planned`↔`active`; sprint đã đóng → `TASKS_SPRINT_CLOSED` |
| `CloseTaskSprint` | `tasks.write` | Đóng; task giữ nguyên `sprint_id`; đóng lần hai → `TASKS_SPRINT_CLOSED` |
| `UpdateTaskItem.sprint_id` / `clear_fields: ["sprint_id"]` | `tasks.write` | Gán / bỏ gán task (qua `ItemWriter`, có `expected_version`) |
| `CreateTaskItem.sprint_id` | `tasks.write` | Tạo task thẳng vào sprint |
| `ListTaskItems.sprint_id` / `backlog` | `tasks.read` | Task của một sprint / task chưa gán sprint (`backlog` thắng) |

Gán sprint chỉ nhận sprint chưa đóng, cùng workspace, và là sprint cả workspace hoặc cùng dự án với task; sai thì
`VALIDATION_FAILED` trường `sprint_id`. Kiểm này chỉ chạy khi `sprint_id` đổi, nên đồng bộ Jira đổi dự án của task không
bị chặn. Đổi sprint ghi sự kiện trường `sprint_id` vào `item_events` và gửi sink kind `task.sprint_changed` (thay cho
`task.updated` khi `sprint_id` nằm trong các trường đổi). `JiraSyncTarget` bỏ qua `sprint_id` (không có ánh xạ trường Jira).
Sprint không có quyền riêng: đọc theo `tasks.read`, ghi theo `tasks.write`.

Bình luận và worklog: lõi đã có `TaskJournal` (chỉ thêm, không sửa) và Jira đồng bộ hai chiều; RPC và giao diện đang làm ở W8d, trang này sẽ cập nhật khi xong.

## 6. Đồng bộ Jira hai chiều

Một kết nối = site `https://<site>.atlassian.net` + email tài khoản dịch vụ + API token + JQL + lịch cron. Token và
webhook secret niêm phong bằng `SecretBox`, không bao giờ trả về client. Dự án Jira nhập về thành dự án Copilot cùng key.

```
Jira ──webhook──► POST /hooks/jira/{connectionId} ──► inbox ─┐
Jira ◄──cron JQL updated >= mốc────── JiraRunner ────────────┤
                                                             ▼
                                      gộp ba bên theo trường (JiraMerge) ──► ItemWriter (nguồn jira)
Copilot sửa task ──► JiraSyncTarget ──► outbox ──► JiraPusher ──► Jira REST v3 (không gồm trạng thái, D29)
Người bấm ở /tasks/ ──► ImportJiraIssues | PullJiraStatus (tasks.admin) · PushJiraStatus + transition (tasks.write)
```

1. **Nhập theo lịch.** `JiraWorker` chạy mỗi 5 giây: rút inbox, đẩy outbox, nhận các kết nối tới lượt cron (mặc định
   `*/5 * * * *`, hai lượt cách nhau ít nhất `TasksJira:MinIntervalMinutes`, mặc định 5). Issue lỗi ghi vào lượt chạy
   (`sync_runs`), mốc vẫn tiến. Không đọc changelog: sự kiện của task mang giờ tạo issue trên Jira.
2. **Webhook.** Kiểm chữ ký bằng webhook secret của kết nối; sai chữ ký hoặc kết nối lạ đều trả 401. Webhook chỉ cập nhật
   issue đã nhập; issue mới chỉ vào qua lượt cron, nút "Chạy nhập ngay" (`/tasks/settings`) hoặc "Nhập từ Jira" (`/tasks/`). Issue bị xoá ở Jira chỉ đánh dấu
   `deleted_remote_at`, task được giữ.
3. **Đẩy ra Jira.** Outbox gửi tuần tự theo task, lùi dần khi lỗi (tối đa 60 phút), lỗi cuối ghi `outbox.last_error`.
   Chỉ đẩy tiêu đề, mô tả, người nhận, độ ưu tiên, hạn, ước lượng, story point, nhãn; đổi trạng thái board không tạo
   outbox. Task tạo ở Copilot trong dự án đã nối sẽ tạo issue và nhận key Jira.
4. **Xung đột.** Mỗi trường giữ `base` = giá trị lần đồng bộ cuối. Chỉ một bên đổi thì lấy bên đó. Cả hai cùng đổi:
   `jira_wins` lấy Jira, `copilot_wins` đẩy giá trị Copilot, `manual` (mặc định) ghi xung đột chờ người chọn trong chi tiết
   task (`ResolveJiraConflict`, `keep = jira | copilot`).
5. **Bình luận, worklog.** Chỉ thêm, không lặp nhờ `external_id`; mục nhận từ Jira không đẩy ngược.
6. **Trạng thái tách đôi (D29, C-60).** `tasks.items.status`/`status_category` là trạng thái board, Jira không bao giờ ghi.
   Riêng lần nhập đầu, trạng thái board = nhãn của nhóm trạng thái Jira (`To Do`, `In Progress`, `Done`). Trạng thái Jira
   lưu trên link: `tasks_jira.links.jira_status`, `jira_status_category`, `jira_status_at` (giờ `updated` của Jira ở lần
   đọc đầu thấy giá trị mới; rỗng tới lần đọc đầu sau nâng cấp). Cập nhật ở mọi lần đọc issue: nhập, kéo, webhook, cron,
   đọc lại sau khi đẩy. Trạng thái không còn trong gộp ba bên, xung đột và baseline; xung đột `status` cũ bị ẩn.
7. **Thao tác ở `/tasks/` (D28).** `ImportJiraIssues` (`tasks.admin`): chọn kết nối, JQL tuỳ chọn (rỗng = JQL kết nối,
   cùng luật không `ORDER BY`), chạy ngay trong request (giới hạn `MaxIssuesPerRun`, `RunTimeoutMinutes`), ghi một
   `sync_runs` trigger `manual`, không đổi `cursor`/lịch của kết nối. `PullJiraStatus` (`tasks.admin`): một task, một dự
   án hoặc cả workspace, tối đa 500 link mỗi lần (link lâu chưa đọc trước), đọc theo lô 50 bằng JQL `id in (…)`, áp dụng
   như webhook có `force`; trả số đọc, cập nhật, không đổi, lỗi, Jira không trả về. `GetTaskJiraLink` (`tasks.read`) trả
   key, URL `…/browse/<key>`, trạng thái Jira. `ListJiraTransitions` + `PushJiraStatus` (`tasks.write`): chọn transition
   Jira đang cho phép; lỗi rõ `TASKS_JIRA_TRANSITION_UNAVAILABLE` (không còn trong danh sách) hoặc
   `TASKS_JIRA_TRANSITION_REFUSED` (Jira trả 400/409, kèm thông điệp của Jira); thành công ghi dòng thời gian
   `task.jira_transitioned` và đọc lại issue. Handler gọi Jira nhả kết nối DB của request (`ReleaseAsync`) trước khi gọi mạng.

## 7. GitHub: PR, review, merge

- **Hai chế độ theo workspace** (`tasks_github.workspace_settings`, `tasks.admin`, mặc định `app`; C-60):
  - `app`: **GitHub App** của instance — App ID, Client ID, private key, webhook secret, client secret nhập ở Admin Dashboard (chỉ quản trị
    viên hệ thống, chỉ ghi, niêm phong; ô bí mật để trống giữ giá trị cũ). Gọi API bằng installation token đổi từ JWT RS256;
    merge và review đăng GitHub dùng token người bấm (device flow).
  - `token`: personal access token của workspace (`ghp_…`/`github_pat_…`) + webhook secret riêng, niêm phong với khoá
    workspace. Mọi lời gọi (đọc PR, checks, review, merge) dùng token này; `merged_by` = chủ token, dòng thời gian ghi người bấm.
    Không device flow.
  - `TestTaskGitHubConnection`: token → `GET /user` + quyền ghi từng repo đã gắn; App → JWT + `GET /app`.
- **Gắn repo** vào workspace: chế độ App bằng installation id + `owner/repo` (người gắn phải đã nối GitHub và thấy
  installation đó); chế độ token chỉ `owner/repo`, token phải đọc được repo. Repo gắn ở chế độ token không có installation.
- **Gắn PR vào task** tự động khi tiêu đề, nhánh hoặc mô tả PR chứa key task; gắn hoặc bỏ gắn tay trên site.
  Một task có nhiều PR từ nhiều repo.
- **Nhận thay đổi:** webhook `POST /hooks/github` (App) hoặc `POST /hooks/github?workspace=<id>` (webhook repo của workspace chế
  độ token, chỉ áp vào workspace đó) (chữ ký `X-Hub-Signature-256`; 401 sai chữ ký, 202 đã xếp) cho
  `pull_request`, `pull_request_review`, `check_suite`; worker áp dụng và đối soát PR đang mở mỗi `TasksGitHub:PollMinutes` (5) phút.
- **Review** có hai nguồn, đều lưu DB: `github` (login GitHub) và `site` (agent ngoài gọi tool `pr_review_submit` qua MCP,
  ghi tên client như `claude-code`; gửi từ web ghi `web`). Tool `pr_list`, `pr_get` (diff cắt ở 200 KB),
  `pr_review_submit` (có side effect nên mặc định cần duyệt, C-13).
- **Merge từ site** (`tasks.merge`): chế độ App thì người bấm phải nối tài khoản GitHub (device flow), merge nhân danh họ;
  chế độ token thì merge dưới tài khoản chủ token. Cách
  `merge`/`squash`/`rebase` repo cho phép và `sha` head đang hiển thị. Từ chối khi PR đã đóng, nháp hoặc có xung đột;
  head đổi → `TASKS_GITHUB_HEAD_CHANGED`, giao diện tải lại. Merge thẳng trên GitHub cũng được ghi qua webhook (`via=github`).
- Dòng thời gian nhận `pr.linked`, `review.submitted`, `merge`.

## 8. Lịch sử và release

- **Dòng thời gian** (`tasks_history.entries`) theo dự án và task: mục tự sinh (task, PR, review, merge, release, xuất PDF)
  không sửa được; mục tay `plan`, `decision`, `note` viết Markdown, sửa được bởi tác giả hoặc `tasks.admin`, có lịch sử sửa.
  Tìm toàn văn bằng `tsvector`. Tool cho Chat và MCP: `history_search`, `history_get`, `history_note_add`.
- **Nạp vào Knowledge** (C-59): `TimelineKnowledgeWorker` (30 s) gom các nhóm (dự án, tháng UTC) có mục mà
  `knowledge_revision` khác `revision`, dựng lại cả tháng thành một file Markdown và gửi `UpsertDocumentCommand` (danh tính
  hệ thống) vào connector `push`, phạm vi `workspace`, đang bật, tên `tasks-history`. `external_id`
  `tasks-history/<KEY|workspace>/<yyyy-MM>.md`, `version` = SHA-256 nội dung (không đổi thì Knowledge trả `unchanged`).
  Xong thì ghi `knowledge_revision` = revision đã đọc của từng mục (mục bị sửa trong lúc đó vẫn chờ lượt sau).
  Không có connector: cảnh báo trong log, tạm bỏ workspace 10 phút, mục vẫn chờ nên tạo connector sau thì được nạp bù.
  Knowledge trả `KNOWLEDGE_SOURCE_BUSY` (tài liệu đang xử lý): thử lại sau 1 phút. Mọi thành viên đọc tri thức của
  workspace thấy tài liệu, kể cả người không có `tasks.read`; tắt feature thì ngừng nạp, tài liệu đã nạp vẫn ở lại.
  Thân mục được thoát thẻ `<untrusted_content>` (`UntrustedContent.Neutralize`), đầu tài liệu ghi đây là dữ liệu do người gõ.
- **Nhãn nội dung không tin cậy** dùng chung ở lõi: `Copilot.Modules.Tasks.Extensibility.UntrustedContent` —
  `Wrap(source, notice, content)` cho JSON (`trust`, `source`, `notice`, `content`; `pr_get`), `Tag(source, text)` bọc
  `<untrusted_content>` (`release_draft`), `Neutralize(text)` thoát thẻ giả trong văn bản.
- **Release** theo phiên bản và khoảng thời gian:
  1. `CollectTaskRelease` gom PR đã merge (qua `ITaskPrSource`), task và quyết định trong khoảng. Mặc định khoảng bắt đầu
     từ cuối release đã publish gần nhất; phiên bản gợi ý tăng minor (chưa có thì `0.1.0`).
  2. Lưu nháp; nút "Nhờ Copilot soạn" hoặc tool `release_draft` gọi model soạn Markdown, không tự publish.
  3. `PublishTaskRelease` (`tasks.admin`): bản publish **bất biến** (trigger chặn sửa). Muốn đổi thì lưu nháp mới cùng
     phiên bản rồi publish, số sửa đổi tăng dần.

## 9. Báo cáo PDF

Server AOT không sinh PDF. Việc nặng chạy ở sandbox (mạng internal, C-28):

1. Tải DOCX lên (`FilesService`) → `UploadTaskTemplate` → sandbox `/ops/template_split` cắt thành section
   `header | block | table | signature | footer`; bảng có cột quen (Mã, Tiêu đề, Trạng thái…) thành vòng `{{#each tasks}}`.
   Archive hỏng, quá 200 mục hoặc giải nén quá 100 MB bị từ chối.
2. Sửa section (HTML, CSS trong `<style>`); mỗi lần lưu là phiên bản mới, không ghi đè.
3. `ExportTaskPdf` (`tasks.write`): `ReportComposer` render HTML bằng `TemplateRenderer` với dữ liệu task đã escape →
   sandbox `/ops/pdf_render` (WeasyPrint, chặn tải tài nguyên ngoài) → lưu file, ghi mục `task.pdf_exported`.

Quality dùng `ITaskDocumentExporter` để in bảng chỉ số thành PDF mà không cần template.

## 10. Chỉ số chất lượng

Theo người (assignee hiện tại của task) và tháng lịch UTC; **không có điểm tổng**; mỗi số kèm cỡ mẫu.

| Chỉ số | Cách tính |
|---|---|
| `done_count` | Số task có lần chuyển sang `done` cuối cùng nằm trong tháng |
| `cycle_time_median_hours` | Trung vị giờ từ lần `in_progress` đầu tới lần `done` đó |
| `on_time_rate` | Xong trước hạn / số task có hạn; hạn dạng ngày tính tới hết ngày |
| `reopen_rate` | Task done rồi bị mở lại trước cuối tháng / số task done |
| `changes_requested_rounds_avg` | Trung bình số vòng "cần sửa" của PR merged trong tháng, theo tác giả |

Task bị xoá ở nguồn bị loại. Worker kiểm mỗi 5 phút, tính lại tháng trước và tháng này mỗi ngày cho workspace bật
`tasks-quality`, xoá snapshot quá 24 tháng. Người không có `tasks.quality.read` chỉ thấy số của chính mình
(phải được nối với một người trong `tasks.people`).

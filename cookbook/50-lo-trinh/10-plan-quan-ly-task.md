# PLAN-quan-ly-task — Quản lý task: Jira hai chiều, PR GitHub + review + merge, site lịch sử/release, PDF theo template, chất lượng nhân viên

> Trạng thái: **đang thực hiện** (duyệt 2026-12-03). Người dùng chọn "theo đề xuất" cho mọi câu Q1–Q22 (D27). Mọi wave đã mở khoá; ghi `chờ Qn` ở tiêu đề wave chỉ còn để truy nguồn. Tài liệu: [20/13](../20-kien-truc/13-quan-ly-task.md), [30/04](../30-ui/04-trang-task.md); việc còn lại: [50/05 §7](05-can-sua.md#7-quản-lý-task-c-57).

## Mục tiêu
Một trang **Task** (`/tasks`) là bề mặt chính của chức năng; **Chat chỉ là widget hỗ trợ** nhúng bên phải trang (người dùng chốt 2026-12-03).
Dùng chung đăng nhập, workspace, thiết kế và client proto. Bảy năng lực:
1. **Nhập task từ Jira** theo dự án/JQL do workspace chọn.
2. **Quản lý task trong Copilot và đồng bộ hai chiều** với Jira (sửa ở đâu cũng sang bên kia; xung đột có luật rõ).
3. **PR GitHub gắn vào task**: một task gắn nhiều PR, từ nhiều repo (chỉ GitHub — người dùng chốt).
4. **Review code PR**: kết quả lấy từ GitHub (review, comment, check) **hoặc** từ chính site — agent ngoài (Antigravity, Claude, Codex…) review qua MCP của Copilot rồi ghi kết quả. Mọi kết quả **lưu DB** để làm trí nhớ bền và tra cứu sau.
5. **Merge từ site**: nút đồng ý merge, chọn `merge` / `squash` / `rebase`. Người dùng bấm trên site hoặc merge thẳng trên GitHub; cả hai đều được ghi nhận.
6. **Site lịch sử + release**: ghi lại quá trình từ plan → task → PR → review → merge → release, kèm **quyết định và ghi chú**. Release lấy từ PR đã merge + nhập tay; Copilot giúp đóng gói thành **tài liệu release publish** trên site lịch sử.
7. **Xuất PDF theo template** (đính kèm template → cắt thành phần → chỉnh tiếp) và **thống kê chất lượng nhân viên** theo bộ chỉ số **do người dùng chốt** (Q7–Q9).

Mỗi năng lực là **project riêng có chủ riêng** (một người/nhóm chịu trách nhiệm, ghi trong `cookbook/40-module/README.md`), bật/tắt và chỉnh chính sách theo workspace ở **Admin Dashboard**, không phát hành lại.

## Khảo sát (số liệu có nguồn, đo 2026-12-03 trên `feat/knowledge-phase4` @ `49dbfe8`)
- **Cây kiểm được:** `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`, 14,7 s;
  `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `gate: 0 enforced violations`.
- **Module:** `modules.json` có 12 mục, lớp `Kernel/Foundation/Core/Products/Channels`; module sản phẩm mẫu là `evals`
  (`"layer": "Products", "schema": "evals", "uses": ["identity","runs"]`). Khai module bằng
  `[assembly: HarnessModule(typeof(...), "evals", ModuleLayer.Products)]` (`src/Modules/Copilot.Modules.Evals/EvalsModule.cs:7`), DI qua `services.AddGeneratedHandlers()` (`:16`).
- **Tiền lệ "feature là project riêng":** `src/Modules/Copilot.Modules.Knowledge.Qdrant` là project riêng, chỉ tham chiếu
  `Harness.Abstractions`, `Cqrs`, `Copilot.Modules.Knowledge`; có dòng riêng trong `modules.json` (`"knowledge-qdrant": {"uses": ["knowledge"]}`) và `Copilot.slnx:31`.
- **Quyền:** danh mục cố định `src/Modules/Copilot.Modules.Identity/Access/Permissions.cs:7-11` (15 quyền, chưa có quyền task);
  ma trận vai trò → quyền trong DB `db/iam/202611272000_roles_v2.sql:18-25` (owner `*`, admin, developer, member chỉ `workspace.read`).
  Thêm quyền = migration chèn `iam.role_permissions` + thêm chuỗi vào `Permissions.Catalog`.
- **Bật tắt hiện có:** không có bảng "feature theo workspace". Gần nhất: cờ `flags` trong `agents.environments`
  (`src/Modules/Copilot.Modules.Agents/Environments/EnvironmentRules.cs:33-35`, dành cho prompt) và `gov.kill_switches` (`db/gov/202611251800_gov.sql:15`). ⇒ cần bảng chính sách mới (D5).
- **Hàng đợi / worker:** không có broker; C-11 (`cookbook/00-tong-quan/03-quyet-dinh.md:17`) chốt "Postgres là kho duy nhất, outbox Postgres + dispatcher trong tiến trình".
  Worker nền mẫu có lịch + lease: `src/Modules/Copilot.Modules.Knowledge/Connectors/ConnectorWorker.cs`, `ConnectorSchedule.cs`, `ConnectorClaim.cs` (C-55).
  Bí mật niêm phong: `src/Framework/Copilot.Security/SecretBox.cs:5`. Gọi HTTP ra ngoài có chặn host: `Knowledge/Connectors/ConnectorHostGuard.cs`, `ConnectorHttp.cs` (chỉ đọc làm mẫu).
- **GitHub hiện có:** đăng nhập GitHub bằng **device flow** của OAuth App instance cho connector Copilot (C-36):
  `src/Modules/Copilot.Modules.Providers/Connectors/StartGitHubLogin.cs`, `GitHubLoginPolled.cs`, `GitHubOptions.cs`. Chưa có GitHub App, webhook GitHub, hay API PR.
- **MCP server của harness (C-37):** `src/Channels/Copilot.Channels.Connect/Mcp/McpRpc.cs:31` (`tools/call`); `tools/list` = mọi `AITool` đăng ký trong DI, lọc theo quyền/workspace của key
  (`src/Modules/Copilot.Modules.Runs/Mcp/McpSessions.cs:34-36`), mọi lời gọi qua governance (`:80-101`) ⇒ tool mới của feature tự xuất hiện cho Claude Code/Codex/Antigravity.
- **Chat để nhúng widget:** `proto/copilot/v1/chat.proto:12` `rpc Stream`, `StreamRequest` (`:28-42`) có `thread_id`, `context_json`, `workspace_id`, `file_ids` ⇒ widget gọi thẳng `api.chat.stream` với ngữ cảnh task, không cần sửa app Chat.
- **Sinh PDF hiện có:** sandbox Python (`deploy/infra/sandbox/app.py:160` `POST /ops/report`, `:170` nhánh pdf, `:235-242` reportlab + font DejaVu),
  gọi từ `src/Modules/Copilot.Modules.Files/Plugins/SandboxClient.cs:14-17`. Sandbox ở mạng internal, không ra ngoài (C-28, C-35). `requirements.txt` **chưa** có HTML→PDF.
- **Template:** renderer Handlebars tự viết, AOT (`src/Harness/Copilot.Harness/TemplateRenderer.cs`, C-12).
- **Web:** `web/apps/{chat,admin-dashboard,landing}`; Chat basepath `/chat` (`web/apps/chat/src/main.tsx:40-43`); Admin 25 trang lazy (`web/apps/admin-dashboard/src/router.tsx:10-26`, cây route `:33-36`). Gói chung `web/packages/{ui,client}`.
- **Kịch bản:** `tools/Copilot.Scenarios` có `FakeHttpServer.cs`, `FakeConnector.cs` ⇒ giả Jira và GitHub trong tiến trình, không cần dịch vụ thật trong CI.
- **Lộ trình cũ:** Jira là `H12 Connectors` ở P3 (`cookbook/40-module/README.md:19`). Plan này kéo phần Jira-task lên trước, không làm ingestion/triage của H12.
- **Ràng buộc phiên khác:** PR 25 (Knowledge) do phiên khác sửa ⇒ plan **không chạm** `src/Modules/Copilot.Modules.Knowledge*`, `db/knowledge`, `proto/copilot/v1/knowledge.proto`, `proto/copilot/v1/context.proto`, trang knowledge của Admin.
- **Không có cổng slnx** trong repo: `grep -rln slnx tools/Copilot.CodeGate` rỗng ⇒ lệnh kiểm slnx nằm trong "Kiểm chung" (D14).

## Đề xuất kiến trúc

```
web/apps/tasks (/tasks)  ── Task · PR · Review · Release · Lịch sử · Template · Thống kê │ widget Chat (api.chat.stream + context_json)
web/apps/admin-dashboard ── trang Task: bật/tắt feature, kết nối Jira, GitHub, chính sách
        │ gRPC-Web (proto tasks*.proto)
        ▼
Copilot.Modules.Tasks            lõi: task, người, sự kiện, chính sách, extension point
 ├─ Tasks.Jira                   kết nối, nhập, đồng bộ hai chiều        ◄─ HTTPS ─► Jira Cloud
 ├─ Tasks.GitHub                 repo, PR gắn task, review, check, merge ◄─ HTTPS ─► GitHub (App + webhook)
 ├─ Tasks.History                dòng thời gian, quyết định, ghi chú, release, tra cứu
 ├─ Tasks.Reports                template → section → PDF                ── HTTP nội bộ ─► sandbox WeasyPrint
 └─ Tasks.Quality                chỉ số chất lượng (chờ Q7–Q9)
Claude Code / Codex / Antigravity ── MCP /mcp (C-37) ─► tool pr_* , history_* của feature
```

- **Lõi `tasks`**: `projects`, `items`, `item_events` (lịch sử, nguồn `copilot`/`jira`/`github`), `people` (người Copilot ↔ tài khoản Jira/GitHub), `feature_policies`.
  Extension point: `ITaskSyncTarget` (đẩy thay đổi ra ngoài), `ITaskExporter` (xuất file), `ITaskMetricProvider` (chỉ số), `ITaskTimelineSink` (ghi một mục vào dòng thời gian).
  Feature cài interface, không đọc bảng của nhau. History là sink duy nhất; Jira/GitHub/Reports gửi mục dòng thời gian qua `ITaskTimelineSink`.
- **Tasks.GitHub**: `repos`, `pull_requests` (repo, số, tiêu đề, trạng thái, head sha, mergeable, check tổng hợp), `item_prs` (task ↔ PR, nhiều–nhiều), `reviews` (nguồn `github`/`site`, tác giả hoặc tên agent, kết luận, nội dung Markdown, phát hiện jsonb), `merges` (ai, cách, sha, lúc, `via` `site`/`github`).
- **Tasks.History**: `entries` (loại `plan|decision|note|task|pr|review|merge|release`, tham chiếu, Markdown, tác giả, lúc, `tsvector` để tìm), `releases` (phiên bản, tiêu đề, trạng thái `draft|published`, Markdown, danh sách PR, ghi chú nhập tay).
- **Tasks.Reports**, **Tasks.Quality**: như bản trước (template phiên bản bất biến; snapshot chỉ số).

### Kết nối Jira (người dùng chốt ở Q1–Q4)
| Vấn đề | Đề xuất | Đánh đổi |
|---|---|---|
| Bản Jira | **Cloud trước** (REST v3, ADF); Server/DC là adapter thứ hai nếu Q1 cần | DC khác định dạng mô tả và xác thực |
| Xác thực | **API token tài khoản dịch vụ** (Basic email:token); OAuth 3LO theo người để sau | Mọi sửa trên Jira mang tên tài khoản dịch vụ |
| Nhận thay đổi | **Webhook** `POST /hooks/jira/<connection>` có HMAC + **polling đối soát** JQL `updated >= "<mốc>"` | Webhook cần địa chỉ public; polling là lưới an toàn |
| Đẩy thay đổi | Outbox Postgres theo item, gửi tuần tự, lùi khi lỗi, tôn trọng `429 Retry-After` | Chậm vài giây, không mất thay đổi |
| Trạng thái | Đổi bằng **transition**, bảng ánh xạ trạng thái ↔ transition theo dự án | Workflow có thể bắt buộc trường ⇒ báo lỗi về UI |
| Xung đột | **Gộp ba bên theo trường** (base = ảnh chụp lần đồng bộ cuối); hai bên cùng đổi ⇒ theo chính sách `jira_wins`/`copilot_wins`/`manual`; bình luận, worklog chỉ thêm | Lưu base mỗi trường; `manual` cần người xử lý |
| Chống vòng lặp | D15 (nguồn thay đổi) + bỏ qua webhook có `updated` ≤ mốc đã ghi | — |

### GitHub: PR, review, merge (người dùng chốt: chỉ GitHub; merge bằng nút site hoặc trên GitHub; review từ GitHub hoặc site, lưu DB)
| Vấn đề | Quyết định đề xuất | Đánh đổi |
|---|---|---|
| Đọc repo, PR, review, check | **GitHub App** của instance cài vào org/repo, quyền `pull_requests: write`, `contents: write`, `checks: read`, `metadata: read`; token cài đặt (installation token) đổi từ JWT ký bằng private key niêm phong | Cần tạo và cài App một lần (Q15) |
| Nhận sự kiện | Webhook App `POST /hooks/github` (HMAC `X-Hub-Signature-256`): `pull_request`, `pull_request_review`, `pull_request_review_comment`, `check_suite`, `push` + polling đối soát PR đang mở mỗi 5 phút | Như Jira |
| Gắn PR vào task | Tự động khi tiêu đề/nhánh/mô tả PR chứa key task (`ABC-123`) + gắn tay trên site; nhiều PR, nhiều repo | Key sai ⇒ gắn tay sửa |
| Review từ site | Tool MCP/Chat `pr_list` (PR của task), `pr_get` (mô tả, file đổi, diff có giới hạn kích thước), `pr_review_submit` (kết luận `approve`/`changes`/`comment`, Markdown, phát hiện có file:line); ghi `reviews` nguồn `site` + tên client MCP | Diff lớn bị cắt; agent đọc phần còn lại bằng git của chính nó |
| Merge | Nút **Đồng ý merge** + chọn cách trong số cách repo cho phép (`allow_merge_commit/squash/rebase`); gọi `PUT /repos/{o}/{r}/pulls/{n}/merge` với `sha` = head đã hiển thị (đổi head ⇒ GitHub từ chối, UI tải lại). **Merge nhân danh người bấm** bằng token người dùng của GitHub App (device flow như C-36) để GitHub ghi đúng tên; branch protection của GitHub vẫn áp dụng, site không thêm cổng riêng | Người bấm phải nối tài khoản GitHub một lần (Q16) |
| Merge trên GitHub | Webhook `pull_request.closed` + `merged=true` ⇒ ghi `merges` `via=github`, mục dòng thời gian | — |

### Site lịch sử và release (người dùng chốt: site history ghi từ plan → task → release, quyết định, ghi chú)
- **Dòng thời gian** theo dự án và theo task: mục tự sinh (tạo/sửa task, PR mở, review, merge, release) + mục nhập tay (`plan`, `decision`, `note`) bằng Markdown. Mục tự sinh không sửa được; mục tay có lịch sử sửa.
- **Release**: chọn repo/dự án + khoảng (từ release trước tới nay) ⇒ hệ thống gom PR đã merge, task liên quan, quyết định trong khoảng; người dùng thêm ghi chú tay; **Copilot soạn nháp** (tool `release_draft` gọi chuyên gia `auto` với dữ liệu đã gom, chỉ trả Markdown, không tự publish); người dùng sửa rồi bấm **Publish** ⇒ trang release cố định trên site lịch sử, có thể xuất PDF qua Reports.
- **Tra cứu / trí nhớ bền**: tìm toàn văn `tsvector` trên `entries` + `reviews`; tool `history_search`, `history_get` cho Chat và MCP để agent hỏi lại "vì sao quyết định X". Nạp vào Knowledge là việc sau (BACKLOG), không chạm module Knowledge trong plan này.

### Sinh PDF tương thích Native AOT (người dùng chốt ở Q5–Q6)
- Server AOT không sinh PDF: render section bằng `TemplateRenderer` ra HTML + CSS in ấn, sandbox `POST /ops/pdf_render` (**WeasyPrint**) trả PDF, lưu `FileStore`.
  Lý do: thư viện PDF .NET chưa đo AOT (QuestPDF kéo SkiaSharp native); sandbox đã có, cô lập. Dự phòng nếu Q6 bác: spike `dev:aot-auditor` cho QuestPDF trong `tools/prototypes`.
- Cắt template: sandbox `POST /ops/template_split` (DOCX → HTML bằng mammoth, tách theo tiêu đề, bảng, ngắt trang, header/footer) ⇒ section `header|footer|block|table|signature`; bảng lặp đổi thành `{{#each tasks}}`; model chỉ gợi ý gán biến, người dùng xác nhận.
- Chỉnh tiếp trên tab Template hoặc qua widget Chat (`template_section_get/update/preview`); mỗi lần lưu là phiên bản bất biến.

### Chất lượng nhân viên (nghiệp vụ — KHÔNG tự chốt; ứng viên để người dùng chọn ở Q7)
| Nhóm | Chỉ số ứng viên | Nguồn |
|---|---|---|
| Khối lượng | Task hoàn thành / kỳ; story point hoàn thành; PR merge | Jira, GitHub |
| Tốc độ | Cycle time, lead time, thời gian chờ review PR, thời gian từ review tới merge | lịch sử, GitHub |
| Đúng hạn | Tỉ lệ xong trước due date; số ngày trễ trung bình | due date |
| Ước lượng | Sai lệch worklog so với estimate | worklog |
| Chất lượng đầu ra | Tỉ lệ mở lại; bug liên kết tới task đã Done trong N ngày; số vòng `changes requested` mỗi PR; số phát hiện review mức cao | lịch sử, review |
| Phối hợp | Thời gian phản hồi bình luận; số review đã làm cho người khác | Jira, GitHub |

Rủi ro: chỉ số đơn lẻ dễ bị "chơi"; so người khác loại việc không công bằng; dữ liệu cá nhân cần giới hạn người xem (Q8).

## Câu hỏi mở (người dùng chốt; mỗi câu có đề xuất)
| # | Câu hỏi | Đề xuất | Chặn |
|---|---|---|---|
| Q1 | Jira **Cloud** hay **Server/Data Center**? | Cloud | W2, W3 |
| Q2 | Xác thực Jira: token tài khoản dịch vụ, OAuth 3LO theo người, hay cả hai? | Token dịch vụ | W2, W3 |
| Q3a | Prod có cho Jira/GitHub gọi webhook vào `copilot.<domain>` không? | Có | W3, W5 |
| Q3b | Chu kỳ polling đối soát? | 5 phút | W3, W5 |
| Q4a | Hai bên sửa cùng trường: Jira thắng, Copilot thắng, hay người xử lý? | Người xử lý | W3 |
| Q4b | Đồng bộ trường nào (tiêu đề, mô tả, trạng thái, người nhận, ưu tiên, due date, nhãn, bình luận, worklog)? | Cả danh sách + story point (Q11) | W3 |
| Q4c | Task tạo trong Copilot có tự tạo issue Jira không? | Có, khi task thuộc dự án đã nối Jira | W3 |
| Q5 | Template là **DOCX**, **PDF** hay HTML? Có mẫu thật để đính kèm không? | DOCX | W4 |
| Q6 | Sinh PDF ở sandbox (WeasyPrint) hay bắt buộc trong tiến trình .NET? | Sandbox | W4 |
| Q7 | Chọn chỉ số chất lượng nào, có điểm tổng không, kỳ tính? | Bộ tối thiểu để gật/sửa: task hoàn thành, cycle time trung vị, tỉ lệ đúng hạn, tỉ lệ mở lại, số vòng `changes requested`; không điểm tổng; theo tháng | W7 |
| Q8a | Ai xem thống kê? | Chính người đó + người có `tasks.quality.read` | W7 |
| Q8b | Thống kê có xuất PDF không? | Có, qua Reports | W7 |
| Q9 | "Nhân viên" gồm ai, ánh xạ thế nào (Jira Cloud ẩn email)? | Mọi assignee/tác giả PR; khoá `accountId` Jira và login GitHub; ghép tay ở Admin khi thiếu email | W1, W7 |
| Q11 | Story point ở trường tuỳ biến nào? | Admin chọn id trường khi tạo kết nối | W2 |
| Q12 | Cho tạo task không gắn dự án Jira? | Có (`items.project_id` cho phép null) | W1 |
| Q13 | Thống kê giữ bao lâu, ai xoá? | 24 tháng; `tasks.admin` | W7 |
| Q14 | Vai trò `member` có `tasks.write` mặc định? | Có | W1 |
| Q15 | Ai tạo và cài **GitHub App** vào org/repo nào? Một App cho cả instance hay mỗi workspace một App? | Một App cho instance, mỗi workspace chọn installation + repo | W5 |
| Q16a | Merge từ site nhân danh người bấm (phải nối GitHub một lần) hay nhân danh App? | Người bấm | W5 |
| Q16b | Ai được bấm merge (quyền `tasks.merge`)? | Chỉ owner | W1, W5 |
| Q17 | Review làm trên site có đăng ngược lên PR GitHub (thành review/comment) không? | Có, tuỳ chọn mỗi lần gửi, mặc định tắt | W5 |
| Q18 | Site lịch sử: chỉ thành viên workspace xem, hay release đã publish có link công khai? | Chỉ thành viên; công khai để sau | W6 |
| Q19a | Phiên bản release đặt thế nào (tự gõ hay semver theo tag Git)? | Tự gõ, gợi ý semver kế tiếp | W6 |
| Q19b | Publish có tạo luôn GitHub Release + tag không? | Không | W6 |
| Q20 | Xoá task ở Copilot hoặc xoá issue ở Jira thì bên kia làm gì? | Không xoá chéo: bên kia đánh dấu `deleted_remote`, người dùng tự xử lý | W1, W3 |
| Q21 | Ai đăng ký webhook trong Jira và trong GitHub App (cần quyền admin Jira/org)? | Bạn đăng ký theo hướng dẫn Admin hiển thị (URL + secret) | W3, W5 |
| Q22 | Ai là chủ của từng project (lõi, Jira, GitHub, History, Reports, Quality)? | Bạn điền ở cột chủ trong `40-module/README.md` | W0 |

(Q10 đã chốt: trang `/tasks` riêng, Chat là widget.)

## QUYẾT ĐỊNH ĐÃ CHỐT
(Mục nào ghi `(theo đề xuất Qn)` là phương án đề xuất; D23 nói cách thay khi người dùng chọn khác. Mọi mục còn lại không phụ thuộc câu hỏi.)
- D1 Ghi quyết định **C-57** vào `cookbook/00-tong-quan/03-quyet-dinh.md` ở Wave 0, trạng thái `Hiệu lực`, nội dung câu trả lời Q gộp vào cùng dòng khi có.
- D2 Lõi là module `Copilot.Modules.Tasks`, key `tasks`, lớp `Products`, schema `tasks`, `uses: ["identity","files"]`.
- D3 Năm feature là năm project: `Copilot.Modules.Tasks.Jira` (`tasks-jira`, schema `tasks_jira`), `.GitHub` (`tasks-github`, `tasks_github`), `.History` (`tasks-history`, `tasks_history`), `.Reports` (`tasks-reports`, `tasks_reports`), `.Quality` (`tasks-quality`, `tasks_quality`); mỗi project `uses: ["tasks"]` (+ `files` cho Reports), chỉ tham chiếu project lõi và Framework/Harness.Abstractions, không tham chiếu nhau.
- D4 Extension point trong project lõi, thư mục `Extensibility/`: `ITaskSyncTarget`, `ITaskExporter`, `ITaskMetricProvider`, `ITaskTimelineSink`, `ITaskPrSource` (Quality đọc PR/review qua đây, GitHub cài). Feature đăng ký bằng DI trong `Register` của module feature; thiếu sink/source thì lõi dùng bản rỗng.
- D5 Chính sách theo workspace: bảng `tasks.feature_policies (workspace_id, feature, enabled, settings jsonb, updated_by, updated_at)`, PK `(workspace_id, feature)`, mặc định tắt. Mỗi handler của feature chỉ thêm đúng một dòng `await policies.RequireEnabledAsync(ws, FeatureKey, ct)`; sửa ở Admin → trang **Task** (quyền `tasks.admin`), không phát hành lại.
- D6 Quyền mới: `tasks.read`, `tasks.write`, `tasks.admin`, `tasks.merge`, `tasks.quality.read`. Migration `db/iam/<ts>_tasks_permissions.sql` cấp: owner `*` (sẵn); admin `tasks.read/write/admin/quality.read`; developer, member `tasks.read`, `tasks.write`. `tasks.merge` chỉ owner (qua `*`). Cấp `tasks.write` cho member và `tasks.merge` chỉ owner là (theo đề xuất Q14, Q16b). Thêm 5 chuỗi vào `Permissions.Catalog`.
- D7 Proto: `proto/copilot/v1/tasks.proto`, `tasks_jira.proto`, `tasks_github.proto`, `tasks_history.proto`, `tasks_reports.proto`, `tasks_quality.proto`; mỗi file một service; id `string` UUID.
- D8 Mọi bảng có `workspace_id`; mọi câu SQL lọc theo nó (CodeGate `CPSQL010`).
- D9 Gọi Jira và GitHub bằng `HttpClient` + `System.Text.Json` source-gen (mỗi feature một `JsonSerializerContext`); không dùng SDK bên thứ ba (Octokit, Atlassian) vì chưa kiểm AOT. JWT GitHub App ký RS256 bằng `System.Security.Cryptography.RSA` (AOT sạch).
- D10 Worker nền theo mẫu C-55: hàng đợi Postgres `FOR UPDATE SKIP LOCKED`, lease, giữ 50 lần chạy. Không thêm broker (C-11).
- D11 Bí mật (token Jira, private key + webhook secret GitHub App, token người dùng GitHub) niêm phong bằng `SecretBox`, không trả về client, không ghi log.
- D12 PDF không sinh trong tiến trình AOT; HTML do `TemplateRenderer`, PDF do sandbox (theo đề xuất Q6; nếu bác thì W4 đổi sang spike QuestPDF).
- D13 Web: app mới `web/apps/tasks`, basepath `/tasks`, dùng `@copilot/ui` + `@copilot/client`. **Chat là widget** `ChatWidget.tsx` trong app tasks, gọi `api.chat.stream` với `thread_id` của task và `context_json = {"task": {"id","key","title"}}`; không sửa app Chat. Admin thêm trang `Tasks.tsx`. Chuỗi UI tiếng Việt trong `t()` + bản EN.
- D14 Lệnh kiểm slnx nằm trong "Kiểm chung". Thêm cổng slnx vào CodeGate là việc ngoài plan (BACKLOG).
- D15 Chống vòng lặp đồng bộ: mọi thay đổi item đi qua `ItemWriter.ApplyAsync(change, source)` (`source` ∈ `copilot`, `jira`, `github`); sau khi ghi `item_events`, lõi gọi `ITaskSyncTarget.EnqueueAsync` và `ITaskTimelineSink.AppendAsync` **trong cùng transaction** (chỉ ghi bảng, không gọi mạng). `JiraSyncTarget` bỏ qua `source = jira`.
- D16 Kịch bản `(stack)` do **phiên chính** chạy, không do sub-agent: một lượt sau W1 và một lượt gom W2–W7. Sub-agent chỉ chạy build, CodeGate, buf, slnx. Dựng: `deploy/local/init.sh && docker compose -f compose.local.yaml up -d`; tắt: `docker compose -f compose.local.yaml down`.
- D17 DOCX mẫu cho kịch bản commit sẵn ở `tools/Copilot.Scenarios/Fixtures/task-template.docx` (3 tiêu đề, 1 bảng, header/footer), do `devops:devops` của W4 tạo một lần bằng python-docx ngoài repo.
- D18 Prompt W7 (Quality) do phiên chính viết lại từ câu trả lời Q7, Q8, Q9, Q13 trước khi giao; sub-agent không tự chọn chỉ số.
- D19 Merge luôn gửi `sha` head đã hiển thị và cách merge người dùng chọn; site không merge khi PR `draft`, `mergeable=false`, hoặc cách merge repo không cho phép; mọi lần merge ghi `merges` + mục dòng thời gian. Không có merge tự động.
- D20 Tool MCP/Chat mới: `pr_list`, `pr_get`, `pr_review_submit` (GitHub), `history_search`, `history_get`, `history_note_add`, `release_draft` (History), `template_section_get/update`, `template_preview`, `tasks_export_pdf` (Reports). Tool ghi dữ liệu có `side_effect` ⇒ governance mặc định `require_approval` (C-13). `pr_get` cắt diff ở 200 KB.
- D21 Review nguồn `site` ghi tên client MCP (`clientInfo.name` của phiên MCP, ví dụ `claude-code`, `codex`) và người sở hữu API key; review nguồn `github` ghi login GitHub.
- D22 Release `published` là bất biến; sửa sau publish tạo bản `published` mới cùng phiên bản với số sửa đổi tăng dần, trang hiện bản mới nhất và lịch sử sửa.
- D27 **Câu trả lời của người dùng (2026-12-03): theo đề xuất cho mọi câu Q1–Q22**, đúng cột "Đề xuất" của bảng Câu hỏi mở. Vì vậy mọi mục `(theo đề xuất Qn)` có hiệu lực và không prompt nào cần viết lại, trừ W7: phiên chính viết lại prompt từ bộ chỉ số Q7 (task hoàn thành, cycle time trung vị, tỉ lệ đúng hạn, tỉ lệ mở lại, số vòng `changes requested`; không điểm tổng; theo tháng). Riêng Q22: cột chủ để trống cho người dùng điền.
- D23 **Trước khi giao một wave**, phiên chính (người lập plan) đối chiếu câu trả lời Q của wave đó: khác đề xuất thì sửa mục D `(theo đề xuất Qn)` và viết lại prompt wave cho khớp (như D18), rồi gộp câu trả lời vào dòng C-57 trong cùng commit. Sub-agent không tự đổi phương án.
- D24 Lõi `tasks` cũng có khoá chính sách `tasks` (mặc định tắt, trang Task ẩn khi tắt). Kịch bản bật bằng `SetPolicy` với tài khoản admin seed trước khi kiểm; feature tắt thì handler ném `ForbiddenException` reason `TASKS_FEATURE_DISABLED`.
- D25 **Wave xong** khi kiểm chung PASS ⇒ commit ngay. Dòng `(stack)` không chặn commit: phiên chính chạy gom (D16) rồi giao sửa ở commit sau. Kịch bản chéo feature (merge ⇒ dòng thời gian; release gom PR merged) chỉ nằm ở W6 và chạy trong lượt gom sau khi W5 đã commit.
- D26 Sub-agent nhận: mục "Luật chung", "Kiểm chung", mục QUYẾT ĐỊNH ĐÃ CHỐT và prompt của wave mình. Tài liệu mẫu cần mở: worker lịch + lease `src/Modules/Copilot.Modules.Knowledge/Connectors/ConnectorWorker.cs`, `ConnectorSchedule.cs`, `ConnectorClaim.cs` (chỉ đọc); device flow GitHub `src/Modules/Copilot.Modules.Providers/Connectors/StartGitHubLogin.cs`, `GitHubLoginPolled.cs`; phục vụ SPA `src/Hosts/Copilot.Server/Http/SpaHosting.cs`; sandbox local nằm trong `deploy/local/compose.yaml`.

- D28 **Điều chỉnh của người dùng (2026-12-03, sau PR #27):** người dùng nhập issue từ Jira và chủ động kéo trạng thái Jira về ngay ở `/tasks/`; chỉ `tasks.admin` được nhập và kéo.
- D29 **Trạng thái board tách khỏi trạng thái Jira.** `status`/`status_category` của task là trạng thái board, không bao giờ bị Jira ghi đè. Trạng thái Jira (tên, category, mốc giờ) lưu riêng trên link Jira, chỉ đọc, cập nhật khi kéo hoặc khi webhook tới. Đẩy trạng thái sang Jira chỉ khi người dùng (`tasks.write`) bấm và chọn transition; không tự đẩy. Tiêu đề, mô tả, bình luận, worklog vẫn đồng bộ như D-cũ.
- D30 **Sprint chỉ tạo ở site** (không nhập sprint Jira). Sprint thuộc dự án hoặc workspace: tên, ngày bắt đầu/kết thúc, trạng thái `planned|active|closed`. Board `/tasks/` chia theo sprint (chọn sprint, mặc định sprint đang chạy, cộng nhóm "Backlog" cho task chưa gán); task gán vào tối đa một sprint.
- D31 **Mỗi task hiện đủ:** danh sách PR, thông tin thực hiện (worklog, bình luận, người làm, lịch sử) và **release chứa task** (phiên bản, trạng thái, ngày publish, link).
- D32 **Mọi key cấu hình ở admin, không qua biến môi trường.** GitHub: mỗi workspace chọn một trong hai chế độ — token (`ghp_`/`github_pat_`, fine-grained) hoặc GitHub App (App ID, Client ID, private key, client secret); webhook secret dùng cho cả hai. Jira: base URL, email, API token ở admin như cũ. Bí mật lưu bằng `SecretBox`, chỉ ghi. Bỏ `TasksGitHub__AppId/ClientId` khỏi env và compose.
- D33 Chế độ token: merge và review đăng lên GitHub chạy dưới tên chủ token; không có device flow. Chế độ App giữ device flow để merge nhân danh người dùng.
- D34 **Cấu hình task nằm trong `/tasks/`, không ở Admin Dashboard** (người dùng chốt 2026-12-03, "Cả hai"). Trang "Cài đặt" của `/tasks/` (chỉ `tasks.admin`): kết nối Jira, chính sách xung đột, chế độ GitHub (token hoặc App) + webhook secret, gắn repo. Admin Dashboard bỏ các khối này, chỉ còn bật/tắt tính năng (luật 9: chính sách ở dashboard quản trị) và mục GitHub App cấp máy chủ (quản trị viên hệ thống), kèm link "Cấu hình ở trang Task". Thay một phần D32 ("mọi key ở admin").
- D35 **Ứng dụng Chat có lối vào Task:** mục "Task" trong sidebar Chat (khi workspace bật `tasks`) mở `/tasks/`; người dùng cuối làm việc ở `/tasks/`.
- D36 **Landing thiết kế lại toàn bộ** quanh hai sản phẩm Chat và Task; hero và nav có hai nút "Open chat" (`/chat/`) và "Open task" (`/tasks/`); mỗi sản phẩm một phần riêng có nút mở. Giữ song ngữ VI/EN, mobile.
- D37 **Task bật sẵn, không qua Admin** (người dùng chốt 2026-12-03, sau khi `/tasks/` báo "chưa bật" trên workspace mới). Không có dòng policy = **bật** cho `tasks` và mọi tính năng con; chỉ dòng `enabled = false` mới tắt. Bật/tắt từng tính năng nằm ở `/tasks/settings` (`tasks.admin`). Admin Dashboard → Task chỉ còn GitHub App của máy chủ. Thay D5/D24 (mặc định tắt) và phần "bật/tắt ở Admin" của D34; ngoại lệ có chủ đích của luật 9.

## Luật xử lý mơ hồ
Gặp chỗ plan không nói: chọn theo **an toàn hơn > tiện hơn**, **đo được > suy diễn**, **ít bề mặt công khai > nhiều**; làm tiếp; ghi một dòng `DEVIATION: <wave> <việc> <lựa chọn> <lý do>` vào RUN-LOG. Không bao giờ dừng để hỏi.
Ngoại lệ duy nhất: wave ghi `chờ Qn` không được bắt đầu khi Qn chưa có câu trả lời trong D-list.

## Đã biết, cố ý, KHÔNG phải bug
- Server gọi sandbox bằng HTTP nội bộ (như `SandboxClient`, C-28): sandbox là hạ tầng cô lập, không phải server nghiệp vụ.
- Server gọi Jira, GitHub bằng HTTPS: dịch vụ bên thứ ba, được phép.
- Không có broker; outbox/hàng đợi là Postgres (C-11).
- Chưa có OAuth 3LO Jira, Jira DC, GitLab/Bitbucket (người dùng chốt chỉ GitHub).
- Không làm ingestion/triage sự cố của H12.
- Site không tự chạy agent review; review do agent ngoài gọi MCP hoặc lấy từ GitHub.
- Dòng thời gian không nạp vào Knowledge trong plan này (không chạm module Knowledge).
- Quality chưa có chỉ số nào cho tới khi Q7 trả lời; W7 không chạy.
- Không viết unit test; kiểm bằng build, cổng, kịch bản với Jira/GitHub giả.

## Ownership (file độc quyền theo wave)
| Wave | File/thư mục độc quyền |
|---|---|
| W0 | `cookbook/00-tong-quan/03-quyet-dinh.md` (một dòng C-57), `cookbook/40-module/README.md` |
| W1 | `src/Modules/Copilot.Modules.Tasks/**`, `db/tasks/**`, `db/iam/<ts>_tasks_permissions.sql`, `src/Modules/Copilot.Modules.Identity/Access/Permissions.cs`, `proto/copilot/v1/tasks.proto`, `src/Channels/Copilot.Channels.Connect/TasksGrpcService.cs`, `tools/Copilot.Scenarios/TasksScenarios.cs` |
| W2, W3 | `src/Modules/Copilot.Modules.Tasks.Jira/**`, `db/tasks_jira/**`, `proto/copilot/v1/tasks_jira.proto`, `src/Channels/Copilot.Channels.Connect/TasksJiraGrpcService.cs`, `tools/Copilot.Scenarios/TasksScenarios.Jira*.cs`, `tools/Copilot.Scenarios/FakeJira.cs`; W3 thêm `src/Hosts/Copilot.Server/Http/JiraWebhookEndpoints.cs` |
| W4 | `src/Modules/Copilot.Modules.Tasks.Reports/**`, `db/tasks_reports/**`, `proto/copilot/v1/tasks_reports.proto`, `src/Channels/Copilot.Channels.Connect/TasksReportsGrpcService.cs`, `deploy/infra/sandbox/**`, `tools/Copilot.Scenarios/TasksScenarios.Reports.cs`, `tools/Copilot.Scenarios/Fixtures/task-template.docx` |
| W5 | `src/Modules/Copilot.Modules.Tasks.GitHub/**`, `db/tasks_github/**`, `proto/copilot/v1/tasks_github.proto`, `src/Channels/Copilot.Channels.Connect/TasksGitHubGrpcService.cs`, `src/Hosts/Copilot.Server/Http/GitHubWebhookEndpoints.cs`, `tools/Copilot.Scenarios/TasksScenarios.GitHub*.cs`, `tools/Copilot.Scenarios/FakeGitHub.cs` |
| W6 | `src/Modules/Copilot.Modules.Tasks.History/**`, `db/tasks_history/**`, `proto/copilot/v1/tasks_history.proto`, `src/Channels/Copilot.Channels.Connect/TasksHistoryGrpcService.cs`, `tools/Copilot.Scenarios/TasksScenarios.History*.cs` |
| W7 | `src/Modules/Copilot.Modules.Tasks.Quality/**`, `db/tasks_quality/**`, `proto/copilot/v1/tasks_quality.proto`, `src/Channels/Copilot.Channels.Connect/TasksQualityGrpcService.cs`, `tools/Copilot.Scenarios/TasksScenarios.Quality.cs` |
| W8 | `web/apps/tasks/**`, `web/apps/admin-dashboard/src/pages/Tasks.tsx`, `web/apps/admin-dashboard/src/router.tsx`, `web/apps/admin-dashboard/src/Shell.tsx` (mục menu), `web/packages/ui/src/locales/en.ts`, `web/packages/client/src/gen/**` (sinh bởi `npm run gen`), `web/package.json`, `src/Hosts/Copilot.Server/Http/SpaHosting.cs` (thêm `/tasks`), bước build web trong `deploy/node/` và `deploy/ci/pipeline.sh` |
| W9 | `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/30-ui/04-trang-task.md`, `cookbook/README.md`, file plan này |

**File chung** (mỗi wave chỉ thêm dòng của mình; wave song song thì phiên chính gộp tuần tự khi commit): `modules.json`, `Copilot.slnx`, file đăng ký gRPC service của Server/Channels, file đăng ký endpoint HTTP của Server (W3, W5 thêm webhook).

## Bảng phụ thuộc
| Wave | Cần | Song song với | Chờ câu hỏi |
|---|---|---|---|
| W0 ghi quyết định | — | — | Q22 (cột chủ để trống nếu chưa có) |
| W1 lõi | W0 | — | Q9, Q12, Q14, Q16b, Q20 |
| W2 Jira nhập | W1 | W4, W5, W6 | Q1, Q2, Q11 |
| W3 Jira hai chiều | W2 | W4, W5, W6 | Q3a–b, Q4a–c, Q20, Q21 |
| W4 template + PDF | W1 | W2, W3, W5, W6 | Q5, Q6 |
| W5 GitHub PR, review, merge | W1 | W2, W3, W4, W6 (kịch bản chéo ở W6, D25) | Q3a–b, Q15, Q16a–b, Q17, Q21 |
| W6 lịch sử + release | W1 | W2, W3, W4, W5 | Q18, Q19 |
| W7 chất lượng | W3 (lịch sử task từ Jira) và W5 (PR, review); không cần W6 | — | Q7, Q8a–b, Q9, Q13 |
| W8 web + widget Chat | proto của W1–W7 đã commit (feature chưa có thì tab ẩn) | — | — |
| W9 tài liệu + kịch bản toàn bộ | mọi wave | — | — |

## Luật chung cho mọi prompt sub-agent
Đọc `CLAUDE.md` và `cookbook/00-tong-quan/04-them-tinh-nang.md`. Mã tiếng Anh, không comment, mỗi type một file, hàm ≤ 40 dòng. SQL chỉ trong `.sql` có header `-- copilot:query`; migration chỉ thêm. Command/Query nào cũng có `[Access]` hoặc `[RequiresPermission]`. Handler của feature có dòng `RequireEnabledAsync` (D5). Không chạm file ngoài Ownership của wave; không chạm `Copilot.Modules.Knowledge*`. Project mới: thêm vào `Copilot.slnx` và `modules.json`. Xong thì chạy checklist, dán output vào RUN-LOG.
Kiểm chung (mọi wave có mã):
```bash
dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly 2>&1 | tail -1          # PASS: "0 Error(s)"
dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . | tail -1  # PASS: "0 enforced violations"
(cd proto && buf lint) && echo OK                                                 # PASS: OK
for p in $(git ls-files '*.csproj' | grep -v '^tools/prototypes/'); do grep -q "Path=\"$p\"" Copilot.slnx || echo "MISSING $p"; done   # PASS: không in gì
```

## Wave 0 — ghi quyết định
### Prompt sub-agent (vai `docs:docs-writer`)
1. Thêm dòng **C-57** cuối bảng `cookbook/00-tong-quan/03-quyet-dinh.md`: ngày 2026-12-03, nội dung D2–D22 rút gọn, lý do "người dùng yêu cầu quản lý task + Jira + GitHub PR/review/merge + lịch sử/release + PDF + chất lượng", trạng thái `Hiệu lực`; để chỗ cho câu trả lời Q (D23 gộp sau).
2. Thêm 6 dòng module vào `cookbook/40-module/README.md` (Tasks, Tasks.Jira, Tasks.GitHub, Tasks.History, Tasks.Reports, Tasks.Quality), cột phase "P1+", cột chủ theo Q22 (trống nếu chưa có).
3. Chạy build + CodeGate xác nhận cây gốc xanh.
### Checklist
```bash
grep -c "^| C-57 |" cookbook/00-tong-quan/03-quyet-dinh.md   # PASS: 1
grep -c "Tasks" cookbook/40-module/README.md                 # PASS: ≥ 6
```

## Wave 1 — lõi `tasks` (chờ Q9, Q12, Q14, Q16b, Q20)
### Prompt sub-agent (vai `dev:dev`)
1. Tạo `src/Modules/Copilot.Modules.Tasks` theo mẫu csproj của Evals (bỏ tham chiếu Runs, thêm Files); `TasksModule.cs` với `[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.TasksModule), "tasks", ModuleLayer.Products)]` (D2).
2. Migration `db/tasks/<yyyyMMddHHmm>_tasks.sql`: schema `tasks`; `projects`; `items` (id, workspace_id, project_id, key, title, description, status, assignee_person_id, reporter_person_id, priority, due_at, estimate_seconds, story_points, created_at, updated_at, version int); `item_events` (item_id, workspace_id, field, old jsonb, new jsonb, source check in ('copilot','jira','github'), actor_person_id, at); `labels text[]` trong `items`, `project_id` null được (Q12), cột `deleted_remote_at` (Q20); `item_comments` (item_id, workspace_id, author_person_id, body, source, external_id, at); `item_worklogs` (item_id, workspace_id, person_id, seconds, started_at, source, external_id); `people` (workspace_id, user_id null, display_name, email null, jira_account_id null, github_login null); `feature_policies` (D5). Bảng bình luận/worklog có sẵn dù Q4b chưa chốt (rỗng nếu không đồng bộ). Index theo `(workspace_id, …)`.
3. Migration `db/iam/<ts>_tasks_permissions.sql` + 5 chuỗi trong `Permissions.Catalog` (D6).
4. `Extensibility/` năm interface (D4) + bản rỗng; `Policies/TaskPolicies.cs` (`RequireEnabledAsync`, `GetAsync`, `SetAsync`).
5. `Items/ItemWriter.cs` (D15). CQRS: `ListProjects`, `ListItems` (lọc dự án, trạng thái, người, keyset), `GetItem`, `CreateItem`, `UpdateItem` (gọi `ItemWriter.ApplyAsync(…, "copilot")`), `ListItemEvents`, `ListPeople`, `LinkPerson` (`tasks.admin`), `ListPolicies`, `SetPolicy` (`tasks.admin`).
6. `proto/copilot/v1/tasks.proto` + `TasksGrpcService.cs` (chỉ đổi kiểu).
7. Kịch bản `TasksScenarios.cs`: member tạo/sửa/đọc task; người ngoài workspace bị từ chối; member gọi `SetPolicy` bị từ chối.
### Checklist
```bash
test -f src/Modules/Copilot.Modules.Tasks/TasksModule.cs && echo OK          # PASS: OK
grep -c '"tasks":' modules.json                                               # PASS: 1
grep -c 'tasks\.merge' src/Modules/Copilot.Modules.Identity/Access/Permissions.cs   # PASS: 1
```
`(stack)` `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts` → mọi kịch bản `Tasks*` đạt.

## Wave 2 — Jira nhập một chiều (chờ Q1, Q2, Q11)
### Prompt sub-agent (vai `dev:dev`)
1. Project `src/Modules/Copilot.Modules.Tasks.Jira` (D3, D9).
2. Migration `db/tasks_jira/<ts>_jira.sql`: `connections` (workspace_id, name, base_url, kind, auth_kind, secret bytea niêm phong, jql, story_point_field, cron, timezone, lease), `links` (workspace_id, connection_id, jira_id, jira_key, item_id, jira_updated, base jsonb), `sync_runs` (giữ 50).
3. `JiraClient` (phân trang `nextPageToken` của `/rest/api/3/search/jql`, lùi khi 429), `JiraFieldMap` (Jira → item, ADF → Markdown), `JiraImporter` (ghi qua `ItemWriter` với `source = jira`), `JiraWorker` (lease, cron).
4. CQRS: `SaveConnection`, `TestConnection`, `ListConnections`, `RunImport`, `ListSyncRuns`.
5. `FakeJira.cs` trên `FakeHttpServer`: search, issue, changelog, transitions. Kịch bản: nhập 3 issue; nhập lại không nhân đôi; chính sách tắt ⇒ từ chối; secret không lộ qua `ListConnections`.
### Checklist
```bash
grep -rn "Newtonsoft\|Atlassian" src/Modules/Copilot.Modules.Tasks.Jira --include=*.csproj   # PASS: không in gì
```
`(stack)` kịch bản `TasksScenarios.Jira*` đạt.

## Wave 3 — Jira hai chiều (chờ Q3a–b, Q4a–c, Q20, Q21)
### Prompt sub-agent (vai `dev:dev`)
1. Migration `db/tasks_jira/<ts>_outbox.sql`: `outbox` (workspace_id, item_id, fields jsonb, attempts, next_at), cột `conflict jsonb` trong `links`; chính sách xung đột trong `feature_policies.settings.conflict`.
2. `JiraSyncTarget : ITaskSyncTarget` ghi outbox, bỏ qua `source = jira`; `JiraPusher` gửi tuần tự từng item, trạng thái qua transition, ghi `jira_updated` + `base` mới.
3. `JiraMerge` gộp ba bên theo trường; `manual` ⇒ ghi `conflict`, không ghi đè.
4. `JiraWebhookEndpoints.cs`: `POST /hooks/jira/{connectionId}`, kiểm HMAC, chỉ xếp việc, trả 202. Polling đối soát dùng lại `JiraWorker`.
5. CQRS: `ListConflicts`, `ResolveConflict` (`tasks.write`).
6. Kịch bản: sửa ở Copilot ⇒ FakeJira nhận; sửa ở Jira ⇒ Copilot nhận; cùng trường hai bên ⇒ xung đột theo từng chính sách; webhook sai chữ ký ⇒ 401; thay đổi do ta đẩy quay về ⇒ không tạo vòng.
### Checklist
`(stack)` kịch bản `TasksScenarios.JiraSync*` đạt.

## Wave 4 — template, section, PDF (chờ Q5, Q6)
### Prompt sub-agent (vai `dev:dev`, phần sandbox vai `devops:devops`)
1. Sandbox: thêm `weasyprint`, `mammoth` (ghim phiên bản) và font có tiếng Việt; `POST /ops/template_split`, `POST /ops/pdf_render`; chặn URL fetcher (không ra mạng khi render).
2. Project `src/Modules/Copilot.Modules.Tasks.Reports` + migration `db/tasks_reports/<ts>_reports.sql` (`templates`, `template_sections` phiên bản bất biến, `exports`).
3. CQRS: `UploadTemplate`, `ListSections`, `UpdateSection` (phiên bản mới), `PreviewSection`, `ExportPdf` (`ITaskExporter`: ghép section, `TemplateRenderer`, sandbox, `FileStore`, mục dòng thời gian qua `ITaskTimelineSink`).
4. Tool `template_section_get`, `template_section_update`, `template_preview`, `tasks_export_pdf` (D20).
5. Kịch bản: DOCX mẫu (D17) ⇒ ≥ 3 section; sửa một section ⇒ phiên bản 2; xuất PDF ⇒ `application/pdf`; chính sách tắt ⇒ từ chối.
### Checklist
```bash
grep -E "^weasyprint==|^mammoth==" deploy/infra/sandbox/requirements.txt | wc -l   # PASS: 2
```
`(stack)` kịch bản `TasksScenarios.Reports*` đạt.

## Wave 5 — GitHub: PR, review, merge (chờ Q3a–b, Q15, Q16a–b, Q17, Q21)
### Prompt sub-agent (vai `dev:dev`)
1. Project `src/Modules/Copilot.Modules.Tasks.GitHub` (D3, D9). Cấu hình `TasksGitHub:AppId`, `ClientId`; private key và webhook secret lưu niêm phong trong DB (D11), nhập ở Admin.
2. Migration `db/tasks_github/<ts>_github.sql`: `app_settings` (một dòng instance), `installations` (workspace_id, installation_id), `repos` (workspace_id, owner, name, allowed_methods), `pull_requests`, `item_prs`, `reviews`, `merges`, `user_tokens` (user_id, token niêm phong, hết hạn), `sync_runs`.
3. `GitHubAppAuth` (JWT RS256 → installation token, cache tới hạn), `GitHubClient` (PR, files, reviews, check-runs, merge), `PrLinker` (key task trong tiêu đề/nhánh/mô tả), `GitHubWorker` (polling đối soát 5 phút, lease), `GitHubPrSource : ITaskPrSource`.
4. `GitHubWebhookEndpoints.cs`: `POST /hooks/github`, kiểm `X-Hub-Signature-256`, chỉ xếp việc, trả 202.
5. CQRS: `ListRepos`, `SaveRepo`, `ListTaskPrs`, `LinkPr`, `UnlinkPr`, `ListReviews`, `SubmitReview` (nguồn `site`, D21; tuỳ chọn đăng lên GitHub theo Q17), `StartGitHubUserLogin`/`PollGitHubUserLogin` (device flow như C-36), `MergePr` (`tasks.merge`, D19, token người bấm theo Q16).
6. Tool `pr_list`, `pr_get`, `pr_review_submit` (D20).
7. `FakeGitHub.cs`: installation token, PR, files, reviews, check-runs, merge (405 khi `sha` lệch). Kịch bản: PR có key task ⇒ tự gắn; review qua tool ⇒ lưu `site` + tên client; webhook review ⇒ lưu `github`; merge squash ⇒ ghi `merges`; `sha` lệch ⇒ lỗi rõ; người thiếu `tasks.merge` ⇒ từ chối; webhook sai chữ ký ⇒ 401.
### Checklist
```bash
grep -rn "Octokit" src/Modules/Copilot.Modules.Tasks.GitHub --include=*.csproj   # PASS: không in gì
```
`(stack)` kịch bản `TasksScenarios.GitHub*` đạt.

## Wave 6 — site lịch sử + release (chờ Q18, Q19)
### Prompt sub-agent (vai `dev:dev`)
1. Project `src/Modules/Copilot.Modules.Tasks.History` (D3); `HistorySink : ITaskTimelineSink`.
2. Migration `db/tasks_history/<ts>_history.sql`: `entries` (workspace_id, project_id, item_id null, kind, ref jsonb, body Markdown, author_person_id, at, editable bool, `search tsvector` GENERATED, index GIN), `entry_revisions`, `releases` (workspace_id, project_id, version, revision, status, title, body, pr_refs jsonb, manual_notes, published_by, published_at).
3. CQRS: `ListTimeline` (theo dự án/task, keyset), `AddEntry`/`EditEntry` (chỉ `plan|decision|note`), `SearchHistory`, `CollectRelease` (gom PR merged qua `ITaskPrSource`, task, quyết định trong khoảng), `SaveReleaseDraft`, `PublishRelease` (D22), `ListReleases`, `GetRelease`.
4. Tool `history_search`, `history_get`, `history_note_add`, `release_draft` (gom dữ liệu, gọi chuyên gia `auto` soạn Markdown, lưu nháp; không publish) (D20).
5. Kịch bản (chạy trong lượt gom sau W5, D25): task + PR merged trên FakeGitHub ⇒ dòng thời gian có mục `pr`, `merge`; ghi quyết định ⇒ tìm thấy bằng `SearchHistory`; `CollectRelease` có PR đã merge; publish ⇒ bất biến, sửa ⇒ revision 2; chính sách tắt ⇒ từ chối.
### Checklist
`(stack)` kịch bản `TasksScenarios.History*` đạt.

## Wave 7 — chất lượng nhân viên (chờ Q7, Q8a–b, Q9, Q13)
### Prompt sub-agent (vai `dev:dev`)
Phiên chính viết lại prompt này từ câu trả lời trước khi giao (D18): mỗi chỉ số được chọn là một `ITaskMetricProvider` (một file), công thức ghi trong `cookbook/20-kien-truc/13-quan-ly-task.md`, tính từ `items` + `item_events` + `ITaskPrSource`, lưu `tasks_quality.snapshots`, đọc bằng `tasks.quality.read` theo Q8, xoá theo Q13. Kịch bản với dữ liệu cố định ra đúng số tính tay.
### Checklist
`(stack)` kịch bản `TasksScenarios.Quality*` đạt.

## Wave 8 — web + widget Chat
### Prompt sub-agent (vai `dev:dev`)
1. `web/apps/tasks` (basepath `/tasks`), menu trái: **Task** (danh sách, lọc, nhóm theo trạng thái; chi tiết: trường, lịch sử, xung đột, PR gắn kèm), **PR** (thẻ PR: check, review theo nguồn github/site kèm tên agent, nút **Đồng ý merge** với chọn cách merge, hộp xác nhận ghi rõ repo, số PR, cách merge), **Lịch sử** (dòng thời gian, thêm quyết định/ghi chú, tìm), **Release** (gom, nháp, nhờ Copilot soạn, sửa, publish, trang release), **Template** (section, xem trước, sửa), **Thống kê**. Tab của feature tắt thì ẩn.
2. `ChatWidget.tsx` bên phải, thu gọn được (D13): một thread mỗi task (lưu id thread vào `localStorage` theo task, mất thì tạo mới), stream Markdown, thẻ duyệt tool như Chat.
3. Admin `pages/Tasks.tsx` + mục menu: bật/tắt từng feature; kết nối Jira; GitHub App (nhập App id, private key, webhook secret; chọn installation, repo); chính sách xung đột; quyền xem thống kê.
4. Server phục vụ `/tasks` như `/chat` (tài sản tĩnh, cùng cookie); thêm app vào bước build web của node và CI.
### Checklist
```bash
(cd web && npm run gen && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && node node_modules/typescript/bin/tsc --noEmit -p apps/tasks && node node_modules/typescript/bin/tsc --noEmit -p apps/admin-dashboard) && echo OK   # PASS: OK
```
`(stack)` mở `http://127.0.0.1:8090/tasks/`, đăng nhập admin seed: thấy task từ FakeJira, PR từ FakeGitHub, widget Chat trả lời câu "tóm tắt task này".

## Wave 9 — tài liệu, chạy toàn bộ
### Prompt sub-agent (vai `docs:docs-writer`)
Viết `cookbook/20-kien-truc/13-quan-ly-task.md` (dữ liệu, đồng bộ, xung đột, GitHub App, merge, dòng thời gian, release, PDF, chỉ số), `cookbook/30-ui/04-trang-task.md` (hướng dẫn dùng, cách cho Claude Code/Codex review qua MCP), thêm hai dòng vào `cookbook/README.md`; bỏ trạng thái "chờ duyệt" của plan.
### Checklist
`(stack)` toàn bộ `copilot-scenarios` đạt. + kiểm chung.

## Wave 10 — điều chỉnh sau PR #27 (D28–D33), song song

| Wave | Phạm vi file | Việc |
|---|---|---|
| W10a sprint + board | lõi `Copilot.Modules.Tasks` (trừ `Journal/`), `db/tasks` (dải 2026120720xx), `tasks.proto` (thêm RPC/field), `web/apps/tasks/src/{TaskList,TasksPage,Board*,Sprint*}.tsx` | Bảng sprint, gán task, RPC CRUD sprint + lọc theo sprint, board theo sprint (cột theo trạng thái board, kéo thả hoặc chọn) |
| W10b Jira | `Copilot.Modules.Tasks.Jira`, `db/tasks_jira` (dải 2026120721xx), `tasks_jira.proto`, `web/apps/tasks/src/{TaskJira*,JiraImport*}.tsx`, `TaskConflicts.tsx`, FakeJira | Ngừng đồng bộ trạng thái; lưu trạng thái Jira trên link; RPC kéo (một task / theo bộ lọc) và nhập (connection + JQL) cho `tasks.admin`; RPC liệt kê transition + đẩy trạng thái cho `tasks.write`; UI ở `/tasks/` |
| W10c GitHub | `Copilot.Modules.Tasks.GitHub`, `db/tasks_github` (dải 2026120722xx), `tasks_github.proto`, `admin-dashboard/src/pages/Tasks.tsx`, `deploy/*/compose.yaml`, runbook §7 | Chế độ token + App, App ID/Client ID vào DB qua admin, bỏ env |
| W10d release trong task | `Copilot.Modules.Tasks.History`, `tasks_history.proto`, `web/apps/tasks/src/TaskReleases.tsx` | RPC release chứa task, khối hiện trong chi tiết task |

`TaskDetail.tsx` và `en.ts`: mỗi wave chỉ THÊM dòng. Kịch bản mỗi wave trong file `TasksScenarios.W10*.cs` riêng.

## Wave 11 — quản lý trong /tasks/, lối vào từ Chat, landing mới (D34–D36), song song

| Wave | Phạm vi file | Việc |
|---|---|---|
| W11a | `web/apps/tasks/src/Settings*.tsx` (mới), route + nav của `web/apps/tasks`, `web/apps/admin-dashboard/src/pages/Tasks*.tsx`, `web/apps/chat/src/Sidebar.tsx`, `web/packages/ui/src/GitHub.tsx`; backend chỉ khi quyền RPC chưa cho `tasks.admin` | D34 + D35. Chuyển khối Jira, xung đột, GitHub workspace, repo từ Admin sang `/tasks/settings`; Admin chỉ còn bật/tắt tính năng + GitHub App máy chủ + link. Chat thêm mục Task. |
| W11b | `web/apps/landing/src/**` | D36. Thiết kế lại landing, nút Open chat / Open task. |

Luật: `en.ts` chỉ thêm dòng; kịch bản (nếu cần) ở `TasksScenarios.W11*.cs`; không đổi RPC đang dùng.

## Review chéo (reviewer ↔ wave)
Wave commit ngay khi kiểm chung PASS; review của wave đó chạy trong lúc wave kế tiếp được làm.

| Wave | Người làm | Reviewer (khác người làm) | Review chạy trong lúc làm |
|---|---|---|---|
| W1 | `dev:dev` | `review:reviewer` + `tester:authz-check` | W2, W4, W5, W6 |
| W2, W3 | `dev:dev` | `review:reviewer` (vòng lặp đồng bộ, rò bí mật) | wave kế |
| W4 | `dev:dev` + `devops:devops` | `review:reviewer` + `dev:aot-auditor` | W5–W7 |
| W5 | `dev:dev` | `review:reviewer` + `tester:authz-check` (merge, webhook, bí mật) | W6–W7 |
| W6 | `dev:dev` | `review:reviewer` | W7 |
| W7 | `dev:dev` | `review:reviewer` + `ba:ba` (đối chiếu công thức với Q7) | W8 |
| W8 | `dev:dev` | `review:reviewer` | W9 |
Review chỉ trả lỗi chặn; nit vào BACKLOG. Một vòng sửa ở commit sau, không hỏi người dùng.

## RUN-LOG
### W0 — 2026-12-03
- `grep -c "^| C-57 |" cookbook/00-tong-quan/03-quyet-dinh.md` → `1`; `grep -c "Tasks" cookbook/40-module/README.md` → `6` (H18–H23, cột `Chủ` mới để trống, Q22).
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- DEVIATION: W0 bảng module chưa có cột chủ → thêm cột `Chủ` ở cuối header (các dòng cũ để trống theo GFM) thay vì sửa mọi dòng; ít thay đổi nhất.

### W1 — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- Checklist W1: `test -f …/TasksModule.cs` → `OK`; `grep -c '"tasks":' modules.json` → `1`; `grep -c 'tasks\.merge' …/Permissions.cs` → `1`.
- Chạy thử ngoài stack (Postgres `copilot/postgres:age` tạm, đã dừng): `copilot-scenarios.dll --pg …` → `PASS tasks_disabled_until_admin_enables_policy`, `PASS tasks_member_creates_updates_reads_with_history`, `PASS tasks_outsider_denied`, `PASS db_migrations_applied`, `PASS role_matrix_editable_by_instance_admin`; tổng 192/210, 18 FAIL do môi trường worktree (không có `../policies`, không có model nhúng) — không thuộc Tasks. Lượt `(stack)` vẫn do phiên chính chạy (D16).
- Migration: `db/tasks/202612031000_tasks.sql`, `db/iam/202612031010_tasks_permissions.sql`.
- Extension point (`src/Modules/Copilot.Modules.Tasks/Extensibility/`), chữ ký cuối:
  - `ITaskSyncTarget.EnqueueAsync(TaskItemChange change, string source, CancellationToken ct) : ValueTask` — nhiều bản (`IEnumerable`), lấy `IWriteSession` scoped qua DI (cùng transaction).
  - `ITaskTimelineSink.AppendAsync(IWriteSession db, Guid workspaceId, Guid? projectId, Guid? itemId, string kind, string refJson, string bodyMarkdown, Guid? actorPersonId, DateTimeOffset at, CancellationToken ct) : ValueTask` — nhiều bản; lõi gửi `kind` `task.created` / `task.updated`, `refJson` = `{"item_id","key","version","fields":[…]}`.
  - `ITaskPrSource.ListMergedAsync(Guid workspaceId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)` và `ListForItemAsync(Guid workspaceId, Guid itemId, CancellationToken ct)` → `ValueTask<IReadOnlyList<TaskPullRequest>>`; `TaskPullRequest(string Repo, int Number, string Title, string Url, string AuthorLogin, DateTimeOffset? MergedAt, int ReviewRounds, int ChangesRequestedRounds)`. Một bản; mặc định `EmptyTaskPrSource` (`TryAddScoped`), feature đăng ký `AddScoped<ITaskPrSource, …>` là thắng.
  - `ITaskExporter.ExportAsync(TaskExportRequest request, CancellationToken ct) : ValueTask<TaskExportResult>`; `TaskExportRequest(Guid WorkspaceId, IReadOnlyList<Guid> ItemIds, Guid? TemplateId, string Format)`, `TaskExportResult(Guid FileId, string FileName, string ContentType)`; mặc định `EmptyTaskExporter` ném `PreconditionException` `TASKS_EXPORT_UNAVAILABLE`.
  - `ITaskMetricProvider.ComputeAsync(Guid workspaceId, Guid? personId, DateOnly month, CancellationToken ct) : ValueTask<IReadOnlyList<TaskMetricValue>>`; `TaskMetricValue(string Metric, Guid PersonId, DateOnly Month, decimal Value, string Unit)`; nhiều bản.
  - `TaskItemChange(Guid WorkspaceId, Guid ItemId, Guid? ProjectId, string Key, string Title, int Version, bool Created, IReadOnlyList<TaskFieldChange> Fields, Guid? ActorPersonId, DateTimeOffset At)`; `TaskFieldChange(string Field, string? OldJson, string? NewJson)`. Hằng: `TaskSources.{Copilot,Jira,GitHub}`, `TaskFeatures.{Core,Jira,GitHub,History,Reports,Quality}` (= key module).
  - `ItemWriter.CreateAsync(TaskItemDraft draft, string source, CancellationToken ct) : Task<TaskItemChange>` (draft có `Key` để nhập key Jira, `At` để giữ thời điểm gốc); `ItemWriter.ApplyAsync(TaskItemPatch patch, string source, CancellationToken ct) : Task<TaskItemChange?>` (null = không đổi gì); `TaskItemPatch(Guid WorkspaceId, Guid ItemId, TaskItemFields Fields) { ExpectedVersion, ActorPersonId, At }`; `TaskItemFields` chỉ đặt trường cần đổi, trường cho phép null bọc `TaskField<T>(T Value)` (`new(null)` = xoá).
  - `TaskPolicies.RequireEnabledAsync(Guid workspaceId, string feature, CancellationToken ct)` (feature khác `tasks` cần cả `tasks` bật), `GetAsync(ws, feature, ct) : Task<FeaturePolicyRow>`, `SetAsync(ws, feature, enabled, settingsJson, updatedBy, ct)`.
- DEVIATION: W1 tên RPC/command có tiền tố `Task` (`ListTaskItems`, `SetTaskPolicy`…) — `SetPolicy` đã có trong `governance.proto`, buf STANDARD cần tên message duy nhất trong package.
- DEVIATION: W1 thêm cột `items.status_category` (`todo`/`in_progress`/`done`) — W7 cần biết "hoàn thành" và cycle time; Jira có sẵn statusCategory.
- DEVIATION: W1 thêm bảng `tasks.key_counters`; task tạo ở Copilot có key `T-n` hoặc `<PROJECT>-n`. W2 nhập Jira phải truyền `Key` và đẩy bộ đếm để không trùng key.
- DEVIATION: W1 người báo/người sửa chỉ ghi khi user hiện tại đã nối với một person (`LinkTaskPerson`, `tasks.admin`, tạo mới khi `person_id` trống); không đọc `iam.users` từ module tasks (CPSQL020/CPARCH002).
- DEVIATION: W1 `ListTaskPolicies` (`tasks.read`) và `SetTaskPolicy` không bị khoá chính sách (phải bật được khi đang tắt); `ForbiddenException` đã có trong Framework, không cần thay.
- DEVIATION: W1 sửa ngoài Ownership, chỉ thêm dòng: `ConnectModule.cs`, csproj của Connect/Server/Scenarios (+ lock), `RunsFixture.cs`, `RunScenarios.cs`; `IdentityScenarios.cs` đổi số migration 39 → 41 và quyền mặc định của member thêm `tasks.read`, `tasks.write`.

### W8a — 2026-12-03 (web: app Task, widget Chat, trang Admin, phục vụ `/tasks`)
- Checklist W8: `(cd web && npm run gen && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && tsc --noEmit -p apps/tasks && tsc --noEmit -p apps/admin-dashboard) && echo OK` → `i18n: 1262 keys, 130 files, ok` / `comments: 0 (--assert)` / `OK`; `(cd web && npm run build)` → 4 × `✓ built`, exit 0; `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`.
- Chạy thật ngoài stack (Postgres `copilot/postgres:age` tạm + `copilot-server` Debug, đã dừng): `GET /tasks/`, `/tasks/i/abc`, `/tasks` → `200 text/html` (`<title>Copilot Tasks</title>`), asset `/tasks/assets/*.js` → `200`. Gọi gRPC-Web bằng đúng client sinh của web (Bearer API key admin seed): policy mặc định tắt cả 6; `ListTaskItems` khi tắt → `TASKS_FEATURE_DISABLED`; `SetTaskPolicy` (như nút Admin) → `tasks` bật; tạo `T-1`; sửa như form (status, category, due, estimate, points, labels, `clear_fields`) → v2; lưu với version cũ → `CONCURRENCY_CONFLICT`; xoá due/points → v3; `ListTaskItemEvents` trả 12 sự kiện `[copilot]`.
- Chưa kiểm: bấm UI trên trình duyệt; widget Chat với model thật (không có model, không dùng GPU) — lượt `(stack)` của phiên chính.
- Chỗ gắn tab đợt sau: `web/apps/tasks/src/features.ts` (`sections`: đổi `built: true` khi có trang) + thêm route trong `web/apps/tasks/src/main.tsx` + icon trong `Shell.tsx` (`icons` đã có `/prs`, `/history`, `/releases`, `/templates`, `/stats`). Tab hiện khi `built` và chính sách `tasks` + feature tương ứng bật.
- DEVIATION: W8 sửa ngoài Ownership, chỉ thêm dòng: `web/packages/client/src/index.ts` (`api.tasks`, export `tasks_pb`) vì prompt yêu cầu `api.tasks.*`; `.gitignore` (`wwwroot/tasks/`) cho khớp ba app cũ.
- DEVIATION: W8 thêm script `build` vào `web/package.json` (admin → chat → tasks → landing) vì checklist cần `npm run build` mà trước đó không có.
- DEVIATION: W8 widget Chat tìm thread bằng `localStorage` `copilot.tasks.thread.<itemId>`; `GetThread` trả `NotFound`/`PermissionDenied` thì xoá khoá và mở thread mới ở lượt gửi kế. Không tự nối lại run đang chạy khi tải lại trang (Chat làm qua `ListRuns`); BACKLOG.
- BACKLOG (gác): `strip-comments.mjs --assert` không thấy comment nằm trong khối rỗng (`catch { /* … */ }`) — đang có ở `apps/chat/src/useLiveRun.ts`, `packages/ui/src/session.tsx`, `packages/ui/src/index.tsx`.
- DEVIATION: D13 server không đọc `context_json` (không chỗ nào dùng `ContextJson`). Theo quyết định review, widget chèn khối `[Task context] … [/Task context]` (key, tiêu đề, trạng thái, mô tả cắt 2000 ký tự) vào đầu tin user đầu tiên của thread và mỗi khi version task khác lần chèn trước (đánh dấu `copilot.tasks.context.<itemId>` = `<thread>:<version>`); `context_json` vẫn gửi nhưng không dựa vào; bong bóng tin user ẩn khối này. Không sửa Chat/Runs.
- W8a fix: form "Task mới" chỉ hiện khi có `tasks.write`; `Shell.tsx` nhãn `Task` và `aria-label` qua `t()`. Checklist web → `OK`, `npm run build` 4 × `✓ built`.
### W6 — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì (ngoài `tools/prototypes`).
- Chạy thử ngoài stack (Postgres `copilot/postgres:age` tạm `tasks-history-pg2`, đã xoá): `PASS tasks_history_off_until_policy_then_records_tasks`, `PASS tasks_history_notes_decisions_search_and_edit_rules`, `PASS tasks_history_release_draft_publish_is_immutable`, `PASS tasks_history_tools_scoped_and_side_effects_marked`, `PASS tasks_*` (W1), `PASS db_migrations_applied` (42); tổng 196/215, 19 FAIL do môi trường worktree (không có `../agentic-assistant`/`../policies`, không có model nhúng `bge-m3`) — không thuộc Tasks. Lượt `(stack)` vẫn do phiên chính chạy (D16).
- Migration `db/tasks_history/202612032300_history.sql`: `entries` (`search` tsvector `simple` GENERATED + GIN; CHECK chỉ `plan|decision|note` được `editable`), `entry_revisions`, `releases` (unique NULLS NOT DISTINCT: một draft mỗi `(project, version)`, mỗi revision published một dòng; trigger `releases_frozen` từ chối UPDATE/DELETE dòng published).
- Project `src/Modules/Copilot.Modules.Tasks.History` (key `tasks-history`, `uses: ["identity","tasks"]`); `HistorySink : ITaskTimelineSink` chỉ ghi khi `tasks` + `tasks-history` cùng bật; proto `tasks_history.proto` (`TasksHistoryService`, 11 RPC tiền tố `Task`); tool `history_search`, `history_get`, `history_note_add`, `release_draft` (hai tool cuối gắn `ToolMetadata.SideEffectKey`).
- Hợp đồng cho W2/W3/W5: `kind` gửi vào sink phải là `<base>` hoặc `<base>.<snake_case>` với base ∈ `plan|decision|note|task|pr|review|merge|release` (vd. `pr.opened`, `review.submitted`, `merge.completed`); kind khác làm sink ném `ArgumentOutOfRangeException` (lỗi lập trình, cả transaction rollback).
- Kịch bản chéo `tools/Copilot.Scenarios/TasksScenarios.HistoryCross.cs` (`TasksHistoryCrossScenarios.All(f, mergeOnFakeGitHub)`) **chưa đăng ký** vào runner (D25). Phiên chính đăng ký sau khi W5 commit: thêm `tasks-github` vào `RunsFixture`, truyền delegate nhận `itemId`, gắn + merge một PR trên FakeGitHub, trả `(repo, number)`; kịch bản kiểm dòng thời gian có `pr.*`, `merge.*` và `CollectTaskRelease` có PR đó.
- DEVIATION: W6 publish cần `tasks.admin`; sửa mục tay chỉ tác giả hoặc `tasks.admin` (`TASKS_HISTORY_NOT_AUTHOR`); sửa mục tự sinh → `TASKS_HISTORY_ENTRY_READ_ONLY`; publish lại → `TASKS_RELEASE_PUBLISHED`.
- DEVIATION: W6 `entries` có thêm `author_user_id` (không phải user nào cũng nối person) để kiểm tác giả; `author_person_id` vẫn ghi khi có.
- DEVIATION: W6 release draft có `revision = 0`, số revision cấp lúc publish (max published + 1); sửa sau publish = lưu draft mới cùng phiên bản rồi publish (D22).
- DEVIATION: W6 khoảng release mặc định bắt đầu từ `range_to` của bản published gần nhất (liền mạch, không sót), lần đầu từ đầu; gợi ý phiên bản tăng minor (`1.4.2` → `1.5.0`, giữ tiền tố `v`), chưa có bản nào → `0.1.0`.
- DEVIATION: W6 `CollectTaskRelease` theo dự án vẫn lấy PR merged của cả workspace trong khoảng: `ITaskPrSource` không lọc theo dự án, lọc từng task là N+1.
- DEVIATION: W6 tìm kiếm chỉ trên `entries`; review GitHub vào tìm kiếm qua mục `review.*` do W5 gửi vào sink (không đọc `tasks_github`).
- DEVIATION: W6 thêm RPC `DraftTaskRelease` (nút "Copilot soạn nháp" trên site) dùng chung command với tool `release_draft`; trả session DB trước khi gọi model để không giữ transaction trong lúc chờ LLM.
- DEVIATION: W6 sửa ngoài Ownership, chỉ thêm dòng: `modules.json`, `Copilot.slnx`, `ConnectModule.cs`, csproj Connect/Server/Scenarios (+ lock), `RunsFixture.cs`, `RunScenarios.cs`; `IdentityScenarios.cs` số migration 41 → 42; hai dòng bẫy CodeGate vào `cookbook/20-kien-truc/11-ghi-chu-ma.md`.
### W4 — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- Checklist W4: `grep -E "^weasyprint==|^mammoth==" deploy/infra/sandbox/requirements.txt | wc -l` → `2` (`weasyprint==70.0`, `mammoth==1.13.0`).
- Sandbox: ảnh build từ `deploy/infra/sandbox` (thêm `libpango-1.0-0 libpangoft2-1.0-0 libharfbuzz-subset0`, `XDG_CACHE_HOME=/tmp/cache`), container tạm `tasks-sandbox-test2` chạy `--read-only --tmpfs /tmp`:
  `POST /ops/template_split` với `Fixtures/task-template.docx` → 6 section `s1:header s2:block s3:block s4:table s5:signature s6:footer`, bảng thành `{{#each tasks}}<tr><td>{{key}}</td><td>{{title}}</td><td>{{status}}</td><td>{{assignee}}</td></tr>{{/each}}`;
  `POST /ops/pdf_render` → `200`, 0,28 s, `%PDF-1.7` 7 935 byte, chữ "tiếng Việt có dấu: ắ ổ ữ" đọc lại đúng bằng `/ops/extract_text`; `<img src="http://169.254.169.254/…">` và `file:///etc/passwd` không được tải. Container và image tạm đã xoá.
- Kịch bản (Postgres tạm `tasks-reports-pg2`, đã dừng): `PASS tasks_reports_template_sections_versions_pdf` hai lượt — sandbox giả trong tiến trình (mặc định, CI) và sandbox thật (`Sandbox__Url=http://127.0.0.1:18391/`); `PASS db_migrations_applied` (42); `PASS tasks_*` của W1. Tổng 193/212, 19 FAIL đều do môi trường worktree (không có `../agentic-assistant`, `../policies`, model `bge-m3`) — không thuộc Tasks.
- Migration: `db/tasks_reports/202612032100_reports.sql` (`templates`, `template_sections` có trigger chặn UPDATE, `exports`).
- Bề mặt: `TasksReportsService` (`UploadTaskTemplate` nhận `file_id` của file .docx đã `FilesService.Upload`, `ListTaskTemplates`, `ListTaskTemplateSections`, `UpdateTaskTemplateSection`, `PreviewTaskTemplateSection`, `ExportTaskPdf`); `PdfTaskExporter : ITaskExporter` (chỉ `format = pdf`, cần `TemplateId`), ghi mục dòng thời gian kind `task.pdf_exported` (hợp đồng sink W6: `<base>.<snake>`), `refJson = {"export_id","template_id","file_id","item_ids"}`, `item_id` khi xuất đúng một task; tool `template_section_get`, `template_section_update` (side effect), `template_preview`, `tasks_export_pdf` (side effect), plugin `task-reports`.
- Dữ liệu cho template: `title`, `generated_at`, `count`, `tasks[]`/`task` với `key, title, description, status, status_category, priority, assignee, reporter, due_at, story_points, estimate_hours, labels, updated_at`; mọi chuỗi đã HTML-escape trước khi render (TemplateRenderer không tự escape).
- Bẫy: CodeGate CPSQL020 so tên thư mục `Sql/<X>/` (chữ thường) với schema ⇒ module schema `tasks_reports` phải dùng `Sql/Tasks_Reports/`. WeasyPrint ≥ 68 bỏ `default_url_fetcher`; chặn mạng bằng `URLFetcher(allowed_protocols={"data"}, allow_redirects=False)`. Fontconfig cần thư mục cache ghi được khi rootfs read-only.
- DEVIATION: W4 `ReportComposer` đọc task bằng `GetItemAsync` của lõi trong vòng lặp (tối đa 100 task/báo cáo) — lõi chưa có truy vấn theo danh sách id và `TasksSql.cs` thuộc W1; BACKLOG: thêm `GetItemsByIds` vào lõi rồi thay.
- DEVIATION: W4 gán biến cho bảng là luật cố định trong sandbox (tiêu đề cột "Mã/Tiêu đề/Trạng thái/Người nhận/…" → `{{key}}`…), không gọi model; người dùng sửa section nếu sai. Ngắt trang trong DOCX không giữ (mammoth bỏ qua).
- DEVIATION: W4 font tiếng Việt dùng DejaVu sẵn có (`fonts-dejavu-core` đủ dấu tiếng Việt, đã kiểm), không thêm gói font.
- DEVIATION: W4 `ExportTaskPdf` cần `tasks.write` (tạo file + dòng `exports`), xem và sửa template theo `tasks.read`/`tasks.write`.
- DEVIATION: W4 sửa ngoài Ownership, chỉ thêm dòng: `modules.json`, `Copilot.slnx`, `ConnectModule.cs`, csproj của Connect/Server/Scenarios (+ lock), `RunsFixture.cs` (sandbox giả `FakeHttpServer`, `Sandbox:Url` trong bộ nhớ, biến môi trường `Sandbox__Url` ghi đè), `RunScenarios.cs`; `IdentityScenarios.cs` số migration 41 → 42. Lớp kịch bản tên `TasksReportsScenarios` (lớp `TasksScenarios` của W1 không `partial`).
### W5 — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- Checklist W5: `grep -rn "Octokit" src/Modules/Copilot.Modules.Tasks.GitHub --include=*.csproj` → không in gì.
- Chạy thử ngoài stack (Postgres `copilot/postgres:age` tạm `tasks-github-pg2`, đã xoá): `PASS tasks_github_setup_links_pr_by_task_key`, `PASS tasks_github_review_tool_saved_as_site_with_client`, `PASS tasks_github_webhook_review_saved_bad_signature_401`, `PASS tasks_github_merge_squash_and_guards`, `PASS tasks_github_merge_on_github_recorded`, `PASS db_migrations_applied` (42), mọi `tasks_*` của W1 vẫn đạt; tổng 203/216, 13 FAIL đều do thiếu model nhúng `bge-m3` (Knowledge) — không thuộc Tasks. Lượt `(stack)` vẫn do phiên chính chạy (D16).
- Migration: `db/tasks_github/202612032200_github.sql`. Cấu hình: `TasksGitHub:AppId`, `ClientId`, `ApiUrl` (mặc định `https://api.github.com/`), `BaseUrl` (`https://github.com/`), `PollMinutes` (5). Private key, webhook secret, client secret (tuỳ chọn, để làm mới token người dùng) nhập qua `SaveTaskGitHubApp` (quản trị instance), niêm phong, không trả về.
- Bề mặt: `TasksGitHubService` (12 RPC tiền tố `Task`), `POST /hooks/github` (401 sai chữ ký, 400 thân hỏng, 202 đã xếp), tool `pr_list`, `pr_get`, `pr_review_submit` (side effect ⇒ `require_approval`), `GitHubPrSource : ITaskPrSource`. Dòng thời gian (hợp đồng W6): `pr.linked`, `review.submitted`, `merge`, `ref_json` = `{"pr_id","repo","number","url","via","method","verdict","source","author"}`.
- DEVIATION: W5 thêm bảng `user_logins` (device flow đang chờ) và `deliveries` (webhook đã nhận, worker áp dụng, giữ 7 ngày, tối đa 5 lần thử) — plan liệt kê thiếu nhưng "chỉ xếp việc" và device flow cần chỗ lưu.
- DEVIATION: W5 `SaveTaskGitHubRepo` đòi người lưu đã nối GitHub và installation nằm trong `GET /user/installations` của họ — nếu không, admin workspace A có thể gắn installation của tổ chức khác và đọc PR của họ.
- DEVIATION: W5 đọc `tasks.items` theo key/id từ `Sql/Tasks/` của project GitHub (`FindItemsByKeys`, `ListItemRefs`, chỉ đọc); CodeGate coi `Tasks.GitHub` là module `tasks`, không đụng file của W1.
- DEVIATION: W5 FakeGitHub trả `409 Head branch was modified` khi `sha` lệch (như GitHub thật), `405` khi cách merge bị cấm; handler đổi cả hai: `TASKS_GITHUB_HEAD_CHANGED` (409/lời "Head branch was modified"), `TASKS_GITHUB_MERGE_REJECTED`.
- DEVIATION: W5 tên client (D21) lấy từ run của phiên MCP (`agent = mcp:<client>`); tool gọi trong Chat ghi `chat`, không có run ghi `mcp`. Review gửi từ web ghi `web`.
- DEVIATION: W5 bỏ qua `pull_request_review_comment` và `push` (worker đánh dấu đã xử lý); bình luận dòng vẫn đọc được trong review GitHub, polling 5 phút đối soát PR mở. Merge trên GitHub ghi `merges.method` rỗng (webhook không nói cách merge).
- DEVIATION: W5 sửa ngoài Ownership, chỉ thêm dòng: `Copilot.slnx`, `modules.json`, `ConnectModule.cs`, csproj + lock của Connect/Server/Scenarios, `Program.cs` (`app.MapGitHubWebhook()`), `RunsFixture.cs` (FakeGitHub + đăng ký module), `RunScenarios.cs`; `IdentityScenarios.cs` đổi số migration 41 → 42; một dòng bẫy trong `cookbook/20-kien-truc/11-ghi-chu-ma.md`.
- W5 sửa review: làm mới GitHub user token chạy trong scope riêng (`LockUserToken` `FOR UPDATE`, commit ngay), transaction lệnh chỉ đọc. Kịch bản `tasks_github_refreshed_token_kept_when_merge_fails` PASS (Postgres tạm `tasks-github-pg3`, đã xoá); 219/233, FAIL còn lại: `bge-m3` vắng, `knowledge_context_*`, `db_migrations_applied` (46 file migration, kịch bản đòi 45, có sẵn từ HEAD merge).
### W2 — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- Checklist W2: `grep -rn "Newtonsoft\|Atlassian" src/Modules/Copilot.Modules.Tasks.Jira --include=*.csproj` → không in gì.
- Chạy ngoài stack (Postgres `copilot/postgres:age` tạm `tasks-jira-pg2`, đã xoá): `PASS db_migrations_applied` (42), `PASS tasks_*` (3 của W1), `PASS tasks_jira_disabled_and_admin_only`, `PASS tasks_jira_imports_issues`, `PASS tasks_jira_reimport_no_duplicates`, `PASS tasks_jira_secret_never_listed`; tổng 197/216, 19 FAIL do môi trường worktree (không có `../agentic-assistant`, `../policies`, model `bge-m3`) — không thuộc Tasks.
- Migration `db/tasks_jira/202612032000_tasks_jira.sql` (`connections`, `project_links`, `links`, `sync_runs`).
- DEVIATION: W2 thêm vào lõi (chỉ thêm, W1 Ownership): `TaskItemFields.Key` (chỉ đồng bộ được đổi, `UpdateTaskItem` từ chối), `ItemWriter` kiểm key trùng ⇒ `ConflictException TASKS_ITEM_KEY_TAKEN` (kể cả bắt 23505 của `items_workspace_id_key_key`) và đẩy `tasks.key_counters` theo key `PREFIX-n` nhận từ ngoài; `TaskDirectory` (dịch vụ công khai: đọc item, `EnsureProject` theo key, `EnsureJiraPerson` theo accountId, accountId của person) — feature không gọi SQL của lõi. Event tạo item giờ có thêm dòng `key`.
- DEVIATION: W2 dự án Copilot = dự án Jira cùng key (tạo khi nhập lần đầu) + bảng `project_links`; không có bảng ánh xạ tay.
- DEVIATION: W2 mốc polling: JQL `updated >= cursor − 1 ngày` (JQL tính theo múi giờ của tài khoản dịch vụ, không biết trước); bỏ qua bằng `links.jira_updated` nên đọc lại rẻ. Lỗi một issue ⇒ run `partial`, cursor dừng ở issue lỗi sớm nhất.
- DEVIATION: W2 chỉ nhận site `https://*.atlassian.net` (Q1 Cloud), không theo redirect; `TasksJira:AllowAnyHost=true` chỉ cho kịch bản (FakeJira trên 127.0.0.1).
- DEVIATION: W2 bình luận và worklog chưa đồng bộ (lõi chưa có API ghi `item_comments`/`item_worklogs`) — BACKLOG.
- DEVIATION: W2 tên RPC không tiền tố `Task` (`SaveJiraConnection`…): service riêng `TasksJiraService`, tên message đã duy nhất trong package.

### W3 — 2026-12-03
- Kiểm chung: build `Copilot.slnx` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → OK; slnx đủ mọi csproj.
- Chạy ngoài stack (Postgres tạm `copilot/postgres:age`, đã xoá): `db_migrations_applied` (43) PASS; mọi `tasks_*` và `tasks_jira_*` PASS, gồm 6 kịch bản `tasks_jira_sync_*` (tạo issue từ task Copilot, đẩy sửa không vòng lặp, kéo sửa từ Jira, xung đột theo chính sách manual/jira_wins/copilot_wins + ResolveJiraConflict, webhook sai chữ ký bị từ chối, issue xoá chỉ đánh dấu); tổng 203/222, 19 FAIL môi trường như W2.
- Migration `db/tasks_jira/202612032010_tasks_jira_sync.sql` (`outbox`, `inbox`, `links.conflict`, `connections.webhook_secret`).
- Chưa kiểm: mã HTTP 401/202 của `POST /hooks/jira/{id}` qua Server thật (kịch bản gọi thẳng `ReceiveJiraWebhookCommand`); lượt `(stack)` do phiên chính (D16).
- DEVIATION: W3 webhook chỉ cập nhật issue đã có link; issue mới chỉ vào qua polling (tôn trọng JQL).
- DEVIATION: W3 webhook secret do admin nhập (`SaveJiraConnection.webhook_secret`, niêm phong, chỉ ghi); sai chữ ký và connection lạ cùng trả 401.
- DEVIATION: W3 trạng thái đẩy bằng transition có `to.name` trùng tên trạng thái Copilot (không có bảng ánh xạ); không có ⇒ lỗi ghi ở `outbox.last_error`, lùi tối đa 60 phút.
- DEVIATION: W3 `ResolveJiraConflict(keep=jira)` đặt `base` = giá trị Copilot rồi xếp `inbox` đọc lại issue; `keep=copilot` đặt `base` = giá trị Jira rồi xếp `outbox`. Task tạo ở Copilot trong dự án nối Jira được đổi key theo key Jira (giữ key cũ nếu key Jira đã có).
- DEVIATION: W3 Markdown → ADF chỉ tạo đoạn văn + code block (định dạng inline giữ nguyên ký tự); nhãn có khoảng trắng đổi thành `_` khi đẩy.
### W6 cross + sandbox fix — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- Kịch bản chéo đã đăng ký: `RunScenarios.cs` gọi `TasksHistoryCrossScenarios.All(f, id => TasksGitHubScenarios.MergeOnFakeGitHubAsync(f, id))`, chạy sau khối GitHub (dùng app/repo/login đã nối ở `tasks_github_setup_*`). `MergeOnFakeGitHubAsync`: tạo PR #40 trên FakeGitHub có key task trong tiêu đề → webhook `pull_request opened` (ký đúng) → worker áp dụng ⇒ gắn tự động → `MergeTaskPrCommand` squash bởi owner. Merge qua site (không qua webhook merged) vì `merged_at` lấy đồng hồ thật, nằm sau `range_to` của release đã publish ở `tasks_history_release_*`; webhook merged mang giờ giả `08:00` của FakeGitHub sẽ rơi ra ngoài khoảng release mặc định.
- `ITaskPrSource`: lõi `TryAddScoped<EmptyTaskPrSource>`, `TasksGitHubModule` `AddScoped<GitHubPrSource>` ⇒ GitHub thắng bất kể thứ tự đăng ký; không cần sửa DI.
- Postgres `copilot/postgres:age` tạm `tasks-cross-pg` (đã xoá): `PASS tasks_history_cross_merge_reaches_timeline_and_release` (dòng thời gian có `pr.linked` + `merge`, `CollectTaskRelease` có `acme/web#40`), mọi `tasks_*` khác PASS, `PASS db_migrations_applied`; tổng 215/233, 18 FAIL do môi trường worktree (thiếu `bge-m3`, `../policies`) và `knowledge_context_*` — không thuộc Tasks.
- Sandbox `template_split`: kiểm archive trước mammoth/python-docx — zip hỏng, quá `MAX_UNZIP_FILES` (200) mục, tổng `file_size` giải nén quá `MAX_UNZIP_BYTES` (100 MB) ⇒ 400 có lý do. Ảnh tạm `tasks-sandbox-test3` (`--read-only --tmpfs /tmp`, đã xoá container + image): zip bomb 103 KB nở 101 MB → `400 template expands to 105906176 bytes (max 104857600)` (0,17 s); 201 mục → `400 template archive has 201 entries (max 200)`; không phải zip → `400 template is not a valid .docx archive`; `Fixtures/task-template.docx` → `200`, 6 section.
### W7 — 2026-12-03
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; slnx → không in gì.
- Chạy thử ngoài stack (Postgres `copilot/postgres:age` tạm `tasks-quality-pg`, đã xoá): `PASS tasks_quality_off_denied_compute_admin_only`, `PASS tasks_quality_metrics_match_hand_counts_member_sees_own`, `PASS tasks_quality_worker_refreshes_and_purges_after_24_months`, `PASS db_migrations_applied` (45), mọi `tasks_*` của W1/W4/W5/W6 vẫn đạt; tổng 205/223, 18 FAIL do môi trường worktree (không có `../policies`, không có model nhúng `bge-m3`) — không thuộc Tasks. Lượt `(stack)` vẫn do phiên chính chạy (D16).
- Migration `db/tasks_quality/202612032410_quality.sql`: `snapshots` (PK `(workspace_id, person_id, month, metric)`, `month` là ngày 1, FK người tới `tasks.people`), `schedules` (lịch + lease worker theo workspace).
- Project `src/Modules/Copilot.Modules.Tasks.Quality` (key `tasks-quality`, `uses: ["identity","tasks"]`); proto `tasks_quality.proto` (`TasksQualityService`: `ListTaskQuality`, `ComputeTaskQuality`, `DeleteTaskQuality`; tháng dạng `YYYY-MM`).
- Công thức (tháng = tháng lịch UTC `[ngày 1, ngày 1 tháng sau)`; người = `assignee_person_id` hiện tại của task, tác giả PR ghép `people.github_login` không phân biệt hoa thường; không điểm tổng). "Task done trong tháng" = sự kiện `status_category` → `done` **cuối cùng từ trước tới nay** nằm trong tháng (một task chỉ tính ở một tháng):
  - `done_count` = số task done trong tháng; mẫu = chính số đó.
  - `cycle_time_median_hours` = trung vị giờ từ sự kiện → `in_progress` đầu tiên (trước lần done đó) tới lần done; task không có `in_progress` bị bỏ; mẫu = số task còn lại.
  - `on_time_rate` = số task có `due_at` và done ≤ `due_at` / số task có `due_at`; mẫu 0 ⇒ không ghi.
  - `reopen_rate` = số task có sự kiện `status_category` `done` → khác trước cuối tháng / số task done trong tháng.
  - `changes_requested_rounds_avg` = trung bình `ChangesRequestedRounds` của PR merged trong tháng (`ITaskPrSource.ListMergedAsync`) theo tác giả; PR không ghép được người bị bỏ.
  - Tỉ lệ và trung bình làm tròn 4 chữ số. Tính lại một tháng thay toàn bộ dòng của tháng đó.
- Quyền: `ComputeTaskQuality`, `DeleteTaskQuality` cần `tasks.admin`; `ListTaskQuality` cần `tasks.read`, có `tasks.quality.read` thì thấy mọi người, không có thì chỉ thấy người nối với tài khoản mình (hỏi người khác → `TASKS_QUALITY_OWN_ONLY`; chưa nối người → danh sách rỗng). Worker mỗi 5 phút nhận workspace đã bật `tasks` + `tasks-quality` tới hạn (lease 30 phút), tính lại tháng trước + tháng này, xoá tháng < tháng này − 24, hẹn lại sau 1 ngày (lỗi: 1 giờ, ghi `last_error`).
- Kịch bản dựng dữ liệu cố định tháng 2026-06: task tạo qua `CreateTaskItemCommand`, sự kiện `status_category` chèn bằng SQL với mốc giờ cố định (fixture dùng `SystemClock`, `UpdateTaskItemCommand` không nhận `At`); PR + review chèn thẳng vào `tasks_github`. Số tính tay: Frank `done_count` 4, `cycle_time_median_hours` 36 (24/36/120), `on_time_rate` 0,6667 (2/3), `reopen_rate` 0,25, `changes_requested_rounds_avg` 1 (2 PR, một PR viết hoa login); Quinn 1 / 0 / 1; biên 2026-07-01 00:00 bị loại.
- DEVIATION: W7 thêm `Sample { get; init; } = 1` vào `TaskMetricValue` (lõi, ngoài Ownership) — bảng cần cột `sample` mà record W1 không có; thêm thuộc tính init không phá ai.
- W1 đã ghi sự kiện `status_category` (`ItemDiff`), nên W7 đọc thẳng trường này, không suy từ `status`.
- DEVIATION: W7 người của task là assignee hiện tại, không phải assignee lúc done (đơn giản, đo được; đổi người nhận sau khi xong chuyển số sang người mới).
- DEVIATION: W7 SQL đọc `tasks.item_events`/`tasks.items`/`tasks.feature_policies` đặt ở `Sql/Tasks/` của project Quality (như W5), SQL schema riêng ở `Sql/Tasks_Quality/`.
- BACKLOG: Q8b xuất PDF thống kê qua `ITaskExporter` — `TaskExportRequest(WorkspaceId, ItemIds, TemplateId, Format)` chỉ nhận danh sách task, chưa có chỗ cho dữ liệu thống kê; cần mở rộng hợp đồng ở lõi + Reports.
- DEVIATION: W7 sửa ngoài Ownership, chỉ thêm dòng: `modules.json`, `Copilot.slnx`, `ConnectModule.cs`, csproj + lock của Connect/Server/Scenarios, `RunsFixture.cs`, `RunScenarios.cs`; `IdentityScenarios.cs` số migration 44 → 45; một dòng bẫy `[SqlQuery]` trong `cookbook/20-kien-truc/11-ghi-chu-ma.md`.
### W8b — 2026-12-03 (web: tab PR, Lịch sử, Release, Template + Admin GitHub)
- Checklist W8: `(cd web && npm run gen && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && tsc --noEmit -p apps/tasks && tsc --noEmit -p apps/admin-dashboard) && echo OK` → `i18n: 1415 keys, 139 files, ok` / `comments: 0 (--assert)` / `OK`; `npm run build` → 4 × `✓ built`. Kiểm chung: build `0 Error(s)`; CodeGate `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` OK.
- Chạy thật ngoài stack (Postgres `copilot/postgres:age` tạm `w8b-pg` + `copilot-server` Debug, đã dừng và xoá), gọi gRPC-Web bằng client sinh của web (Bearer API key admin seed): `ListTaskPrs` (workspace) khi tắt → `TASKS_FEATURE_DISABLED`; bật → `0 prs`, `state=weird` → `VALIDATION_FAILED state=…`; `GetTaskGitHubStatus` → `appConfigured=true keysSaved=false userLogin=''`; `SaveTaskGitHubApp` khoá sai → lỗi theo trường; tạo `T-1`; `AddTaskHistoryEntry decision` → rev 1; sửa → rev 2; sửa với rev cũ → `CONCURRENCY_CONFLICT`; `GetTaskHistoryEntry` → 1 revision; `ListTaskTimeline` keyset limit 1 → `decision` rồi `task.created`; `SearchTaskHistory squash` → 1; `CollectTaskRelease` → `0.1.0`, 1 task, 1 quyết định; nháp → publish body rỗng bị từ chối → có body → `published rev=1`; sửa sau publish → `rev=2`; `ListTaskReleases version` → `published:2,published:1`.
- Chưa kiểm: bấm UI trên trình duyệt; merge thật/device flow (không có GitHub giả trong server chạy tay, đường merge đã có kịch bản W5); tải DOCX/xem trước/xuất PDF (cần sandbox, kịch bản W4).
- DEVIATION: W8b tab PR cần danh sách PR cả workspace mà W5 chỉ có `ListTaskPrs` theo task (lọc từng task là N+1) ⇒ thêm vào `ListTaskPrsRequest` trường `state`, `limit`; `item_id` rỗng ⇒ `ListWorkspaceTaskPrsQuery` (`tasks.read`, khoá `tasks-github`) + `Sql/Tasks_github/ListWorkspacePrs.sql` (mới nhất trước, tối đa 500). Sửa ngoài Ownership: `tasks_github.proto`, `TasksGitHubGrpcService.cs`, `TasksGitHubSql.cs`.
- DEVIATION: W8b App id/Client id là cấu hình máy chủ (`TasksGitHub:AppId`, `ClientId`, như W5), Admin chỉ hiện trạng thái + hướng dẫn; chỉ private key, webhook secret, client secret nhập ở Admin (chỉ ghi, xoá ô sau khi lưu, chỉ quản trị viên hệ thống). Không có RPC liệt kê installation ⇒ nhập installation id tay (gợi ý từ repo đã gắn).
- DEVIATION: W8b CSS template không có RPC sửa (`templates.css` không ra proto) ⇒ CSS đặt trong `<style>` của section; xem trước dùng bản đã lưu, hiển thị trong `iframe sandbox=""`.
- DEVIATION: W8b `GitHubConnect` + `useGitHubStatus` đặt ở `web/packages/ui/src/GitHub.tsx` (dùng chung app Task và Admin); `api.tasksGitHub/tasksHistory/tasksReports` thêm vào `web/packages/client/src/index.ts`.
- DEVIATION: W8b sửa release đầu tiên (`range_from` rỗng) gửi epoch làm điểm đầu; gửi rỗng thì server lấy `range_to` của bản publish gần nhất ⇒ `range: from must be before to` (đã đo). BACKLOG: `SaveTaskReleaseDraft` của W6 nên giữ `range_from` rỗng khi sửa cùng phiên bản.

### W3 fix — 2026-12-03
- Kiểm chung (sau merge `origin/feat/task-management`): build `Copilot.slnx` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; không đổi proto, không project mới.
- Chạy ngoài stack (Postgres tạm `tasks-jira-pg3`, đã xoá): `db_migrations_applied` PASS (47, không thêm migration); 223/242, mọi `tasks_*` PASS gồm 5 kịch bản mới `tasks_jira_fix_*` (tạo issue lỗi giữa chừng thử lại không trùng, mốc giờ sự kiện theo changelog Jira, trùng key nhập bằng key mới + cursor không kẹt, settings sai kiểu + đổi site bắt nhập lại token, bình luận/worklog hai chiều không lặp); 19 FAIL môi trường như W2/W3.
- Tạo issue: link ghi và commit ngay sau `POST /issue` (base = giá trị đã gửi, trạng thái chưa biết ⇒ lấy của Jira làm base); đổi key, transition, đọc lại làm ở bước sau và ở lần thử lại theo nhánh cập nhật. Lỗi đổi key bắt ngoài transaction (đã rollback).
- Trùng key: issue nhập bằng key sinh mới, `links.jira_key` giữ key Jira; rename cũng bỏ qua khi key đã có. Issue lỗi ghi vào `sync_runs.error`, cursor vẫn tiến.
- Mốc giờ: lần nhập đầu đọc `/issue/{id}/changelog` + `/status` (một lần mỗi run), tạo task ở trạng thái gốc tại `created` rồi phát từng chuyển trạng thái tại giờ changelog; lần sau sự kiện mang `updated` của Jira.
- Bình luận/worklog: chỉ thêm, idempotent theo `external_id`; mục Copilot đã đẩy sang hệ S mang `external_id = 'S:<id>'` (kéo về bỏ qua id này), mục nguồn `jira` không đẩy ngược. Lấy kèm trong `fields=comment,worklog`, thiếu thì gọi `/comment`, `/worklog`.
- DEVIATION: lõi thêm `TaskJournal`, `AddTaskComment`/`AddTaskWorklog`/`ListTaskComments`/`ListTaskWorklogs` (chưa có RPC proto/UI) và `ITaskSyncTarget.JournalAsync`; worklog Copilot 60 giây–30 ngày; bình luận đẩy đi mang tiền tố tên người viết.
- DEVIATION: issue lỗi không chặn cursor ⇒ lỗi tạm thời (DB, mạng) của một issue chỉ được nhập lại khi issue đổi tiếp; lỗi ghi link ngay sau `POST /issue` (DB sập đúng lúc đó) vẫn có thể tạo issue trùng ở lần thử lại.
- DEVIATION: hai node cùng chạy có thể kéo về một bình luận Copilot vừa đẩy trước khi kịp đánh dấu `external_id` (khe nhỏ, một node không gặp).
- Chưa kiểm: HTTP thật với Jira Cloud (giới hạn trang của `fields.comment` trong search), lượt `(stack)` do phiên chính.
### W8c — 2026-12-03 (web: tab Thống kê + PDF, Admin Jira, xung đột; chỉnh chỉ số W7; release đầu W6; ảnh Markdown)
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → OK; slnx → không in gì.
- Checklist web: `npm run gen && i18n-check && strip-comments --assert && tsc apps/tasks && tsc apps/admin-dashboard` → `i18n: 1487 keys, 142 files, ok` / `comments: 0 (--assert)` / `OK`; `npm run build` → 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-w8c-pg`, đã xoá): `PASS db_migrations_applied` (47, không thêm migration), 4 × `tasks_history_*` + `tasks_history_cross_*`, `PASS tasks_quality_off_denied_compute_admin_only`, `PASS tasks_quality_metrics_match_hand_counts_member_sees_own`, `PASS tasks_quality_pdf_through_reports_member_sees_own`, `PASS tasks_quality_worker_refreshes_and_purges_after_24_months`, mọi `tasks_*` khác PASS (30); tổng 219/237, 18 FAIL môi trường worktree (thiếu `../policies`, model `bge-m3`, `knowledge_context_*`) — không thuộc Tasks.
- Chạy thật (DB `w8c` mới + `copilot-server` Debug + sandbox build từ `deploy/infra/sandbox` chạy `--read-only --tmpfs /tmp`; đã dừng, xoá container + image), gọi `buf curl --protocol grpcweb` với API key admin seed: `ExportTaskQualityPdf` khi tắt → `Feature tasks-quality is disabled`; Reports tắt → `Feature tasks-reports is disabled`; nhãn lạ → `invalid_argument`; không có sandbox → `unavailable … (pdf_render)`; có sandbox → file `Thống_kê_chất_lượng_task.pdf`, `GET /files/<id>` 200, 9 526 byte `%PDF-1.7`, `/ops/extract_text` đọc lại "Thống kê chất lượng task / 2026-11 – 2026-12 / … Nguyễn Văn Ánh 2026-11 6 n=6 – 60% n=5". `SetTaskPolicy tasks-jira {"conflict":"jira_wins"}` → OK; `SaveJiraConnection` → id, `ListJiraConnections` không trả token, `hasWebhookSecret: true`.
- Chỉ số (review W7): `on_time_rate` — hạn đúng 00:00 UTC là hạn theo ngày, đúng hạn khi `done < due + 1 ngày`; hạn có giờ vẫn `done ≤ due`. `ListDoneTaskFacts` loại task có `deleted_remote_at`. Kịch bản thêm ba task cho Frank tháng 6: hạn ngày 20, xong 20/6 15:00 (đúng hạn); hạn 21/6 09:00, xong 10:00 (trễ); task bị xoá ở Jira (bị loại) ⇒ Frank `done_count` 6, `on_time_rate` 0,6 (3/5), `reopen_rate` 0,1667; không sửa thì ra 0,4 (luật ngày) hoặc 7 task (task xoá).
- W6 gốc: `ReleaseCollector.CollectAsync(…, version, ct)`: `from` rỗng + phiên bản đã có bản publish ⇒ dùng `range_from` của bản publish mới nhất cùng phiên bản (SQL mới `LatestPublishedVersion.sql`); web bỏ mẹo epoch. Kịch bản `tasks_history_release_*` sửa bản publish đầu với `from` rỗng, `to` = `range_to` cũ (đúng như web gửi) ⇒ bản sửa giữ `range_from` rỗng và cùng `range_to`.
- Bảo mật (review W8b): `Markdown.tsx` (app Task) chỉ render `<img>` khi src là file nội bộ; URL khác thành link chữ `noopener noreferrer`. `apps/chat` chưa sửa (BACKLOG).
- DEVIATION: W8c Q8b đặt RPC `ExportTaskQualityPdf` ở `tasks_quality.proto` (Quality nắm luật ai xem được ai) và thêm extension point vào lõi `ITaskDocumentExporter.ExportPdfAsync(TaskDocument(WorkspaceId, Title, Html, Css))` (mặc định `EmptyTaskDocumentExporter` ném `TASKS_EXPORT_UNAVAILABLE`); Reports cài `HtmlDocumentExporter` (khoá chính sách `tasks-reports`, sandbox `pdf_render`, lưu file nguồn `generated`). Quality và Reports không tham chiếu nhau. Không ghi `tasks_reports.exports` (cột `template_id` NOT NULL, không thêm migration) và không ghi dòng thời gian.
- DEVIATION: W8c nhãn trong PDF do web gửi (`labels`: `title`, `person`, `month`, `empty`, 5 khoá chỉ số; khoá lạ hoặc > 200 ký tự ⇒ lỗi kiểm), thiếu thì tiếng Anh — chuỗi UI nằm ở `t()` của web, server không có i18n. Quyền như `ListTaskQuality` (`tasks.read`, người không có `tasks.quality.read` chỉ ra hàng của mình), dùng chung `QualityReader`.
- DEVIATION: W8c nút "Tính lại" tính lại tháng "Đến tháng" đang chọn (một RPC một tháng); tab mặc định 6 tháng gần nhất.
- DEVIATION: W8c Admin Jira đặt ở file mới `web/apps/admin-dashboard/src/pages/TasksJira.tsx` (Tasks.tsx đã 200 dòng); chính sách xung đột ghi vào `settings_json` của policy `tasks-jira` (`{"conflict": …}`, giữ các khoá khác). "Chạy nhập ngay" cần `tasks.write` như RPC; sửa/thử kết nối cần `tasks.admin`. Xung đột trong chi tiết task lọc `ListJiraConflicts` (cả workspace) theo `item_id`; người nhận hiện tên theo `jira_account_id` của người.
- DEVIATION: W8c sửa ngoài Ownership, chỉ thêm/sửa đúng chỗ: lõi `Extensibility/` (+ `TasksModule.cs` một dòng), `ReportsModule.cs`, History `ReleaseCollector` + 3 caller + `HistorySql.cs`, `tasks_history.proto` (chỉ comment), Quality, `TasksQualityGrpcService.cs`, kịch bản Quality/History, `web/packages/client/src/index.ts` (`api.tasksJira`, `api.tasksQuality`), một ghi chú trong `cookbook/20-kien-truc/11-ghi-chu-ma.md` (sửa ghi chú epoch cũ + hai bẫy mới). Không chạm `Copilot.Modules.Tasks.Jira/**`, `db/tasks_jira/**`.
- Chưa kiểm: bấm UI trên trình duyệt (tab Thống kê, Admin Jira, thẻ xung đột); thử kết nối/nhập Jira thật (FakeJira chỉ có trong kịch bản).

### W8d — 2026-12-03 (RPC + UI bình luận và worklog của task)
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → OK.
- Checklist web: `npm run gen && i18n-check && strip-comments --assert && tsc apps/tasks` → `i18n: 1500 keys, 146 files, ok` / `comments: 0 (--assert)` / OK; `npm run build` → 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-w8d-pg`, đã xoá): `PASS db_migrations_applied` (48), `PASS tasks_journal_comments_and_worklogs_roundtrip` (thêm/list bình luận Markdown + 2 worklog có ghi chú, tổng 7200 s, tác giả `Frank`, body rỗng/worklog 30 s/ghi chú quá dài bị từ chối), `PASS tasks_journal_write_needs_permission_and_workspace` (vai trò chỉ `tasks.read` đọc được nhưng ghi → `IAM_PERMISSION_DENIED`; người ngoài → `IAM_PERMISSION_DENIED`; workspace khác đọc/ghi item → `TASKS_ITEM_NOT_FOUND`, không ghi thêm), mọi `tasks_*` khác PASS (37 tổng); 226/245, 19 FAIL môi trường như W8c (thiếu `../policies`, model `bge-m3`, `knowledge_context_*`).
- Chạy thật (DB `w8d` + `copilot-server` Debug, đã dừng và xoá), `buf curl --protocol grpcweb` với API key admin seed: `AddTaskComment` → id; body rỗng → `invalid_argument`; `AddTaskWorklog 5400 s + note` → id; thiếu `started_at` → `invalid_argument started_at is required`; 10 s → `invalid_argument`; `ListTaskComments`/`ListTaskWorklogs` trả đúng body, `source: copilot`, `note: Wrote docs`, `startedAt 2026-12-02T05:00:00Z`.
- Proto `tasks.proto` (`TasksService`): `ListTaskComments`, `AddTaskComment`, `ListTaskWorklogs`, `AddTaskWorklog`, message `TaskComment`, `TaskWorklog`; quyền theo command/query lõi (`tasks.read`/`tasks.write`), lọc theo workspace qua `GetItemAsync(workspace_id, id)`.
- Web: `TaskJournal.tsx` (thẻ hai tab Bình luận/Worklog trong chi tiết task), `TaskComments.tsx` (Markdown + `MarkdownEditor`), `TaskWorklogs.tsx` (giờ, ngày, ghi chú, tổng giờ), `SourceBadge.tsx` (nguồn + "đã gửi sang jira" khi mục Copilot đã đẩy); form ghi ẩn khi không có `tasks.write`.
- DEVIATION: W8d thêm migration `db/tasks/202612060900_worklog_note.sql` (cột `item_worklogs.note text NOT NULL DEFAULT ''`, ≤ 10 000 ký tự) vì lõi chưa có chỗ lưu ghi chú worklog; `AddTaskWorklogCommand` thêm tham số `Note`. Worklog nhập từ Jira ghi `note = ''` và ghi chú Copilot chưa đẩy sang Jira (không sửa module Jira) — BACKLOG.
- DEVIATION: W8d ngày worklog gửi lúc 12:00 giờ máy người dùng của ngày chọn (giữ đúng ngày khi hiển thị theo giờ địa phương); hiển thị giờ làm theo số giờ thập phân (`1.5 giờ`).
- Chưa kiểm: bấm UI trên trình duyệt; lượt `(stack)` do phiên chính.
### Sửa sau review Jira — 2026-12-03 (đổi site, journal 4xx, lọc xung đột)
- Đổi `base_url` khi kết nối có link hoặc đang chạy ⇒ `ConflictException TASKS_JIRA_SITE_CHANGE_HAS_LINKS` (SQL `SiteChangeBlocked.sql`); Admin Jira hiện thông báo tiếng Việt (+ EN).
- Journal đẩy lên Jira: comment cắt ≤ 32 000 ký tự + `…`; 400/403/404/413 ⇒ ghi `push_error` (migration `db/tasks/202612041910_journal_push_error.sql`, chỉ thêm cột), `ListPendingComments/Worklogs` bỏ qua; 401/429/5xx vẫn thử lại. `JiraClient.AddCommentAsync/AddWorklogAsync` trả `JiraPosted`.
- `ListJiraConflicts` thêm `item_id` (rỗng = cả workspace); SQL lọc; `TaskConflicts.tsx` gửi `itemId`; `npm run gen` chỉ đổi `tasks_jira_pb.ts`.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1488 keys, 142 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-jira-fix-pg`, đã xoá): `PASS db_migrations_applied` (48), `PASS tasks_jira_fix_site_change_refused_with_links`, `PASS tasks_jira_fix_journal_refusals_do_not_block_outbox`, `PASS tasks_jira_fix_conflicts_filtered_by_item`, mọi `tasks_*` PASS (38); tổng 233/246, 13 FAIL môi trường (model `bge-m3`, `knowledge_context_*`), không thuộc Tasks.
- DEVIATION: sửa journal mà không chạm `Journal/` của lõi (agent khác đang sửa): thêm `MarkCommentSkipped.sql`/`MarkWorklogSkipped.sql` + 2 hàm trong `TasksSql.cs`, Jira gọi thẳng qua `IWriteSession`; nên chuyển vào `TaskJournal` sau. `push_error` chưa hiện trên UI.
- Chưa kiểm: Jira Cloud thật (mã lỗi thật khi tắt time tracking), lượt `(stack)`.
### Sửa backlog Web + gác — 2026-12-03 (TASK-07, 08, 09, 11, 13, 36)
- TASK-07 `ChatWidget` nối lại run `running`/`suspended` qua `ListRuns` + `Resume` từ seq 0; TASK-09 Markdown Chat chỉ render ảnh file nội bộ; TASK-11 khoá xem trước có `version`; TASK-13 hậu tố loại mục qua `t()` (+6 khoá EN).
- TASK-08 `strip-comments.mjs` duyệt cả token (`getChildren`) ⇒ bắt thêm 14 comment trong khối rỗng/cuối dòng (Chat, Admin, Landing, `@copilot/ui`), đã gỡ.
- TASK-36 luật `CPSLN001` (ép): csproj được git theo dõi phải có trong `Copilot.slnx`, slnx không trỏ file thiếu; loại `tools/prototypes/**`, `.claude/**`; không có `.git` (CI) thì quét thư mục.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1507 keys, 146 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`. Thử luật: bỏ Evals khỏi slnx + thêm `src/Ghost/Ghost.csproj` ⇒ 2 `FAIL CPSLN001`; bản sao không `.git` có `src/Extra/Extra.csproj` (và csproj trong `tools/prototypes`, `obj/`) ⇒ chỉ 1 `FAIL`. Render SSR Markdown Chat: `![leak](https://evil…)` ⇒ `<a href=…>leak</a>`, `files/<uuid>` ⇒ `<img src="/files/<uuid>">`.
- DEVIATION: không thêm kịch bản `TasksScenarios` và không chạy `tasks_*` — chỉ đổi web và CodeGate, không đổi hành vi server.
- Chưa kiểm: nối lại run trong widget trên trình duyệt với stack thật.

### Sửa backlog History/Quality — 2026-12-03 (TASK-15…19, 34, 35)
- TASK-15: `HistorySink` gặp kind lạ hoặc `refJson` không phải JSON thì ghi cảnh báo và bỏ qua, không ném (transaction bên gửi không bị rollback). TASK-16: `ListTouchedTasks` bỏ `task.pdf_exported`. TASK-17: `ListReleases` có `version` thì khớp đúng dự án (null = release cả workspace, như `LastPublishedRelease`); không có `version` giữ nguyên (null = mọi release). TASK-18: giữ `IChatClient`, quyết định C-58. TASK-19: `release_draft` trả `trust: untrusted`, `warning`, `content` bọc `<untrusted_content>` (thẻ trong văn bản được thoát), bỏ trường `title`/`body`. TASK-34: đọc 5001 dòng để biết bị cắt ⇒ `TaskQualityList.Truncated`, proto `ListTaskQualityResponse.truncated = 4`, cảnh báo ở tab Thống kê, dòng ghi chú trong PDF (nhãn `truncated`). TASK-35: `ComputeTaskQuality` lấy `pg_advisory_xact_lock` theo (workspace, tháng) (`LockQualityMonth.sql`).
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1502 keys, 146 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-a25-fix-pg`, đã xoá): `PASS db_migrations_applied` (49, không thêm migration), `PASS tasks_history_fix_sink_skips_bad_entries_and_pdf_export_not_touched`, `PASS tasks_history_fix_release_versions_scoped_by_project`, `PASS tasks_history_fix_release_draft_output_marked_untrusted`, `PASS tasks_quality_fix_truncation_reported` (5001 → 5000 + truncated; 5000 → không cắt), `PASS tasks_quality_fix_parallel_recompute_serialised` (6 lệnh song song cùng tháng), mọi `tasks_*` PASS (45); tổng 234/253, 19 FAIL môi trường (thiếu `../policies`, model `bge-m3`, `knowledge_context_*`).
- DEVIATION: sửa ngoài phạm vi, chỉ thêm dòng: `TasksQualityGrpcService.cs` (map `truncated`), `en.ts` (1 chuỗi), `13-quan-ly-task.md` §5 (hành vi sink), client sinh lại. Kịch bản mới nối từ `TasksQualityScenarios.All` vì `RunScenarios.All` chạm giới hạn 40 dòng (CPCODE004).
- DEVIATION: TASK-15 chỉ sửa phía sink; "kiểm ở bên gửi" nằm ở Reports/GitHub/lõi (ngoài phạm vi). Khoá ngoại `project_id`/`item_id` sai vẫn làm lỗi transaction bên gửi.
- DEVIATION: TASK-37 chưa làm (lý do ở 50/05 §7): cần chốt nghiệp vụ trước khi cho `tasks-history` tham chiếu `knowledge`.
- Chưa kiểm: phản chứng TASK-35 (chạy song song khi bỏ khoá); bấm UI tab Thống kê trên trình duyệt; `release_draft` với model thật.
### Sửa backlog lõi + Reports — 2026-12-03 (TASK-01…06, 20…23)
- Kiểm chung: build `0 Error(s)`; CodeGate `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` OK; không sửa web, không thêm migration (48).
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-fix-core-pg`, đã xoá): `PASS db_migrations_applied`, 6 kịch bản mới `tasks_fix_*` (writer ngoài transaction ⇒ `InvalidOperationException`, không ghi; hai transaction cùng key ⇒ bên sau `TASKS_ITEM_KEY_TAKEN`, 1 dòng; sửa tiêu đề task có 60 nhãn cũ được, patch 51 nhãn/tiêu đề rỗng chỉ báo trường đó; sự kiện tạo có `reporter_person_id`; nối user ngoài workspace ⇒ lỗi `user_id`, sửa người giữ user đã rời vẫn được; xuất PDF đọc task một query, id lạ ⇒ `TASKS_ITEM_NOT_FOUND`, tên template escape Markdown, `status_category` escape HTML, Reports tắt ⇒ `TASKS_FEATURE_DISABLED`; bước ghi sau khi lưu PDF lỗi ⇒ file bị xoá mềm); mọi `tasks_*` PASS (46); 235/253, 18 FAIL môi trường (`../policies`, model `bge-m3`).
- TASK-02: đường `KeyGuard` đã có; kịch bản đua hai transaction chứng minh 23505 ra `TASKS_ITEM_KEY_TAKEN`, không đổi mã.
- TASK-03: `ItemRules.NormalizePatch` chỉ kiểm và chuẩn hoá trường có trong patch; trường không đổi giữ nguyên giá trị cũ (không sinh sự kiện giả).
- TASK-20: không chung transaction được (`FileStore` ghi ở scope riêng) ⇒ lỗi sau khi lưu thì `FileStore.DeleteAsync` rồi ném lại. Commit của UnitOfWork lỗi sau khi exporter trả về vẫn để lại file (chưa xử lý).
- DEVIATION: kiểm membership bằng query riêng `Copilot.Modules.Tasks/Sql/Iam/IsWorkspaceMember.sql` (gọi `GetMemberRoleAsync` của Identity bị `CPARCH002`); ghi bẫy vào `20/11`.
- Chưa kiểm: lượt `(stack)`; thân dòng thời gian `task.created/updated` của `ItemWriter` vẫn chưa escape Markdown tiêu đề (ngoài backlog).
### Sửa sau review Jira 2 — 2026-12-07 (TASK-31/32/33/38/39/40, ghi chú worklog, push_error)
- TASK-31: webhook lưu `issue.fields.updated` vào `tasks_jira.inbox.remote_updated` (migration `db/tasks_jira/202612071300_inbox_remote_updated.sql`, chỉ thêm cột); worker so với `links.jira_updated` trước khi GET, không mới hơn thì bỏ. Sự kiện không có mốc (payload thiếu, `resolve` từ Admin) vẫn `force`.
- TASK-32: `JiraWebhookEndpoints` đọc body theo khúc 16 KB, quá 1 MB trả 413 ngay (kể cả chunked). TASK-33: ước lượng gửi Jira làm tròn lên phút (`(s+59)/60`).
- TASK-38: phát lại changelog, trạng thái không có trong `/status` giữ category trước đó (đầu chuỗi: `todo`). TASK-39: link mới tạo có `jira_updated = epoch`; nhánh cập nhật thấy mốc này thì thử đổi key lại. TASK-40: đọc lại issue sau khi tạo; baseline từng trường = giá trị đã gửi nếu Copilot chưa đổi từ lúc gửi (để giá trị Jira chuẩn hoá được kéo về), ngược lại = giá trị Jira (để bản sửa của Copilot được đẩy).
- Ghi chú worklog đẩy sang Jira làm `comment` (ADF) và nhập ngược; `TaskJournal.MarkCommentRefusedAsync/MarkWorklogRefusedAsync` thay cho Jira gọi thẳng `TasksSql`; `push_error` có trong `TaskComment`/`TaskWorklog` (`tasks.proto` field 9/10, chỉ thêm), UI hiện nhãn "Jira từ chối" + lý do.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1502 keys, 146 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`. Server Debug trên Postgres tạm: POST `/hooks/jira/<id>` 1,1 MB chunked → `413`, có Content-Length → `413`, nhỏ (connection lạ) → `401`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-jira-review-pg`, đã xoá): `PASS db_migrations_applied` (50), 6 × `tasks_jira_review_*` PASS, mọi `tasks_*` PASS (46); tổng 235/254, 19 FAIL môi trường (`../policies`, model `bge-m3`, `knowledge_context_*`).
- DEVIATION: TASK-40 không giữ giá trị Copilot khi Jira không biểu diễn được: nhãn có dấu cách thành `_`, ước lượng lẻ giây thành bội 60 ở cả hai phía (Jira là nơi lưu cuối). TASK-39 kiểm bằng SQL giả lập (đặt lại key + `jira_updated = 'epoch'`) vì không gây lỗi đổi key thật được. Chạm file chung chỉ thêm: `CommentRow`/`WorklogRow`, 4 SQL `List*Comments/Worklogs`, `tasks.proto`, `TasksGrpcService.cs`, `en.ts`, `ResolveJiraConflict.cs` (tham số mới của `EnqueueInbox`). Nhãn `PushRefused` đặt trong `TaskComments.tsx` (dùng lại ở `TaskWorklogs.tsx`).
- Chưa kiểm: Jira Cloud thật (định dạng `fields.updated` trong webhook, `comment` của worklog), bấm UI trên trình duyệt, lượt `(stack)`.

### Sửa backlog GitHub (TASK-10, 12, 14, 24–30) — e1967dc
- Migration `db/tasks_github/202612071100_github_fixes.sql` (chỉ thêm): `pull_requests.checks_at`, `merges.pending`; `db_migrations_applied` = 50.
- TASK-24: `/hooks/github` đặt `MaxRequestBodySize` = 25 MB và đọc có giới hạn (cả chunked). Chạy thật `copilot-server` Debug + Postgres tạm: body nhỏ không ký → 401; 27 MB có Content-Length → 413; 27 MB chunked → 413.
- TASK-25: `check_suite` chỉ ghi khi `updated_at` ≥ `checks_at`; sync ghi `checks_at = now`; đổi head xoá mốc. PR/review/merge vốn idempotent theo `github_updated_at`/id.
- TASK-26: merge site ghi ý định (`merges.pending`) rồi commit (`ReleaseAsync`) trước khi gọi GitHub, không còn `LockPr`; GitHub lỗi ⇒ xoá ý định; ý định > 5 phút bị lấy lại; webhook gặp ý định cùng head ⇒ giữ `via=site` và ghi dòng thời gian một lần (ai lật `pending` thì ghi). Đọc PR bỏ dòng `pending`.
- TASK-27/28: `pr_get` đặt nội dung GitHub dưới `untrusted {trust, source, notice, content}`; file PR phân trang tới 500, `files_truncated`.
- TASK-14/30: RPC `ListTaskGitHubInstallations` (tasks.admin), admin chọn installation từ danh sách; `SaveTaskGitHubRepo` kiểm repo có trong `GET /installation/repositories` ⇒ `TASKS_GITHUB_REPO_NOT_IN_INSTALLATION` (TASK-45 đổi sang `GET /repos/{o}/{r}/installation` bằng JWT).
- TASK-10/12/29: một khối nối GitHub mỗi trang (PR, task), nút merge khi chưa nối chỉ hiện tắt; PEM nạp từ file, không hiển thị; `SetUserLoginPoll` thêm `AND user_id`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-github-fix-pg`, đã xoá): mọi `tasks_*` PASS, gồm 5 mới `tasks_github_fix_*`; `db_migrations_applied` PASS; tổng 234/253, 19 FAIL môi trường worktree (`../agentic-assistant`, `../policies`, `bge-m3`, `knowledge_context_*`).
- DEVIATION: TASK-27 repo chưa có cơ chế nhãn "untrusted" chung trong Knowledge/Runs (chỉ có nguyên tắc ở `20-kien-truc/06-du-lieu-bao-mat.md`); thêm `Tools/UntrustedContent` riêng của module GitHub — nên gom thành cơ chế chung cùng TASK-19.
- Bẫy: thư mục scratchpad dùng chung giữa các agent song song — đặt tên file log/pid riêng.

### TASK-37 — nạp dòng thời gian vào Knowledge (C-59) — 2026-12-03
- `Copilot.Modules.Tasks.History` tham chiếu `knowledge` (`modules.json` `uses`); `KnowledgeFeed/TimelineKnowledgeWorker` (30 s) + `TimelineKnowledgeSteps` gửi `ListConnectorsQuery` + `UpsertDocumentCommand` với danh tính hệ thống; migration `db/tasks_history/202612071400_knowledge_push.sql` (cột `knowledge_revision` + index một phần), `db_migrations_applied` = 52.
- Helper chung `Copilot.Modules.Tasks/Extensibility/UntrustedContent.cs` (`Wrap`, `Tag`, `Neutralize`); bỏ `Tasks.GitHub/Tools/UntrustedContent.cs` và `Tasks.History/Plugin/UntrustedText.cs`, hình dạng đầu ra `pr_get`/`release_draft` giữ nguyên.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `i18n: 1519 keys, 146 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`; không đổi proto.
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-a37-kn-pg`, đã xoá): `PASS db_migrations_applied`, `PASS tasks_history_knowledge_month_document_pushed_and_rebuilt` (nguồn `tasks-history/<KEY>/2026-12.md` có `**<KEY>-1** Viết tài liệu tri thức: created`; sửa tiêu đề ⇒ cùng nguồn, file mới thêm `**<KEY>-1** Đã đổi tiêu đề: title`; `tasks-history/workspace/2026-12.md` cho task không dự án; không còn mục chờ), `PASS tasks_history_knowledge_without_connector_skips_other_workspace_blind` (workspace chỉ có connector tên khác: không lỗi, không tài liệu, mục vẫn chờ; tài liệu của workspace kia không chứa task của nó); mọi `tasks_*` PASS (64); tổng 253/272, 19 FAIL môi trường (`../agentic-assistant`, `../policies`, model `bge-m3`, `knowledge_context_*`).
- DEVIATION: CodeGate không có luật chặn cạnh `tasks-history → knowledge` (`ModuleManifest.Allows` cho mọi cạnh xuống lớp thấp hơn; `ModuleGraph` gộp `Tasks.History` vào key `tasks`) nên không sửa cấu hình gate; `uses` trong `modules.json` chỉ để ghi rõ. "Mọi thành viên đọc được" chưa kiểm bằng tìm kiếm thật (cần model nhúng); kịch bản liệt kê nguồn bằng admin (`ListSources` phạm vi workspace cần `knowledge.manage`). Chạm file chung tối thiểu: `TasksHistoryScenarios.cs` (1 dòng), `en.ts` (1 chuỗi), gợi ý `tasks-history` ở `admin-dashboard/src/pages/Tasks.tsx`, lock file Connect/Server/Scenarios/History.
- DEVIATION: chỉ nhận connector đang bật (`enabled`) — tắt connector là cách admin tạm dừng nạp; tên so không phân biệt hoa thường.
- Chưa kiểm: worker nền chạy trong `copilot-server` thật, nhiều node đẩy cùng lúc, tháng > 50 000 mục.
### Sửa review Jira/GitHub/Reports (TASK-41–47) — 5412a3e
- TASK-41: `JiraLinker.PushedAsync` giữ mốc `jira_updated` cũ khi `after.Fields` có trường ngoài `pushed` khác baseline (hoặc khác `remote` của xung đột đang chờ); webhook/poller sau đó kéo trường đó về.
- TASK-42/46: `InsertMerge` chỉ giữ `via=site` khi cùng head **và** `merged_by_login` khớp (không phân biệt hoa thường); `FillMergeSha` ghi sha khi webhook đóng ý định trước.
- TASK-43: chỉ 4xx xoá ý định merge; 5xx/mạng/timeout trả `TASKS_GITHUB_MERGE_UNCONFIRMED`, ý định hết hạn sau 5 phút.
- TASK-44: `checks_at` = giờ trước `ChecksAsync`; `UpdatePrDetail` không đè checks của webhook có `checks_at` mới hơn.
- TASK-45: `GET /repos/{o}/{r}/installation` (JWT App) so id installation; bỏ `InstallationHasRepoAsync`.
- TASK-47: `IAfterRollback` (Copilot.Cqrs) + `AfterRollbackQueue` (Identity), `UnitOfWorkBehavior` chạy sau rollback; `WriteSession.CommitAsync` bỏ transaction trong `finally` (commit lỗi không còn làm rollback ném và che lỗi gốc).
- Kịch bản (Postgres `copilot/postgres:age` tạm `tasks-edge-pg-a970`, đã xoá): 6 mới PASS — `tasks_jira_review_edit_during_push_not_lost`, `tasks_github_edge_{other_login_merge_not_site, merge_5xx_keeps_intent, webhook_first_keeps_merge_sha, checks_at_taken_before_read}`, `tasks_fix_reports_failed_commit_deletes_pdf`; cả 6 FAIL trên mã cũ (đã chạy đối chứng). Mọi `tasks_*` PASS (68); `db_migrations_applied` PASS (51, không thêm migration); tổng 257/275, 18 FAIL môi trường (`../policies`, model `bge-m3`, `knowledge_context_*`).
- DEVIATION: TASK-45 không dùng `RepoAsync` bằng installation token như đề xuất: repo public đọc được bằng mọi installation token nên sẽ gắn nhầm (kịch bản `tasks_github_fix_installations_listed_repo_outside_refused`); dùng endpoint installation của repo.
- DEVIATION: TASK-47 thêm cơ chế sau-rollback (chưa có sẵn) thay vì job dọn: nguồn `generated` dùng chung nhiều tool nên job không phân biệt được file PDF task mồ côi an toàn. Tiến trình chết giữa lưu file và commit vẫn để lại file (chưa xử lý).
- DEVIATION: TASK-42 khi GitHub không cho biết người merge (`merged_by` rỗng ⇒ `github`) thì ý định không được nhận là `site`.
### W10d — release trong task (D31) — 2026-12-03
- RPC `ListTaskItemReleases(workspace_id, item_id)` (`tasks.read`) → `TaskItemRelease` (id, dự án, phiên bản, revision, trạng thái, tiêu đề, `published_at`, `updated_at`); query `ListReleasesForItem.sql` (`item_refs @> [{"item_id": …}]`, lọc `workspace_id`, mới sửa trước, ≤ 100); migration `db/tasks_history/202612072300_release_items.sql` (GIN `jsonb_path_ops` trên `item_refs`), `db_migrations_applied` = 53. `tasks-history` (hoặc `tasks`) tắt ⇒ trả rỗng, không lỗi.
- Web `TaskReleases.tsx` (khối "Release" ngay dưới khối PR trong `TaskDetail.tsx` khi `on("tasks-history")`, link `/tasks/releases/<id>`); một chuỗi mới trong `en.ts`.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1534 keys, 147 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `w10d-rel-pg`, đã xoá): `PASS tasks_w10_task_lists_releases_containing_it` (task trong 0.1.0 đã publish r1 và nháp 0.2.0 ⇒ đúng hai dòng theo thứ tự; task tạo sau ⇒ rỗng), `PASS tasks_w10_task_releases_scoped_and_empty_when_history_off` (hai workspace không thấy release của nhau; tắt `tasks-history` ⇒ rỗng, không ném), `PASS db_migrations_applied` (53); mọi `tasks_*` PASS (72); tổng 261/280, 19 FAIL môi trường (`../policies`, model `bge-m3`, `knowledge_context_*`).
- DEVIATION: tên RPC là `ListTaskItemReleases` chứ không phải `ListTaskReleases` (tên này đã có, liệt kê release theo dự án/phiên bản và ném `TASKS_FEATURE_DISABLED` khi tắt; đổi nghĩa sẽ phá trang `/releases`). Kịch bản đăng ký qua `TasksHistoryScenarios.All` (1 dòng) thay vì `RunScenarios.cs` để tránh đụng W10a–c; `TasksHistoryGrpcService.cs` (Connect) thêm một method.

### W10a — 2026-12-03 (sprint chỉ ở site + board theo sprint, D30)
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → OK; web: `i18n: 1550 keys, 152 files, ok`, `comments: 0 (--assert)`, `tsc --noEmit -p apps/tasks` OK, `npm run build` 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `w10a-sprints-pg`, đã xoá): `PASS tasks_w10_sprint_create_assign_list_backlog`, `PASS tasks_w10_sprint_rules_and_close`, `PASS tasks_w10_sprint_outsider_and_other_workspace_blocked`, `PASS db_migrations_applied` (53); mọi `tasks_*` PASS (73); tổng 262/280, 18 FAIL môi trường (`../policies`, model `bge-m3`, `knowledge_context_*`).
- Chạy thật (cùng container, DB `w10a_web`, `copilot` CLI `db apply` + `admin bootstrap`, `copilot-server` Debug :5291, Chromium headless; đã dừng): mặc định Backlog khi chưa có sprint; tạo "Sprint 12" `active` → tự chọn; 2 task tạo vào sprint; kéo T-1 sang "Đang làm" → `In Progress`; menu thẻ "Xong" cho T-2; bỏ gán T-2 → hiện ở Backlog; ô Sprint trong form chi tiết đọc đúng sprint, lưu Backlog → v3. Bố cục khi mở task: 1024px board 320 / chi tiết 480; 1440px board 384 / chi tiết 832 (gồm chat).
- Migration `db/tasks/202612072000_sprints.sql`: `tasks.sprints` + `items.sprint_id` (FK `(workspace_id, sprint_id)`), index `items_sprint`.
- DEVIATION: W10a gán/bỏ gán sprint đi qua `UpdateTaskItem.sprint_id` / `clear_fields` (và `CreateTaskItem.sprint_id`) thay vì RPC riêng — cùng `ItemWriter`, `expected_version` và quyền `tasks.write`, ít bề mặt hơn.
- DEVIATION: W10a đóng sprint không tự chuyển task chưa xong (an toàn hơn: không đổi dữ liệu ngầm); sprint đã đóng không nhận task mới, không sửa được (`TASKS_SPRINT_CLOSED`).
- DEVIATION: W10a sink nhận kind `task.sprint_changed` mỗi khi `sprint_id` nằm trong các trường đổi (kể cả đổi kèm trường khác); sự kiện trường `sprint_id` vẫn ghi vào `item_events`.
- DEVIATION: W10a kéo/menu đổi cột ghi cả `status` mặc định của cột (`To Do`/`In Progress`/`Done`) để thẻ không hiện trạng thái lệch cột.
- DEVIATION: W10a sửa ngoài phạm vi, chỉ thêm/đổi tối thiểu: `TaskForm.tsx` (ô Sprint, task yêu cầu), `TasksGrpcService.cs` (map RPC), `TasksScenarios.cs` + `IdentityScenarios.cs` (đăng ký kịch bản, số migration 52 → 53), `en.ts`, `tasks_pb.ts` (sinh).
- Chưa kiểm: ngăn kéo chat mặc định mở và phủ chi tiết dưới `xl` (có từ trước, `ChatWidget.tsx` ngoài phạm vi W10a).
### W10b — Jira: tách trạng thái, nhập/kéo/đẩy từ `/tasks/` (D28, D29) — 2026-12-03
- Jira không ghi `status`/`status_category` nữa: bỏ `status` khỏi `JiraField.All` (gộp ba bên, baseline, xung đột, outbox), bỏ transition tự động trong `JiraPusher`, bỏ đọc changelog/`/status` khi nhập (`JiraHistoryFetch`, `JiraChangelogParser`, `JiraStatusChange`). Lần nhập đầu: board = nhãn nhóm trạng thái Jira (`To Do`/`In Progress`/`Done`). Xung đột `status` cũ bị lọc khỏi `ListJiraConflicts`.
- Migration `db/tasks_jira/202612072100_link_jira_status.sql` (chỉ thêm cột `links.jira_status`, `jira_status_category`, `jira_status_at`); `db_migrations_applied` = 53. Mọi lần đọc issue (nhập, kéo, webhook, cron, đọc lại sau đẩy) gọi `SetLinkJiraStatus`.
- RPC mới trong `tasks_jira.proto`: `ImportJiraIssues`, `PullJiraStatus` (`tasks.admin`), `GetTaskJiraLink` (`tasks.read`), `ListJiraTransitions`, `PushJiraStatus` (`tasks.write`, dòng thời gian `task.jira_transitioned`, lỗi `TASKS_JIRA_TRANSITION_UNAVAILABLE`/`_REFUSED`). UI: `JiraImport.tsx` (mount một dòng ở `TasksPage.tsx`), `TaskJira.tsx` (một dòng ở `TaskDetail.tsx`), `TaskConflicts.tsx` bỏ nhãn trạng thái.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; slnx không thiếu; `i18n: 1564 keys, 148 files, ok` / `comments: 0 (--assert)` / 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `w10b-jira-pg`, đã xoá): 8 mới `tasks_w10_jira_*` PASS; mọi `tasks_*` PASS (78); `db_migrations_applied` PASS; tổng 267/285, 18 FAIL môi trường (`../policies`, model `bge-m3`, `knowledge_context_*`). Kịch bản cũ sửa theo D29: `tasks_jira_sync_copilot_edit_pushed_without_loop` (không còn transition), `tasks_jira_fix_failed_create_retries_without_duplicate` (lỗi lần đầu bằng `created` hỏng thay vì thiếu transition), `tasks_jira_fix_import_events_keep_jira_times` (không phát lại changelog), `tasks_jira_review_unknown_status_keeps_category` → `tasks_jira_review_import_reads_no_changelog`.
- DEVIATION: W10b nhập lần đầu đặt board theo nhóm trạng thái Jira (nhãn chuẩn), không theo tên trạng thái Jira — tên Jira chỉ nằm trên link; bỏ phát lại changelog nên chỉ số Quality của task nhập từ Jira tính từ lúc nhập trở đi.
- DEVIATION: W10b `jira_status_at` = giờ `updated` của Jira ở lần đọc đầu thấy giá trị mới (xấp xỉ lúc đổi trên Jira, không tốn request changelog); lúc đọc cuối nằm ở `synced_at`.
- DEVIATION: W10b `ImportJiraIssues` chạy đồng bộ trong request, ghi `sync_runs` trigger `manual` (CHECK cũ chỉ cho `schedule|manual`) và không đổi `cursor`; `PullJiraStatus` đọc theo lô `id in (…)`, tối đa 500 link mỗi lần, issue Jira không trả về chỉ đếm `missing` (không đánh dấu xoá — webhook/cron làm việc đó).
- Chạm file chung chỉ thêm: `TasksPage.tsx` (W10a, 2 dòng), `TaskDetail.tsx` (2 dòng), `en.ts`, `TasksJiraGrpcService.cs`, `IdentityScenarios.cs`, `TasksScenarios.Jira.cs` (1 dòng đăng ký).
- Chưa kiểm: Jira Cloud thật (transition có màn hình bắt buộc trường), gọi RPC qua gRPC-web trên server đang chạy, bấm UI trên trình duyệt.

### W10c — 2026-12-03 (GitHub token hoặc App cấu hình ở admin, D32/D33)
- Kiểm chung: `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`; CodeGate → `gate: 0 enforced violations (0 new, 0 in baseline, 0 fixed)`; `buf lint` → `OK`; web: `i18n: 1559 keys, 147 files, ok`, `comments: 0 (--assert)`, `tsc --noEmit` admin + tasks sạch, `npm run build` 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `w10c-github-pg`, đã xoá): 5 mới PASS — `tasks_github_w10_{app_ids_saved_in_admin, token_settings_admin_only_secret_hidden, token_repo_and_connection_test, token_mode_reads_reviews_merges_as_owner, token_webhook_scoped_to_workspace}`; kịch bản GitHub cũ vẫn PASS sau khi fixture lưu App ID/Client ID qua `SaveTaskGitHubAppCommand` (FakeGitHub kiểm `client_id` của device flow); mọi `tasks_*` PASS (75); `db_migrations_applied` PASS (53); tổng 264/282, 18 FAIL môi trường (`../policies`, model `bge-m3`, `knowledge_context_*`).
- Chạy thật (server Debug + stub GitHub cục bộ, đã dừng): migration `202612072200_github_modes` áp lên DB có sẵn dòng `app_settings`, repo có installation, delivery cũ → giữ nguyên, `app_id`/`client_id`/`workspace_id` NULL; `CHECK` từ chối chế độ token thiếu token. gRPC-Web: `GetTaskGitHubSettings` → `mode: app`; `SaveTaskGitHubSettings` token sai → `invalid_argument`; token đúng → `tokenLogin: tina`, không trả token/secret; `TestTaskGitHubConnection` → `ok: true, account: tina`; cột `token` không chứa bản rõ. `POST /hooks/github?workspace=abc` → 400; secret workspace + `?workspace=<id>` → 202 (delivery có `workspace_id`); chữ ký sai → 401.
- Migration `db/tasks_github/202612072200_github_modes.sql`: `app_settings.app_id/client_id`; bảng `workspace_settings` (mode `app|token`, token + webhook secret niêm phong với khoá workspace); `repos.installation_id` cho phép NULL; `deliveries.workspace_id`.
- DEVIATION: W10c GitHub App vẫn một App cho cả instance (Q15), chỉ quản trị viên hệ thống nhập (giữ quyền cũ); workspace chọn chế độ bằng `tasks.admin`. Chế độ token có webhook secret riêng mỗi workspace và URL `/hooks/github?workspace=<id>`; delivery ký bằng secret workspace chỉ áp vào workspace đó.
- DEVIATION: W10c ô bí mật để trống khi lưu (App: private key, webhook secret, client secret; token: token, webhook secret) giữ giá trị cũ — trước đây lưu App thay toàn bộ, client secret trống thì xoá. Không còn cách xoá client secret riêng.
- DEVIATION: W10c không đọc `TasksGitHub:AppId/ClientId` nữa (không fallback). Bản đã đặt env phải nhập lại App ID, Client ID ở Admin. `ApiUrl` cho GitHub Enterprise vẫn là cấu hình máy chủ (chưa đưa lên admin vì `GitHubHttp` dùng chung cho mọi workspace).
- DEVIATION: W10c sửa ngoài Ownership: `TasksGitHubGrpcService.cs` (3 RPC + trường), `GitHubWebhookEndpoints.cs` (đọc `?workspace=`), `packages/ui/src/GitHub.tsx` + `index.tsx` (hook `useGitHubSettings`), `apps/tasks/src/PrCard.tsx` (ẩn "Nối GitHub", nút merge chế độ token), `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/30-ui/04-trang-task.md`, `cookbook/00-tong-quan/04-them-tinh-nang.md` (bẫy CPSQL010). Phần GitHub của Admin tách sang `pages/TasksGitHub.tsx`.

### W11b — 2026-12-03
- Landing làm lại (D36): `Hero`, `Products` (Chat + Task), `TaskPreview`, `How`, `Parts`; bỏ `Steps.tsx` và khối số đếm cố định. Tài liệu: `cookbook/30-ui/05-landing.md`.
- Kiểm: `i18n-check` → `1657 keys, 160 files, ok`; `strip-comments --assert` → `comments: 0`; `npm run typecheck` và `npm run build` → 4 app built, 0 lỗi.
- Vite preview + Chrome headless (tối/VI và sáng/EN): 375, 768, 1440 px → `scrollWidth == clientWidth`; 8 nút `data-cta` đúng href (`nav/hero/section/final-chat=/chat/`, `…-task=/tasks/`), đều hiển thị. Server đã tắt.
### W11a — Cài đặt trong /tasks/, lối vào từ Chat (D34, D35) — 2026-12-03
- Web: route `/tasks/settings` (`SettingsPage.tsx` + `Settings{FeatureOff,JiraConflict,JiraConnections,JiraForm,JiraRuns,GitHubMode,GitHubTest,GitHubRepos,GitHubAppRepo,GitHubTokenRepo,WebhookGuide}.tsx`, `settingsRepo.ts`); mục "Cài đặt" chỉ hiện với `tasks.admin` (`Section.permission`). Admin → Task còn bật/tắt feature, link `/tasks/settings`, GitHub App máy chủ + hướng dẫn tạo App; bỏ `TasksJira.tsx`. Chat: mục "Task" (`<a href="/tasks/">`) khi policy `tasks` bật.
- Backend: mọi RPC trang Cài đặt đã đòi `tasks.admin` (đọc `tasks.read`; `SaveTaskGitHubApp` giữ instance admin) nên không đổi handler. Kịch bản `TasksScenarios.W11Settings.cs`: vai tuỳ chỉnh `tasks-lead` (member + `tasks.admin`) lưu kết nối Jira, chính sách xung đột, token GitHub, Thử kết nối; member bị chặn `IAM_PERMISSION_DENIED`.
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1625 keys, 168 files, ok`; `comments: 0 (--assert)`; `npm run build` 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `w11a-settings-pg`, đã xoá): `PASS tasks_w11_settings_tasks_admin_without_workspace_admin`, `PASS tasks_w11_settings_member_blocked`, `PASS db_migrations_applied`; mọi `tasks_*` PASS (91); tổng 286/299, 13 FAIL môi trường (model `bge-m3`, `knowledge_context_*`).
- Chạy thật (server Debug :5199 trên DB `w11a_web`, Chromium headless; đã dừng): owner thấy nav "Task | Cài đặt"; `/tasks/settings` 1024px và 375px không tràn ngang (`scrollWidth − clientWidth = 0`, cả khi mở form kết nối); GitHub tắt ⇒ "Tính năng GitHub đang tắt, nhờ quản trị viên bật ở Admin Dashboard."; Admin → Task có các khối "Tính năng", "Kết nối Jira, GitHub và repo" (1 link `/tasks/settings`), "GitHub App của máy chủ", "Đăng ký GitHub App"; Chat có 1 link `/tasks/`. Hạ xuống `member`: nav chỉ "Task", `/tasks/settings` báo "Chỉ quản trị task…"; tắt `tasks` ⇒ Chat 0 link.
- DEVIATION: W11a backend không đổi quyền (đã đúng `tasks.admin`); vẫn thêm kịch bản để chứng minh, kết nối Jira trong kịch bản lưu `Enabled = false` để runner của kịch bản Jira không nhận nhầm.
- DEVIATION: W11a sửa ngoài phạm vi tối thiểu: `PrsPage.tsx`, `JiraImport.tsx` (gợi ý "thêm ở Admin Dashboard" → "ở Cài đặt", chuỗi mới), `TasksScenarios.cs` (1 dòng đăng ký), `en.ts` (chỉ thêm). `packages/ui/src/GitHub.tsx` không cần đổi.

### W12 — Task bật sẵn, bật/tắt ở /tasks/settings (D37) — 2026-12-03
- Backend: `CountEnabled.sql` đếm khoá không bị tắt (giữ chữ ký, 1 hoặc 2); `TaskPolicies.GetAsync` và `ListTaskPolicies` mặc định `Enabled = true`; worker Quality và nạp Tri thức gọi `TaskPolicies.ListEnabledWorkspacesAsync` (`Sql/Iam/ListLiveWorkspaces.sql` trừ `Sql/Tasks/ListSwitchedOffWorkspaces.sql`), bỏ `ListHistoryWorkspaces.sql`, `ListQualityWorkspaces.sql` và hai row của chúng. Không migration (vẫn 56).
- Web: khối "Tính năng" `SettingsFeatures.tsx` đầu `/tasks/settings`; `Shell.tsx` cho `tasks.admin` vào Cài đặt khi lõi tắt, màn "đang tắt" có nút "Bật quản lý task"; Admin → Task chỉ còn GitHub App máy chủ + link; Chat hiện "Task" khi không có dòng tắt. `en.ts`: thêm 16 key, xoá 15 key hết dùng (gồm câu hỏi "Ai bật Task" ở landing, nay là "Task có cần ai bật trước không?").
- Kiểm: build `0 Error(s)`; CodeGate `gate: 0 enforced violations`; `buf lint` OK; `i18n: 1675 keys, 173 files, ok`; `comments: 0 (--assert)`; `npm run typecheck` sạch; `npm run build` 4 × `✓ built`.
- Kịch bản (Postgres `copilot/postgres:age` tạm `w12-defaults-pg`, đã xoá): 4 mới PASS — `tasks_w12_{new_workspace_member_creates_sprint_and_task, core_off_blocks_then_on_restores, jira_off_blocks_only_jira, member_cannot_change_policy}`; mọi `tasks_*` PASS (95); `db_migrations_applied` PASS (56); tổng 290/303, 13 FAIL môi trường (model `bge-m3`, `knowledge_context_*`). Kịch bản cũ sửa: `tasks_disabled_until_admin_enables_policy` → `tasks_disabled_when_admin_switches_policy_off`; Jira/Reports tắt tường minh trước khi mong `TASKS_FEATURE_DISABLED`; `tasks_quality_worker_*` chạy worker tới khi rảnh (worker giờ thấy mọi workspace).
- Chạy thật (server Debug :5312, DB mới `w12_web`, Chromium headless; đã dừng): người dùng mới đăng ký ở `/chat/` (workspace riêng, 0 dòng policy) thấy link "Task" ở Chat; `/tasks/` hiện board ngay, nav đủ 7 mục; tạo "Sprint 1" đang diễn ra và task T-1, không đụng Admin. Owner ở `/tasks/settings`: 6 feature `ok`; tắt Jira ⇒ khối Jira báo đang tắt; tắt lõi (có hộp xác nhận) ⇒ nav chỉ còn "Cài đặt", `/tasks/` hiện "Quản lý task đang tắt cho workspace này" + nút bật, không nhắc Admin Dashboard; bấm nút ⇒ board trở lại; 375px không tràn ngang. Admin → Task: không còn hàng bật/tắt, 1 link `/tasks/settings`.
- DEVIATION: W12 worker Quality giờ lập lịch cho mọi workspace còn sống (trước chỉ workspace đã bật), mỗi ngày một lượt tính, rỗng nếu workspace chưa có task.
- DEVIATION: W12 `CPSQL020` cấm query chạm cả `iam` và `tasks` nên danh sách workspace của worker là hai query trừ tập trong C#, mỗi query giới hạn 10000 dòng.
- Chưa kiểm: màn "đang tắt" của người không có `tasks.admin` trên trình duyệt (chỉ kiểm bằng kịch bản phía server); dữ liệu prod có dòng `enabled = false` do admin từng tắt tay sẽ vẫn tắt.

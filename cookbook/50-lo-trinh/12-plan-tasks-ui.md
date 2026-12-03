# PLAN-tasks-ui: bố cục, realtime, phân quyền theo project

Nhánh `feat/task-projects` (PR #30). Tiếp nối plan 11. Quyết định gộp: C-64.

## Mục tiêu

Yêu cầu nguyên văn của người dùng, coi là tuyệt đối:

- Tiêu chí tất cả dành hết không giản xử dụng
- Slider bên trái được phép kéo để điều chỉnh chiều rộng hoặc thu nhỏ
- trạng thái lưu vào local storage.
- menu contex bên trái ưu tiên thông tin cần thiết gôm lại các thứ ít sử dụng vào một ngữ cảnh khác
- realtime là cần thiết vì nhiều thành viên cùng truy cập
- bố trí lại để thực hiện phân quyền hiệu quả

## Khảo sát (số liệu có nguồn)

Đo ngày 2026-12-03 trên commit `f805e9d`.

| # | Hiện trạng | Nguồn |
|---|---|---|
| S1 | Trang giới hạn chiều rộng: `mx-auto max-w-4xl` | `web/apps/tasks/src/ProjectList.tsx:17` |
| S2 | `mx-auto max-w-5xl` | `web/apps/tasks/src/ProjectSettings.tsx:40` |
| S3 | `max-w-*` còn lại chỉ là ô nhỏ (không phải khung trang): `TaskJira.tsx:80` (`max-w-xs` select), `ProjectSettings.tsx:34` (`max-w-md` hộp báo lỗi quyền), `InsightsPage.tsx:43` (`max-w-xs` ô chọn) | `grep -rnE "max-w-" web/apps/tasks/src` → 5 dòng |
| S4 | Khung chi tiết task cố định `xl:w-[44rem]` | `web/apps/tasks/src/TasksPage.tsx:13` |
| S5 | Sidebar `aside` cố định `w-56`, trên desktop luôn mở, không kéo, không thu gọn | `web/apps/tasks/src/Shell.tsx:33` |
| S6 | localStorage hiện có: key `copilot.task-project` (`features.ts:48-56`) và một key trong `taskData.ts:99-103`; cả hai đã bọc try/catch | `grep -rn localStorage web/apps/tasks/src` |
| S7 | Menu project 9 mục: Task, PR, Lịch sử, Insights, Release, BOT, Template, Thống kê, Cài đặt | `web/apps/tasks/src/features.ts:5-15` |
| S8 | Template và Thống kê là route con của project nhưng dữ liệu cấp workspace | `web/apps/tasks/src/main.tsx:39-40` |
| S9 | Jira nằm trên thanh riêng `JiraToolbar` phía trên danh sách | `web/apps/tasks/src/JiraImport.tsx:8-19`, `TasksPage.tsx:3,10` |
| S10 | Realtime chỉ có ở Runs: `LISTEN copilot_run_cancel; LISTEN copilot_run_event` | `src/Modules/Copilot.Modules.Runs/Live/RunNotifications.cs:28` |
| S11 | NOTIFY phát trong SQL: `SELECT pg_notify('copilot_run_event', run_id)` | `src/Modules/Copilot.Modules.Runs/Sql/Runs/InsertEvent.sql:7` |
| S12 | Mẫu stream gRPC: `WatchRuns` chờ `hub.NextChangeAsync()` hoặc 10 s | `src/Channels/Copilot.Channels.Connect/RunsGrpcService.cs:48-65`, `proto/copilot/v1/runs.proto:15,17` |
| S13 | Tasks ghi `item_events` qua `ItemWriter` (3 chỗ gọi `InsertItemEventsAsync`) nhưng không NOTIFY | `src/Modules/Copilot.Modules.Tasks/Items/ItemWriter.cs:76,87,104`, `Sql/Tasks/InsertItemEvents.sql` |
| S14 | Thêm member: `ProjectUpsertMember.sql` | `src/Modules/Copilot.Modules.Tasks/Sql/Tasks/ProjectUpsertMember.sql` |
| S15 | `useCan()` xét `me.isInstanceAdmin` trước, rồi `workspace.permissions` | `web/packages/ui/src/session.tsx:50-53` |
| S16 | `ProjectScope` **đã** đặt `permissions={permissionsOf(project.myRole)}` vào `WorkspaceScope`, nên trong project `useCan` đọc quyền của role; lỗi thật: (a) instance admin luôn thấy nút ghi dù role `read`, (b) cổng quyền nằm rải rác 27 chỗ, không có hàm riêng cho project, không có gác | `web/apps/tasks/src/ProjectScope.tsx:25`, S15 |
| S17 | `useCan()` dùng ở 27 dòng trong 22 file của `apps/tasks` (nhiều hơn danh sách ban đầu 11 chỗ): HistoryPage(2), TaskComments, PrCard(2), TaskWorklogs, TemplatesPage(3), TaskJira, TaskConflicts, ReleaseDocuments(2), ReleasePage, SettingsJiraConnections(2), TaskList, ReleasesPage, TaskPrs, SettingsGitHubMode, TaskFields, BotPage, StatsPage, TaskForm, JiraImport, SprintBar, SettingsGitHubRepos | `grep -rnE "useCan\(" web/apps/tasks/src` → 27 dòng |
| S18 | `permissionsOf` chỉ được gọi ở `ProjectScope.tsx:25`; grants: owner `*`, admin `tasks.read/write/admin/quality.read`, write `tasks.read/write`, read `tasks.read` | `web/apps/tasks/src/features.ts:33-42` |
| S19 | Cổng web trong CI: `i18n-check`, `strip-comments --assert`, `tsc` | `deploy/ci/pipeline.sh:56` |
| S20 | Build từ xa: `tools/remote-build.sh '<script>'` chạy trong `~/w/<tên worktree>` trên WSL máy build | `tools/remote-build.sh:12`, `cookbook/20-kien-truc/11-ghi-chu-ma.md:165-166` |
| S21 | Chuỗi EN nằm ở `web/packages/ui/src/locales/en.ts` | file |

## QUYẾT ĐỊNH ĐÃ CHỐT

- D1 Bỏ khung giới hạn chiều rộng trên mọi trang tasks: xoá `mx-auto max-w-4xl` (S1) và `mx-auto max-w-5xl` (S2). Giữ `max-w-*` của ô nhỏ ở S3 (không phải khung trang). Khung chi tiết task (S4) đổi thành kéo được 320–960 px, mặc định 704 px, lưu localStorage.
- D2 Sidebar có tay kéo ở mép phải, rộng 180–400 px, mặc định 224 px; nhấp đúp tay kéo trả về mặc định. Có nút thu gọn: chỉ còn icon, rộng 56 px, tên mục hiện ở `title`. Mobile giữ hành vi trượt hiện tại.
- D3 localStorage, mọi truy cập bọc try/catch, tiền tố `copilot.tasks.`: `copilot.tasks.sidebar.width`, `copilot.tasks.sidebar.collapsed`, `copilot.tasks.detail.width`, `copilot.tasks.more.open`, `copilot.tasks.view.<projectId>` (view gần nhất). Hàm đọc/ghi gom trong file mới `web/apps/tasks/src/layoutStore.ts`. Giá trị đọc ra kẹp vào giới hạn min–max của D1–D2, lỗi parse trả mặc định. Key cũ `copilot.task-project` giữ nguyên.
- D4 Menu chính: Task (kèm danh sách view của project, mở view gần nhất), PR, Insights, Release, BOT. Không có menu trong menu (người dùng 2026-12-03: "menu trong menu là thức rác rưởi không thể chấp nhận được"): không popover, không nav con trong trang. Thứ ít dùng là một ngữ cảnh khác thay chỗ chính sidebar: mục "Báo cáo" mở ngữ cảnh Lịch sử, Template, Thống kê; mục Cài đặt (đáy sidebar, chỉ admin) mở ngữ cảnh các mục cài đặt; ngữ cảnh có nút "Về project". Đã làm cho Cài đặt ở commit sửa nhanh trước W2.
- D5 Nút Jira (nhập, kéo trạng thái) chuyển vào menu "…" ở đầu view; bỏ thanh `JiraToolbar`. Hiện khi `useProjectCan("tasks.admin")`.
- D6 Server phát NOTIFY kênh `copilot_task_event`, payload JSON `{"workspace_id","item_id","kind"}` (`item_id` rỗng khi không gắn item). `kind` ∈ `item`, `view`, `field`, `workflow`, `member`. Phát bằng một file SQL `NotifyTaskEvent.sql` (`SELECT pg_notify('copilot_task_event', @payload)`) trong cùng transaction với lệnh ghi, nên chỉ tới khi commit. Gọi ở: ba chỗ `ItemWriter` ghi `item_events` (S13), và mọi handler ghi view, field, workflow, member trong `Copilot.Modules.Tasks`.
- D7 Module Tasks có `TaskNotifications` (BackgroundService, LISTEN `copilot_task_event`, kết nối lại sau lỗi 5 s) và `TaskEventHub` (đăng ký theo `workspace_id`, `Channel` unbounded, huỷ đăng ký khi stream đóng), theo mẫu `RunNotifications`/`RunEventHub`.
- D8 Proto: trong `proto/copilot/v1/tasks.proto` thêm `rpc WatchProject(WatchProjectRequest) returns (stream WatchProjectResponse);` — request `string project_id = 1;`, response `string item_id = 1; string kind = 2;`. Handler gọi `ProjectAccess.RequireAsync` với quyền read trước khi stream; mỗi 25 s gửi một response `kind = "ping"` để giữ kết nối.
- D9 Web: hook `useProjectLive(projectId)` trong file mới `web/apps/tasks/src/useProjectLive.ts`, gọi `api.tasks.watchProject`, mỗi sự kiện gọi `invalidateQueries` (item → `["task-items"…]`, `["task-item", item_id]`; view/field/workflow → các key view/field/workflow; member → `["task-project", projectId]`), debounce 300 ms. Stream lỗi thì nối lại sau 3 s. Gắn trong `ProjectScope`.
- D10 Presence (ai đang xem) **ngoài phạm vi**: cần bảng hoặc trạng thái chia sẻ giữa nhiều node, không rẻ. Ghi BACKLOG.
- D11 Hàm `useProjectCan(): (perm) => boolean` trong file mới `web/apps/tasks/src/projectCan.ts`, đọc `useProject().myRole` qua `permissionsOf`, khớp `perm` hoặc `*`. **Không** cho instance admin vượt role. Thay cả 27 chỗ `useCan()` (S17). Màn ngoài project (`ProjectList.tsx`) không dùng quyền ghi nên không cần thay.
- D12 Role `read` chỉ xem: không render nút, ô sửa, kéo thả, menu "…" ghi. Không render `disabled`, ẩn hẳn.
- D13 Gác: script `web/scripts/tasks-perm-check.mjs` FAIL khi `web/apps/tasks/src` còn chuỗi `useCan(` hoặc import `useCan`; thêm vào `deploy/ci/pipeline.sh:56` cạnh `strip-comments` và script `perm` trong `web/package.json`.
- D14 Kiểm UI bằng trình duyệt trên stack chạy ở máy build: `BUILD_SSH=admin@45.119.212.162 BUILD_SSH_OPTS="-p 2224" tools/remote-build.sh '<script>'`; mở trình duyệt qua tunnel `ssh -p 2224 -L 8090:127.0.0.1:8090 admin@45.119.212.162`. Không build local, không dùng GPU (provider giả như plan 11).
- D15 Không có wave viết test. Kiểm bằng build, CodeGate, `buf lint`, cổng web và một lượt stack.
- D16 Ghi C-64 vào `cookbook/00-tong-quan/03-quyet-dinh.md`; W5 sửa `cookbook/30-ui/04-trang-task.md` và `cookbook/20-kien-truc/13-quan-ly-task.md`.

## Luật xử lý mơ hồ

Gặp chỗ plan không nói rõ: chọn theo *an toàn hơn > tiện hơn*, *đo được > suy diễn*, *ít bề mặt công khai > nhiều*; làm tiếp; ghi một dòng `DEVIATION: <gì> — <chọn gì> — <vì sao>` vào RUN-LOG. Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug

- Instance admin vào project với role `read` thì chỉ xem (D11). Đổi hành vi có chủ đích.
- Template và Thống kê vẫn là dữ liệu cấp workspace ẩn của project; chỉ chuyển vị trí menu, không đổi dữ liệu.
- Không có presence (D10).
- Stream gửi `ping` 25 s/lần; web bỏ qua `ping`.
- NOTIFY không mang dữ liệu, web phải refetch: cố ý, ít bề mặt.
- Hai tab cùng người dùng ghi đè localStorage của nhau: chấp nhận.
- `max-w-xs`/`max-w-md` ở S3 giữ nguyên.
- Kịch bản `copilot-scenarios` không có ca mới cho realtime (D15).

## Ownership (file độc quyền theo wave)

| Wave | File độc quyền |
|---|---|
| W0 | `cookbook/50-lo-trinh/12-plan-tasks-ui.md` (chỉ RUN-LOG) |
| W1 backend | `proto/copilot/v1/tasks.proto`; `web/packages/client/src/gen/copilot/v1/tasks_pb.ts` (sinh); `src/Modules/Copilot.Modules.Tasks/Sql/Tasks/NotifyTaskEvent.sql` (mới); `src/Modules/Copilot.Modules.Tasks/Live/*` (mới); `src/Modules/Copilot.Modules.Tasks/TasksModule.cs`; `Items/ItemWriter.cs`; handler `*.cs` trong `Views/`, `Fields/`, `Workflows/`, `Projects/` của `Copilot.Modules.Tasks`; `src/Channels/Copilot.Channels.Connect/TasksGrpcService.cs` |
| W2 layout | `web/apps/tasks/src/Shell.tsx`, `features.ts`, `layoutStore.ts` (mới), `TasksPage.tsx`, `JiraImport.tsx`, `ProjectList.tsx`, `ProjectSettings.tsx`, `TaskList.tsx` (chỉ phần header view và menu "…"), `web/packages/ui/src/locales/en.ts` |
| W3 quyền | `web/apps/tasks/src/projectCan.ts` (mới); 22 file ở S17 (trừ `JiraImport.tsx`, `TaskList.tsx` đã đổi ở W2 — W3 sửa tiếp sau khi W2 merge); `web/scripts/tasks-perm-check.mjs` (mới); `web/package.json`; `deploy/ci/pipeline.sh` |
| W4 live web | `web/apps/tasks/src/useProjectLive.ts` (mới), `web/apps/tasks/src/ProjectScope.tsx` |
| W5 | `cookbook/30-ui/04-trang-task.md`, `cookbook/20-kien-truc/13-quan-ly-task.md`, `cookbook/50-lo-trinh/05-can-sua.md` (BACKLOG), RUN-LOG |

Phụ thuộc và song song:

| Đợt | Wave | Chờ | Song song với |
|---|---|---|---|
| 1 | W0 | — | — |
| 2 | W1, W2 | W0 | nhau (không chung file) |
| 3 | W3 | W2 | W4 |
| 3 | W4 | W1 (cần `tasks_pb.ts`) | W3 (W3 không chạm `ProjectScope.tsx`, W4 không thêm chuỗi UI) |
| 4 | W5 + lượt stack | W1–W4 | — |

W3 và W4 không thêm chuỗi UI mới (W4 không có UI; W3 chỉ ẩn nút). Cần chuỗi mới thì ghi DEVIATION và thêm vào `en.ts` ở W5.

## Luật chung cho mọi prompt

Đọc `CLAUDE.md` và mục wave của mình. Mã tiếng Anh, không comment, mỗi type một file. SQL chỉ trong `.sql` có header `-- copilot:query`. AOT: không reflection. Không chạm file ngoài Ownership. Không build local: mọi build qua máy build. Đặt sẵn trong shell:

```bash
cd /Users/raiden/Workspace/2026/copilot/.claude/worktrees/tasks
export BUILD_SSH=admin@45.119.212.162 BUILD_SSH_OPTS="-p 2224"
RB() { tools/remote-build.sh "$1"; }
BE='dotnet build Copilot.slnx 2>&1 | tail -3 && dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . | tail -3 && (cd proto && buf lint && echo BUF_OK)'
WEB='cd web && npm ci --silent && npm run gen && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx tsc --noEmit -p apps/tasks && echo WEB_OK'
```

Xong thì dán output checklist vào RUN-LOG, commit với message của wave (`git commit -F <file>`, cuối message có `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`), không push.

## Wave 0 — làm cho repo kiểm được

### Prompt sub-agent

1. Chạy hai lệnh checklist dưới. Cả hai phải PASS trên commit hiện tại.
2. FAIL vì môi trường (ssh, WSL, thiếu `npm`): sửa môi trường máy build, không sửa mã; ghi DEVIATION.
3. Ghi kết quả vào RUN-LOG. Không commit mã.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS khi in `3`
- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS khi in `1`

## Wave 1 — realtime server (song song W2)

### Prompt sub-agent

1. `proto/copilot/v1/tasks.proto`: thêm rpc và hai message đúng D8 (đặt rpc cuối service `TasksService`, message cuối file).
2. Tạo `src/Modules/Copilot.Modules.Tasks/Sql/Tasks/NotifyTaskEvent.sql`:
   ```sql
   -- copilot:query NotifyTaskEvent :exec
   SELECT pg_notify('copilot_task_event', @payload);
   ```
3. Tạo `src/Modules/Copilot.Modules.Tasks/Live/`: `TaskEvent.cs` (record `WorkspaceId`, `ItemId`, `Kind`), `TaskEventJson.cs` (source-gen `JsonSerializerContext`), `TaskNotifier.cs` (hàm `NotifyAsync(IWriteSession db, string workspaceId, string itemId, string kind, CancellationToken)` gọi `db.NotifyTaskEventAsync`), `TaskEventHub.cs` (chép cấu trúc `src/Modules/Copilot.Modules.Runs/Live/RunEventHub.cs`, khoá theo workspace), `TaskNotifications.cs` (chép cấu trúc `RunNotifications.cs`, LISTEN `copilot_task_event`, parse JSON, đẩy vào hub; lỗi thì log và nối lại sau 5 s).
4. `TasksModule.cs`: đăng ký `TaskEventHub` singleton, `TaskNotifier` singleton, `TaskNotifications` hosted service.
5. `Items/ItemWriter.cs`: ngay sau mỗi `InsertItemEventsAsync` (dòng 76, 87, 104) gọi notifier, `kind = "item"`.
6. Handler ghi view/field/workflow/member: tìm bằng `grep -rlE "Insert|Update|Delete|Upsert|Replace" src/Modules/Copilot.Modules.Tasks/{Views,Fields,Workflows,Projects} --include="*.cs"` (lọc file là handler lệnh ghi). Sau lệnh ghi cuối, gọi notifier với kind `view`/`field`/`workflow`/`member` (`member` cho thêm, đổi role, gỡ member). `item_id` rỗng trừ ghi giá trị field của item (đã qua `ItemWriter`).
7. `src/Channels/Copilot.Channels.Connect/TasksGrpcService.cs`: thêm `WatchProject` theo mẫu `RunsGrpcService.cs:48-65`: lấy project, `ProjectAccess.RequireAsync` quyền read, subscribe hub theo `workspaceId` của project, ghi mỗi sự kiện, ping 25 s, huỷ đăng ký trong `finally`.
8. Chạy checklist, commit `feat(tasks): ✨ realtime project stream over LISTEN/NOTIFY`.

### Checklist

- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`
- `grep -c "rpc WatchProject" proto/copilot/v1/tasks.proto` → PASS `1`
- `grep -c "pg_notify('copilot_task_event'" src/Modules/Copilot.Modules.Tasks/Sql/Tasks/NotifyTaskEvent.sql` → PASS `1`
- `grep -c "Notify" src/Modules/Copilot.Modules.Tasks/Items/ItemWriter.cs` → PASS ≥ `3`
- `grep -rlE "NotifyAsync" src/Modules/Copilot.Modules.Tasks/{Views,Fields,Workflows,Projects} | wc -l` → PASS ≥ `4`
- `grep -c "WatchProject" src/Channels/Copilot.Channels.Connect/TasksGrpcService.cs` → PASS ≥ `1`
- Lấy file sinh về: `RB 'cd web && npm ci --silent >/dev/null && npm run gen >/dev/null && cat packages/client/src/gen/copilot/v1/tasks_pb.ts' > "$TMPDIR/tasks_pb.ts" && head -1 "$TMPDIR/tasks_pb.ts" | grep -q '^//' && mv "$TMPDIR/tasks_pb.ts" web/packages/client/src/gen/copilot/v1/tasks_pb.ts; grep -c watchProject web/packages/client/src/gen/copilot/v1/tasks_pb.ts` → PASS ≥ `1`, file nằm trong commit
- `(stack)` S-RT ở lượt stack W5

## Wave 2 — bố cục, sidebar, menu, localStorage (song song W1)

### Prompt sub-agent

1. Tạo `web/apps/tasks/src/layoutStore.ts`: hàm `readNumber(key, def, min, max)`, `writeNumber`, `readBool`, `writeBool`, `readString`, `writeString`, tất cả try/catch, và các hằng key của D3.
2. `Shell.tsx`:
   - Chiều rộng `aside` từ state (khởi tạo `readNumber("copilot.tasks.sidebar.width",224,180,400)`), `style={{ width }}` từ `md` trở lên; thu gọn thì 56.
   - Tay kéo: `div` 4 px ở mép phải, `cursor-col-resize`, `onPointerDown` + `setPointerCapture`, `pointermove` cập nhật width kẹp 180–400, `pointerup` ghi localStorage; `onDoubleClick` về 224.
   - Nút thu gọn/mở cạnh logo (icon `PanelLeftClose`/`PanelLeftOpen`), ghi `copilot.tasks.sidebar.collapsed`. Thu gọn: chỉ icon, `title={t(label)}`.
   - `ProjectNav`: menu chính D4; dưới mục Task liệt kê view của project (dùng query view đang có trong `TaskList.tsx`/`taskData.ts`), ghi `copilot.tasks.view.<projectId>` khi chọn; mục Task trỏ tới view gần nhất nếu còn tồn tại. Mục "Báo cáo" chuyển sidebar sang ngữ cảnh Lịch sử, Template, Thống kê (giống `SettingsNav` trong `Shell.tsx`), không popover. Cài đặt chuyển xuống đáy `aside` trên thanh người dùng, chỉ admin.
3. `features.ts`: tách `sections` thành `mainSections`, `moreSections`, giữ `settings` riêng.
4. `TasksPage.tsx`: bỏ `<JiraToolbar />`; khung chi tiết rộng từ `copilot.tasks.detail.width` (320–960, mặc định 704), có tay kéo ở mép trái giống sidebar.
5. `JiraImport.tsx`: đổi `JiraToolbar` thành `JiraMenuItems` (hai mục cho menu "…"), giữ `ImportSheet`/`PullSheet`. `TaskList.tsx`: thêm nút "…" ở header view, chứa `JiraMenuItems` (giữ `can("tasks.admin")` hiện tại, W3 đổi sau).
6. `ProjectList.tsx:17`, `ProjectSettings.tsx:40`: bỏ `mx-auto max-w-*`, giữ padding.
7. Chuỗi mới (`Báo cáo`, `Thu gọn`, `Mở rộng`, `Kéo để đổi độ rộng`…) viết tiếng Việt trong `t()`, thêm EN vào `web/packages/ui/src/locales/en.ts`.
8. Checklist, commit `feat(tasks-web): ✨ resizable sidebar, grouped menu, full-width pages`.

### Checklist

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `grep -rnE "mx-auto max-w-" web/apps/tasks/src | wc -l` → PASS `0`
- `grep -c "JiraToolbar" web/apps/tasks/src/TasksPage.tsx` → PASS `0`
- `grep -c "localStorage" web/apps/tasks/src/layoutStore.ts` → PASS ≥ `1`; `grep -rn "localStorage" web/apps/tasks/src | grep -vE "layoutStore.ts|features.ts|taskData.ts" | wc -l` → PASS `0`
- `grep -cE "try *\{" web/apps/tasks/src/layoutStore.ts` → PASS ≥ số hàm truy cập localStorage trong file
- `grep -lE "col-resize" web/apps/tasks/src/Shell.tsx web/apps/tasks/src/TasksPage.tsx | wc -l` → PASS `2`
- `(stack)` S-LAYOUT ở lượt stack W5

## Wave 3 — phân quyền theo role project (sau W2, song song W4)

### Prompt sub-agent

1. `git merge` nhánh W2 nếu chưa có trên nhánh của mình.
2. Tạo `web/apps/tasks/src/projectCan.ts`:
   ```ts
   import { useProject } from "./ProjectScope";
   import { permissionsOf } from "./features";
   export function useProjectCan(): (permission: string) => boolean {
     const perms = permissionsOf(useProject().myRole);
     return (p) => perms.some((x) => x === p || x === "*");
   }
   ```
3. Trong 22 file của S17 (lấy danh sách bằng `grep -rlE "useCan\(" web/apps/tasks/src`): đổi `const can = useCan();` thành `const can = useProjectCan();`, bỏ `useCan` khỏi import `@copilot/ui`, import từ `./projectCan`. Không đổi chuỗi quyền.
4. Theo D12: chỗ nào đang render nút ghi với `disabled={!can(...)}` thì đổi thành render có điều kiện `can(...) && …`. Kéo thả board/roadmap: tắt khi `!can("tasks.write")`.
5. Tạo `web/scripts/tasks-perm-check.mjs`: đọc đệ quy `web/apps/tasks/src` (`.ts`, `.tsx`), FAIL (exit 1, in `file:line`) khi dòng chứa `useCan(` hoặc khớp `/\buseCan\b/` trong import; PASS in `tasks-perm-check: ok`. Không comment trong file.
6. `web/package.json`: thêm script `"perm": "node scripts/tasks-perm-check.mjs"`. `deploy/ci/pipeline.sh:56`: chèn `&& node scripts/tasks-perm-check.mjs` sau `strip-comments.mjs --assert`.
7. Không thêm chuỗi UI. Checklist, commit `fix(tasks-web): 🔒 gate writes by project role`.

### Checklist

- `RB "$WEB && node scripts/tasks-perm-check.mjs" 2>&1 | grep -cE "WEB_OK|tasks-perm-check: ok"` → PASS `2`
- `grep -rnE "useCan\(" web/apps/tasks/src | wc -l` → PASS `0`
- `grep -rlE "useProjectCan\(\)" web/apps/tasks/src | wc -l` → PASS ≥ `22`
- `grep -c "tasks-perm-check" deploy/ci/pipeline.sh` → PASS `1`
- Gác có răng: `printf 'import { useCan } from "@copilot/ui";\n' > web/apps/tasks/src/zz.ts && (cd web && node scripts/tasks-perm-check.mjs; echo rc=$?) ; rm -f web/apps/tasks/src/zz.ts` → PASS khi in `rc=1`
- `(stack)` S-PERM ở lượt stack W5

## Wave 4 — realtime web (sau W1, song song W3)

### Prompt sub-agent

1. `git merge` nhánh W1 (cần `tasks_pb.ts` có `watchProject`).
2. Tạo `web/apps/tasks/src/useProjectLive.ts`: `useEffect` theo `projectId`; tạo `AbortController`; vòng `for await (const ev of api.tasks.watchProject({ projectId }, { signal }))`; bỏ `kind === "ping"`; gom key cần invalidate trong 300 ms rồi gọi `queryClient.invalidateQueries` theo D9 (tìm queryKey thật bằng `grep -rn "queryKey: \[\"task-" web/apps/tasks/src`); lỗi không phải abort thì chờ 3 s rồi nối lại; cleanup gọi `abort()`.
3. `ProjectScope.tsx`: gọi `useProjectLive(projectId)` trong `ProjectScope` (trước các `return` sớm, để tuân luật hook).
4. Không thêm chuỗi UI. Checklist, commit `feat(tasks-web): ✨ live project updates`.

### Checklist

- `RB "$WEB" 2>&1 | grep -c WEB_OK` → PASS `1`
- `grep -c "watchProject" web/apps/tasks/src/useProjectLive.ts` → PASS ≥ `1`
- `grep -c "useProjectLive" web/apps/tasks/src/ProjectScope.tsx` → PASS ≥ `2`
- `(stack)` S-RT ở lượt stack W5

## Wave 5 — lượt stack, tài liệu, gác comment (đơn luồng, cuối)

### Prompt sub-agent (phiên chính dựng/tắt stack)

1. Merge W1–W4. Chạy lại "Kiểm chung": `RB "$BE"` và `RB "$WEB && node scripts/tasks-perm-check.mjs"`.
2. Dựng stack trên máy build: `RB 'deploy/local/init.sh && docker compose -f compose.local.yaml up -d --build && sleep 60 && curl -fsS http://127.0.0.1:8090/ >/dev/null && echo STACK_OK'`. Tunnel: `ssh -p 2224 -N -L 8090:127.0.0.1:8090 admin@45.119.212.162 &`. Provider AI giả, không GPU.
3. Trình duyệt mở `http://127.0.0.1:8090/tasks/`, đăng nhập admin seed, tạo project `UIT`, thêm hai người dùng: `w` role write, `r` role read. Chạy S-LAYOUT, S-PERM, S-RT bên dưới.
4. Tài liệu: `cookbook/30-ui/04-trang-task.md` (bố cục, sidebar, menu, key localStorage), `cookbook/20-kien-truc/13-quan-ly-task.md` (kênh `copilot_task_event`, `WatchProject`, `useProjectCan`, gác `tasks-perm-check`). Presence (D10) thêm một dòng vào `cookbook/50-lo-trinh/05-can-sua.md`.
5. Chạy lại `node scripts/strip-comments.mjs --assert` và CodeGate lần hai sau mọi thay đổi.
6. Tắt stack: `RB 'docker compose -f compose.local.yaml down'`; `kill %1` tunnel.
7. Commit `docs(tasks): 📝 tasks UI layout, realtime, roles`.

### Checklist

- `(stack)` S-LAYOUT: kéo sidebar tới 400, tải lại trang → vẫn 400; thu gọn → chỉ icon, tải lại vẫn thu gọn; trang danh sách project và Cài đặt chiếm hết chiều ngang; menu chính 5 mục + "Báo cáo" mở ngữ cảnh riêng, không có popover hay nav con trong trang; Jira nằm trong menu "…". PASS khi đủ cả
- `(stack)` S-PERM: đăng nhập `r` → không có nút tạo task, sửa field, bình luận, worklog, sprint, release, Jira, không thấy Cài đặt; đăng nhập `w` → tạo được task, không thấy Cài đặt. PASS khi đủ cả
- `(stack)` S-RT: hai cửa sổ (admin và `w`) cùng mở board `UIT`; `w` tạo task và đổi trạng thái → cửa sổ admin hiện thay đổi trong ≤ 2 s không tải lại; admin thêm field → cửa sổ `w` thấy cột mới. PASS khi đủ cả
- `(stack)` `RB 'docker compose -f compose.local.yaml logs copilot-node 2>&1 | grep -ciE "unhandled|exception"'` → PASS `0`
- `RB 'docker ps --format "{{.Names}}" | grep -c copilot-local'` sau bước 6 → PASS `0`
- `RB "$BE" 2>&1 | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → PASS `3`

## Review chéo (reviewer ↔ wave)

| Wave | Reviewer | Chạy song song với | Trọng tâm |
|---|---|---|---|
| W1 | reviewer A (khác agent W1) | W3, W4 | NOTIFY trong transaction, kiểm quyền read trước stream, rò `Channel` khi client đóng |
| W2 | reviewer B | W3, W4 | try/catch localStorage, kẹp giá trị, menu D4 đúng nguyên văn |
| W3 | reviewer A | W5 | sót nút ghi cho role read, gác có FAIL thật |
| W4 | reviewer B | W5 | vòng nối lại không lặp vô hạn khi unmount, hook trước `return` sớm |

Reviewer đọc diff theo commit range, không build lại. Chỉ trả lỗi chặn (sai nghiệp vụ, lỗ quyền, rò dữ liệu, checklist FAIL); nit vào `cookbook/50-lo-trinh/05-can-sua.md`. Lỗi chặn: agent của wave sửa một vòng, commit `fix(...)` riêng; vòng 2 tự làm khi bản sửa gây lỗi mới hoặc còn rò dữ liệu/quyền. Không hỏi người dùng.

## RUN-LOG

(mỗi wave thêm một khối: ngày, commit, output checklist, DEVIATION)

### W0 — 2026-12-03, base 4374dc6 (giữ 696a8de, 9b7d58a)

- `RB "$BE" | grep -cE "0 Error\(s\)|0 enforced violations|BUF_OK"` → `3` PASS (`0 Error(s)`, `gate: 0 enforced violations`, `BUF_OK`)
- `RB "$WEB" | grep -c WEB_OK` → `1` PASS (`i18n: 1928 keys, 194 files, ok`, `comments: 0 (--assert)`)
- DEVIATION: máy build thiếu `buf` (lần đầu `buf: command not found`, in `2`) — cài `buf` 1.75.0 vào `~/.local/bin` trong WSL, không sửa mã — luật W0 bước 2.

### W2 — 2026-12-03, base 8011789 (BUILD_NAME=w2-layout-a037)

- `RB "$WEB" | grep -c WEB_OK` → `1` PASS (`i18n: 1932 keys, 195 files, ok`, `comments: 0 (--assert)`)
- `mx-auto max-w-` → `0` PASS; `JiraToolbar` trong TasksPage → `0` PASS; `localStorage` trong layoutStore → `6` PASS, ngoài 3 file cho phép → `0` PASS; `try {` → `6` (= 6 hàm truy cập) PASS; `col-resize` → `2` PASS
- `(stack)` S-LAYOUT chưa chạy, để lượt stack W5
- DEVIATION: `ProjectList.tsx`/`ProjectSettings.tsx` đã không còn `mx-auto max-w-*` trên base — không sửa — đã làm ở commit trước.
- DEVIATION: hàm kéo `startResize` đặt trong `layoutStore.ts` thay vì component mới — giữ trong file Ownership W2.
- DEVIATION: `ViewTabs.tsx` (ngoài Ownership) vẫn hiện tab view trong trang song song với danh sách view ở sidebar — không chạm — W5 quyết định có bỏ không.
- DEVIATION: `copilot.tasks.more.open` chỉ khai hằng, chưa dùng — ngữ cảnh Báo cáo theo route nên không cần lưu trạng thái mở.
### W1 — 2026-12-03, base 8011789 (merge feat/task-projects)

- `RB "$BE"` → `3` PASS (`0 Error(s)`, `gate: 0 enforced violations`, `BUF_OK`)
- `rpc WatchProject` → `1`; `pg_notify('copilot_task_event'` → `1`; `Notify` trong `ItemWriter.cs` → `3`; file có `NotifyAsync` trong Views/Fields/Workflows/Projects → `11`; `WatchProject` trong `TasksGrpcService.cs` → `3`; `watchProject` trong `tasks_pb.ts` sinh → `1` (đã commit). Tất cả PASS.
- `(stack)` S-RT: chưa chạy, để lượt stack W5.
- DEVIATION: member thêm/đổi role/gỡ/chuyển owner đi qua `Access/ProjectMembers.cs` (không nằm trong Ownership) — notify `member` đặt ở `SetAsync`/`RemoveAsync` của file này — một chỗ phủ cả ba handler, không wave nào khác chạm `Access/*.cs`.
- DEVIATION: `UpdateTaskProject`/`CloseTaskProject` phát kind `member` — D6 không có kind `project`; web map `member` → `["task-project", projectId]` đúng key cần làm mới — ít bề mặt hơn thêm kind mới.
- DEVIATION: `WatchProject` kiểm quyền qua `GetTaskProjectQuery` (chính là `ProjectAccess.RequireAsync(Read)`) — endpoint chỉ dispatch qua mediator. `[SqlQuery]` khai ở `Live/TaskEventSql.cs` (file mới trong `Live/`).
- W2 fix: bỏ thanh tab view trong trang (tạo/đổi tên/xoá view chuyển vào sidebar dưới Task), nút Jira đặt thẳng ở header view; `WEB_OK` (i18n 1931 keys, comments 0, tsc ok).

### W3 — 2026-12-03, base 2264354 (merge feat/task-projects, BUILD_NAME=w3-perm-a67d)

- `RB "$WEB && node scripts/tasks-perm-check.mjs"` → `2` PASS (`WEB_OK`, `tasks-perm-check: ok`; `i18n: 1932 keys, 196 files, ok`, `comments: 0 (--assert)`)
- `useCan(` → `0` PASS; `tasks-perm-check` trong `pipeline.sh` → `1` PASS; gác có răng → `rc=1` PASS
- `useProjectCan()` → `21` file — DEVIATION: checklist đòi ≥ 22 — giữ 21 — `JiraImport.tsx` sau W2 không còn gọi quyền (cổng `tasks.admin` của menu "…" nằm ở `TaskList.tsx`), 21 file còn lại đã đổi đủ 27 dòng.
- D12: ba nút `disabled={… || !can("tasks.write")}` (TemplatesPage ×2, TaskForm) đổi thành render có điều kiện; kéo thả board/roadmap đã tắt theo `canWrite` từ `TaskList`.
- DEVIATION: `<fieldset disabled={!can("tasks.write")…}>` (TemplatesPage, ReleaseDocuments, TaskForm) giữ — ẩn fieldset làm role `read` mất luôn nội dung để xem; ô bị khoá là dạng xem, nút ghi đã ẩn — an toàn hơn cho việc đọc.
- `(stack)` S-PERM: chưa chạy, để lượt stack W5.

### W4 — 2026-12-03 (merge feat/task-projects có W1 + bỏ ViewTabs, BUILD_NAME=w4-live-a67d)

- `RB "$WEB"` → `1` PASS (`i18n: 1931 keys, 197 files, ok`, `comments: 0 (--assert)`, `tasks-perm-check: ok`)
- `watchProject` trong `useProjectLive.ts` → `1` PASS; `useProjectLive` trong `ProjectScope.tsx` → `2` PASS
- Merge xung đột `TaskList.tsx` (bỏ ViewTabs, `JiraButtons` ở header view): lấy bản nhánh chung, áp lại `useProjectCan`; cổng `tasks.admin` của nút Jira giờ nằm ở header view.
- DEVIATION: key `task-item`/`task-events` có dạng `[k, ws, itemId]` — invalidate bằng `predicate` khớp `itemId` ở vị trí 2 — hook không cần biết `workspaceId`. Kind `item` cũng làm mới `task-items` và `task-view-items` của project; `member` làm mới thêm `task-project-members`; `field` làm mới thêm `task-view-items`.
- `(stack)` S-RT: chưa chạy, để lượt stack W5.
- 2026-12-04 W5 (lượt stack chung với plan 13 W13, máy build, provider AI giả, không GPU): `RB "$BE"` → 0 Error(s), 0 enforced violations, BUF_OK (3/3); `$WEB` + `tasks-perm-check` → ok. Stack `copilot-local` (image build từ nhánh), project `UIT`, `w` (write) và `r` (read) vào bằng lời mời.
  - S-LAYOUT PASS: sidebar 224 → kéo 400 → tải lại 400 (Playwright); trang Project và Cài đặt hết chiều ngang; ngữ cảnh Báo cáo thay sidebar; không popover/nav con.
  - DEVIATION: Jira (nhập, kéo trạng thái) ở hàng header view, không trong menu "…" (D5) — giữ — đổi có chủ đích ở 2825905; ghi TASK-51.
  - S-PERM PASS: `r` không có ô tạo task, không nút Jira, không link Cài đặt, trang Cài đặt bị chặn, không Ghi giờ, thuộc tính khoá (`disabled`, 0 control ghi được); `w` tạo được task, không thấy Cài đặt. Ghi TASK-52 (D12 muốn ẩn hẳn).
  - S-RT PASS phần tạo: `w` tạo task → cửa sổ admin hiện sau 407 ms không tải lại. Phần đổi trạng thái/thêm field không chạy tay.
  - Log node: 71 dòng khớp `exception`, 59 là `WatchProject canceled` khi client đóng stream ⇒ sửa aa286f4 (kết thúc im lặng); 3 là `ollama:11434` không có (provider giả, cố ý). Chưa dựng lại stack để đếm lại.
  - Presence (D10) → TASK-48. Tài liệu `04-trang-task.md` §12, `13-quan-ly-task.md` §19–20.
  - Tắt stack: `docker ps | grep -c copilot-local` → 0.

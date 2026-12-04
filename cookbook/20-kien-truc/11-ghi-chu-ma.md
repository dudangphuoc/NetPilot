# 20/11 — Ghi chú mã

Những điều về mã không đọc ra được từ chính mã và chưa có ở trang khác: bẫy, giới hạn và lý do của chúng, chỗ giao thức
khác thường. Mã không còn comment, nên đọc trang này trước khi sửa các kiểu được nêu tên. Quyết định nằm ở
[sổ quyết định](../00-tong-quan/03-quyet-dinh.md); trang này không lặp lại.

## Kênh và MCP

- `McpEndpoint` (`POST /mcp/hooks/{app}`): lưu xong trả `{}`, tức không kèm quyết định nào, để hook `type: http`
  của Claude Code không bao giờ chặn câu hỏi hay câu trả lời của app.
- `McpEndpoint` / `McpRpc`: phiên không có hoặc đã đóng trả **HTTP 404**, không phải lỗi JSON-RPC. Streamable HTTP
  quy định client gặp 404 thì mở phiên mới.
- `McpRpc`: tool không có tham số vẫn khai `inputSchema` là object rỗng, vì MCP bắt buộc schema kiểu object. Kết quả
  tool là chuỗi JSON thì gửi dạng text thuần; kiểu khác thì gửi JSON của nó.
- `McpSessions`: id phiên là `<run id>.<client>`. Run chỉ được ghi ở lời gọi tool đầu tiên, nên client chỉ
  `initialize` (mỗi lần khởi động, mỗi lần nối lại) không để lại gì. Hệ quả: `DELETE` một phiên chưa gọi tool không có
  gì để đóng.
- `McpSessions`: sự kiện ghi ở seq kế tiếp; hai lời gọi tranh cùng một seq thì lời gọi thua thử lại với seq sau.
- `McpSessions`: phiên của user khác, của workspace khác hoặc đã đóng đều trả "không tìm thấy". Nhờ vậy key giới hạn
  một workspace không chạm được phiên ở workspace khác.
- `SpaHosting`: `index.html` của Chat và Admin luôn có `Cache-Control: no-cache` để bản deploy mới tới trình duyệt
  đang mở ngay. Asset có hash trong tên vẫn cache lâu.
- `OpsGrpcService`: `/tmp/wg-status` chứa output `wg show wg0 latest-handshakes` (peer, giây unix) do entrypoint của
  container ghi. Server chỉ đọc file này, không gọi `wg`.
- `AuthRateLimit`: vượt giới hạn trả gRPC `RESOURCE_EXHAUSTED`, reason `AUTH_RATE_LIMITED`. `Register`,
  `RequestPasswordReset`, `ResendVerification` mỗi lệnh 5 lần/giờ/IP; `Login`, `ResetPassword`, `VerifyEmail` dùng
  **chung** một hạn 30 lần / 10 phút / IP. Bộ đếm nằm trong RAM của từng node.

## Dữ liệu, run và hàng đợi

- `ScriptRunner`: checksum migration (`v2:` + SHA-256) tính trên SQL đã bỏ comment (trừ phần trong chuỗi và dollar
  quote) và gộp khoảng trắng. Sửa comment hoặc thụt dòng của migration đã chạy không làm lệch checksum; sửa câu lệnh
  thì `copilot db apply` dừng với lỗi checksum mismatch. Dòng trong `platform.migrations` còn checksum cũ (SHA-256
  của văn bản thô) được nâng lên `v2:` ở lần apply kế tiếp, nếu file chưa đổi.
- `PostgresRunStore.Load`: seq tiếp theo lấy sau sự kiện cuối đã lưu, không lấy từ checkpoint. Sự kiện có thể được
  ghi sau checkpoint cuối; lấy theo checkpoint thì resume sẽ ghi đè chúng.
- `RemoteNews`: khi node khác lưu sự kiện, follower nhận một mục giả có seq lớn hơn mọi seq thật. Follower thấy mục
  này thì đọc log trong DB, không phát nó cho client.
- `GetRun`: mỗi lần trả tối đa 1000 sự kiện (`ListEvents.sql`); client đọc tiếp bằng `after_seq`.
- `RunQueuePoller`: lúc khởi động đánh `failed` mọi job node này còn giữ, rồi mới nhận việc mỗi 3 s.
- `ReplayRun`: bước model thứ `step` ứng với một trong `run.Step` tin assistant **cuối** của thread; các tin assistant
  trước đó là lịch sử của lượt khác.
- `AuditLog`: trong lệnh, truyền `IWriteSession` để audit commit cùng thay đổi. Ngoài lệnh dùng overload riêng (kết nối
  riêng, cố gắng hết sức): ghi audit hỏng không làm hỏng lời gọi.
- `UsageRecorder`: ghi `llm.usage` cũng theo kiểu cố gắng hết sức; ghi usage lỗi không làm hỏng lời gọi model.
- `[SqlQuery]`: tham số C# là từ khoá viết `@event` làm `SqlGenerator` sinh mã hỏng (hàng chục lỗi CS ở file `.g.cs`);
  đặt tên khác (`eventName` ↔ `@event_name`). Tên chứa `GitHub` thành `git_hub`: viết `github…`.
- Token OAuth xoay vòng (GitHub user token): nhà cung cấp huỷ refresh token cũ ngay khi cấp mới, nên làm mới và ghi phải ở
  scope/`IWriteSession` riêng, commit ngay, khoá dòng `FOR UPDATE` theo user (`UserTokens.RefreshAsync`); ghi trong transaction lệnh thì lệnh lỗi rollback mất token mới.
- `[SqlQuery]` `:many`/`:one` luôn dựng record qua constructor dài nhất; `Task<List<Guid>>` không sinh được. Danh sách
  id cần record một trường (`QualityWorkspaceRow(Guid WorkspaceId)`); một giá trị thì dùng `:scalar`.
- `WriteSession.CommitAsync`: Npgsql coi transaction commit lỗi (ví dụ constraint `DEFERRED`) là đã xong; `RollbackAsync` sau
  đó ném `This NpgsqlTransaction has completed` và che lỗi gốc. Commit nay luôn bỏ transaction trong `finally`.
- `IAfterRollback` (`AfterRollbackQueue`, chạy trong `UnitOfWorkBehavior` sau rollback, kể cả commit lỗi): dọn tác dụng ngoài DB
  đã ghi ở scope/kết nối khác (file PDF của `PdfTaskExporter` ghi qua `FileStore` scope riêng). Việc dọn lỗi chỉ log, không che lỗi lệnh.

## Danh tính

- `LoginOutcome`: đăng nhập sai trả về giá trị, không ném exception. Exception làm rollback transaction, và bộ đếm sai
  mật khẩu (khoá 15 phút) sẽ mất theo.
- `ResetPassword`: đặt mật khẩu qua link còn coi email là đã xác minh (link đã tới hộp thư), mở khoá tài khoản và
  đăng xuất mọi phiên.
- `DeleteUser`: người dùng đã có run, thread hoặc file bị từ chối với `IAM_USER_HAS_DATA`; khi đó vô hiệu hoá thay vì
  xoá. Instance admin không tự xoá hay tự vô hiệu hoá chính mình được.

## Provider và connector

- `ByokChatClient`: chỉ chuyển sang connection kế tiếp khi lỗi là `PROVIDER_UNAVAILABLE`, `RATE_LIMITED` hoặc
  `PROVIDER_BAD_RESPONSE` **và** chưa phát update nào ra stream. Đã stream một phần thì lỗi đi thẳng lên, không trộn hai câu
  trả lời; key sai hay lỗi khác cũng đi thẳng lên.
- `AnthropicRequest`: các lượt liên tiếp cùng vai được gộp, vì Messages API đòi user/assistant xen kẽ. Kết quả tool
  thành block `tool_result` trong lượt user.
- `AnthropicStreamState` / `DeepSeekStreamState`: tool call chỉ phát khi đủ tham số. Với Anthropic là lúc block
  dừng; với DeepSeek, `tool_calls` gom theo `index` và phát khi stream kết thúc.
- `GitHubDeviceFlow`: làm mới token cần client secret của GitHub App (GitHub bắt buộc). App không bật hạn token thì
  không có refresh token và không có thời điểm hết hạn.
- `PollGitHubLogin`: poll sớm hơn `interval` trả `Pending` mà không gọi GitHub. GitHub trả `slow_down` thì
  `interval` cộng thêm 5 s.

## Harness và MAF runner

- `ToolInvoker`: tool quá hạn → `TOOL_TIMEOUT`, tool ném lỗi → `TOOL_FAILED`. Hai mã này không ném exception mà thành
  kết quả lỗi gửi lại cho model; `AgentLoop` và server MCP dùng chung.
- `AgentLoop.Tools`: tool server read-only đã được cho phép chạy song song, nhưng mỗi lời gọi giữ chỗ của nó. Sự kiện
  và tool message vẫn theo đúng thứ tự model đã gọi.
- `PluginLoader` (MAF runner): `Copilot.Maf.Sdk` và MAF lấy từ runner, plugin và runner dùng chung một bản. Factory
  chỉ được nhận khi tham số đúng là kiểu `MafAgentContext` của runner, nên plugin không mang bản riêng của hai
  assembly này.
- `RunnerCallbacks`: token gọi ngược chỉ sống trong một lượt của một run và bị xoá khi lượt kết thúc. Token lạ hoặc
  đã hết trả `PLUGIN_TOKEN_INVALID`.

## CodeGate

- `Finding.Key` không chứa đường dẫn, nên di chuyển file không làm baseline mất hiệu lực.
- `ModuleGraph`: một lời gọi được coi là gọi SQL của module khác khi gọi trên biến `db.` hoặc trên
  `IReadSession` / `IWriteSession` đã resolve. Các `.XxxAsync(` khác trùng tên (vd. client gRPC) không tính.
- `ModuleGraph` lấy key module từ đoạn đầu sau `Copilot.Modules.`, nên `Copilot.Modules.Tasks.History` được tính là
  module `tasks`: gọi SQL của lõi (`FindPersonByUserAsync`, `GetItemAsync`) không bị `CPARCH002`.
- `CPSQL020` đọc `FROM <x>.<y>` cả trong `IS [NOT] DISTINCT FROM alias.cột`, coi `alias` là schema (cột không null ở một vế: `COALESCE(a, 0) <> b`). So hai cột có thể
  null bằng `(a = b OR (a IS NULL AND b IS NULL))`; so với tham số (`@p`) thì không sao.
- `CPSLN001`: mọi `*.csproj` phải có trong `Copilot.slnx` và slnx không trỏ file không tồn tại (trừ `tools/prototypes/**`,
  `.claude/**`). Danh sách lấy từ `git ls-files`; không có `.git` (CI rsync `--exclude .git`) thì quét thư mục, bỏ
  `bin/`, `obj/`, `node_modules/` — khi đó csproj chưa track cũng bị tính.
- `strip-comments.mjs` phải duyệt cả token (`getChildren`), không chỉ node (`forEachChild`): comment đứng trước `}` của
  khối rỗng (`catch { /* … */ }`) nằm trong trivia của token đóng ngoặc, không thuộc node nào.
- Module cần đọc bảng của module khác: gọi hàm SQL sinh của module đó (vd. `GetMemberRoleAsync` của Identity) bị
  `CPARCH002`; viết query riêng trong thư mục mang tên schema đích (`Tasks/Sql/Iam/IsWorkspaceMember.sql`) thì qua
  `CPSQL020`. Một query chỉ được chạm một schema ngoài schema của thư mục: tách phần đọc `tasks.*` ra file khác.
  Ví dụ: truy vấn project tách khỏi `iam.workspaces`; `kind` của workspace kiểm bằng `Sql/Iam/ProjectWorkspaceKind.sql` riêng.
- Worker task quét mọi workspace còn sống (`Projects/TaskWorkspaces`), nên kịch bản worker chạy tới khi rảnh thay vì mong
  đúng một lượt. Bật/tắt task theo workspace đã bỏ (C-63).

## Kịch bản nghiệm thu

- `StubProviders`: hậu tố của key điều khiển lỗi giả: `revoked` → 401, `down` → 503, `ts-slow`, `ts-wrong`,
  `ts-long`, `ts-overload` cho TypeSafe. Câu trả lời nêu key đã dùng, để kịch bản kiểm thứ tự chọn key.
- `StubProviders` (GitHub): lần poll đầu trả pending, lần sau duyệt. Token sống 60 s nên lời gọi đầu tiên buộc phải làm
  mới (grant `refresh_token` trả `ghu_refreshed`).
- `RoleMatrix` giữ bảng quyền theo vai trò 30 giây: kịch bản thêm vai trò/quyền bằng SQL phải gọi
  `f.Get<RoleMatrix>().Invalidate()`, không thì vai trò mới bị coi là không có quyền nào.
- Thêm migration thì tăng số trong `db_migrations_applied` (`IdentityScenarios.cs`).

## Web

- `Conversation` (Chat): run đã xong nhưng câu trả lời chưa vào thread thì ô soạn chờ (dưới một giây). Gửi ngay lúc
  đó, tin mới sẽ treo vào node cuối cũ và rơi sang nhánh phụ.
- `ChatWidget` (Task): mở lại trang thì `ListRuns` tìm run `running`/`suspended` của thread đã lưu và `Resume` từ seq 0
  như app Chat; câu hỏi đã nằm trong thread nên lượt nối lại không vẽ lại bong bóng người dùng. Thread mới tạo lúc gửi
  được đánh dấu đã nối để không mở thêm một luồng `Resume` song song.
- Markdown (Chat và Task): chỉ render `<img>` cho file nội bộ (`/files/<uuid>`); URL ngoài thành link chữ, để câu trả lời
  không tự gửi dữ liệu ra ngoài qua URL ảnh.
- `useLiveRun`: mất mạng thì gọi lại `Resume` từ seq cuối, tối đa 5 lần, chờ `500 ms × 2^n`. Hết 5 lần, lượt chuyển
  `failed` với mã `NETWORK`; run trên server vẫn chạy tiếp.
- `vite.config.ts` (Chat, Admin): build ra thẳng `wwwroot` của server. Khi dev, `npm run dev:chat` / `dev:admin`
  chuyển gRPC-Web tới `COPILOT_API` để cookie phiên vẫn cùng origin.
- `DataFlow` (Admin): poll 5 s, chỉ khi tab đang hiện. Tải đổi sang 0…1 theo thang log (1 lời gọi/phút ≈ 0,2;
  60/phút ≈ 0,75).
- `Landing`: mount lại khi đổi ngôn ngữ để tách từ của tiêu đề và ScrollTrigger được dựng lại. `motion.ts` và `Maker`
  đo lại ScrollTrigger sau khi font, khối trạng thái hoặc phần "Ai làm Copilot" đổi chiều cao.
- `Status` (landing): dưới 50 run trong 24 giờ thì ẩn các ô số run, số lời gọi tool và thời gian chạy trung vị; số nhỏ
  nói lên ít và trông như thổi phồng.
- `errors.ts` (`@copilot/ui`): bản dịch lỗi được tính lúc gọi, không tính lúc nạp module, để theo ngôn ngữ hiện tại.
- `ReleasePage` (Task): release đầu tiên có `range_from` rỗng. `ReleaseCollector` nhận `version`: `from` rỗng mà phiên bản
  đó đã có bản publish thì dùng `range_from` của bản publish mới nhất cùng phiên bản (rỗng = từ đầu), không lấy `range_to`
  của chính nó; web gửi nguyên `rangeFrom` (có thể rỗng), không gửi epoch.
- `Markdown` (Task): chỉ render `<img>` cho file nội bộ (`/files/<uuid>`, `files/<uuid>`, `file:<uuid>`, uuid trần); URL ảnh
  khác thành link chữ `rel="noopener noreferrer"` — review GitHub của người ngoài và release do model soạn có thể nhúng
  ảnh theo dõi (`![](https://x/?d=…)`) làm lộ IP/dữ liệu. `apps/chat` còn lỗi này (BACKLOG).
- `QualityReportHtml` (Quality): `WebUtility.HtmlEncode` đổi ký tự U+00A0–U+00FF thành thực thể số (`ê` → `&#234;`),
  chữ Việt khác giữ nguyên; kịch bản so HTML phải mã hoá chuỗi mong đợi cùng cách.
- `JiraJournalPush` (Jira): body comment gửi Jira cắt còn ≤ 32 000 ký tự kèm `…` (Jira từ chối > 32 767). POST comment/worklog
  nhận 400/403/404/413 là từ chối vĩnh viễn (`JiraPosted.IsPermanent`): ghi `push_error` (`jira <status>: <chi tiết>`) vào
  `tasks.item_comments`/`item_worklogs`, `ListPending*` bỏ qua dòng đó nên outbox không hoãn vô hạn; 401, 429, 5xx vẫn ném
  để outbox thử lại. Ghi `push_error` đi thẳng qua `TasksSql.Mark*SkippedAsync` (chưa có hàm trên `TaskJournal`).
- Jira ảnh trong mô tả: id của node ADF `media` là id Media Services, KHÔNG phải id attachment; chỉ khớp được qua `alt` = tên tệp. Mô tả có ảnh phải được dựng giống nhau ở mọi đường đọc issue (cùng đi qua `JiraAttachmentFetch`), nếu không baseline/remote lệch nhau và mô tả bị kéo/đẩy qua lại. `JiraClientFactory` tắt auto-redirect nên `JiraClient.AttachmentAsync` tự theo redirect (chỉ https hoặc cùng site; Authorization chỉ gửi cho cùng site). `files.files.source` chỉ nhận `upload|generated`; tệp Jira lưu là `upload`. Đẩy mô tả local có `![…](/files/…)` lên Jira vẫn gửi dạng chữ (chưa upload ngược).
- `SaveJiraConnection`: đổi `base_url` (đã chuẩn hoá) bị từ chối `TASKS_JIRA_SITE_CHANGE_HAS_LINKS` khi kết nối đã có
  `links` hoặc một lần đồng bộ đang giữ lease (< 10 phút) — link và cursor cũ trỏ issue của site cũ, `JiraPusher.UpdateAsync`
  sẽ ghi đè issue không liên quan ở site mới. Kết nối chưa có link đổi site được (vẫn phải nhập lại token).
- CLI quản trị (`tools/Copilot.Cli/AdminCommands.cs`) dựng ServiceProvider riêng với `ValidateOnBuild`: thêm dịch vụ cần `ILogger<T>` vào module Identity thì CLI phải có `AddLogging()`, nếu không container node chết lúc bootstrap. Kịch bản không bắt được lỗi này; chỉ stack mới thấy.
- Ô `type="number"` có `min` + `step` (vd. `min=0.02 step=0.25`) làm trình duyệt chặn submit âm thầm với giá trị lệch bước (1.5, ước lượng 1.33 nhập từ Jira). Dùng `step="any"` và tự kiểm trong code.
- Jira không webhook (tài khoản không phải admin Jira): `SaveGlobalJiraConnection` cho phép bỏ webhook secret, lưu secret ngẫu nhiên + `webhook = false`; `poll_minutes` (1–60, mặc định 2, kết nối cũ 15) chặn trên khoảng cách giữa hai lần chạy (`JiraSchedule.NextRun` = sớm hơn giữa cron và now + poll). Lần chạy gia tăng dùng `updated >= "<cursor - 1 phút>"`; JQL hiểu ngày giờ theo múi giờ của tài khoản dịch vụ, nên cursor được đổi sang `timeZone` của `/myself` trước khi định dạng (trước đây lề 1 ngày che lỗi này).
- Jira cursor: `/myself` có `timeZone` mà máy không tìm được (ảnh chiseled thiếu tzdata) thì `JiraQuery.Since` lùi thêm 14 giờ thay vì coi là UTC (múi âm sẽ bỏ sót issue); không có `timeZone` thì dùng UTC. Issue lỗi KHÔNG chặn cursor (issue hỏng vĩnh viễn sẽ ghim cursor và mọi lần chạy đọc lại từ đó; kịch bản `tasks_jira_fix_key_clash_imports_with_new_key`); lỗi nằm trong `error` của run và kéo lại được bằng "Kéo issue theo key". JQL dự án trống + có Jira project key thì mặc định `project = "KEY"`. Kéo theo key (`PullJiraIssues`) đi qua `GET /issue/{key}` với `*navigable` vì chưa biết trường story point của project đích.
- `deploy/node/build.sh` chạy `npm ci` trong container Linux trên chính `web/` đang mount: sau khi build image, `node_modules` của máy dev chứa binding Linux và `vite build` trên máy báo "Cannot find native binding". Chạy lại `npm ci` trên máy.
- App Task: section chi tiết phải luôn là `flex` (kể cả khi đang mở task) thì chỉ cột chi tiết cuộn; widget chat chỉ là cột cố định từ `xl`, dưới đó là ngăn kéo nổi.
- App Task, board sprint (W10a): khi mở task, board thu về `lg:w-80 xl:w-96` (ba cột xếp chồng) để chi tiết còn 480px ở 1024px; khi không mở task board là `flex-1` ba cột ngang. Ngăn kéo chat mặc định **mở** (`copilot.tasks.chat.open` khác `"0"`), nên dưới `xl` nó phủ lên chi tiết ngay lần đầu mở task.
- `ItemRow` thêm `SprintId = null` ở cuối: generator SQL đọc cột theo **tên** (`GetOrdinal("sprint_id")`) với constructor dài nhất, nên mọi `.sql` trả `ItemRow` (`GetItem`, `LockItem`, `ListItems`, `ListItemsByIds`) phải SELECT `sprint_id`, thiếu là lỗi lúc chạy, build không bắt.

- Build từ xa: `tools/remote-build.sh '<script>'` đóng gói file git theo dõi (kể cả chưa commit) gửi sang WSL máy build (`INFRA_SSH`/`INFRA_KEY` trong `deploy/ops.env`), rsync vào `~/w/<tên worktree>` giữ `bin/obj` để build tăng dần. Trên macOS phải tắt metadata (`COPYFILE_DISABLE=1`, `--no-mac-metadata`) nếu không file `._*` làm hỏng build.
- `tools/remote-build.sh` không chép gì về máy: thêm `PackageReference`/`ProjectReference` thì `packages.lock.json` chỉ đổi trên máy build, và rsync lần sau ghi đè lại bản cũ (restore no-op vì `obj/` còn). Lấy về bằng `dotnet restore Copilot.slnx --force-evaluate` rồi tar các `packages.lock.json` qua stdout trong cùng một lệnh.

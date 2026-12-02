# PLAN-tri-thuc-gd3 — Connector nguồn: S3/MinIO, Git qua API, URL/sitemap, API đẩy; lịch cron

## Mục tiêu
Giai đoạn 3 của [20/12](../20-kien-truc/12-tri-thuc-mo-rong.md) §5, §8 (người dùng chốt 2026-12-02): tri thức tự đồng bộ từ nguồn ngoài.
Bốn loại connector (`s3`, `git`, `web`, `push`), mỗi tài liệu có danh tính ngoài (`external_id` + `version`), tài liệu không đổi thì bỏ qua
(không tạo file, không nhúng lại), tài liệu biến mất ở nguồn thì xoá theo (mirror) trừ khi bật "giữ tài liệu đã xoá ở nguồn".
Lịch bằng biểu thức cron 5 trường + múi giờ IANA, nút "Đồng bộ ngay"; worker có lease, xoay vòng theo workspace, chạy song song N việc/node.
Tab mới "Connector" trong Admin → Tri thức. Ghi quyết định **C-55**. Làm trên branch `feat/knowledge-phase1` (PR hiện có); **không commit giữa chừng**
trừ khi phiên chính quyết (message gợi ý ở cuối mỗi wave).

## Khảo sát (số liệu có nguồn)
- Nạp nguồn hiện tại: `Commands/AddSource.cs:16-22` (private + instance_wide loại trừ nhau; instance_wide chỉ quản trị hệ thống; không private thì cần `knowledge.manage`;
  kiểm `KnowledgeStore.Indexable`; `quotas.RequireRoomAsync`; `KnowledgeStore.EnqueueAsync`). Đường dẫn gốc module: `src/Modules/Copilot.Modules.Knowledge/`.
- Xử lý: `Ingestion/SourceProcessor.cs:19-40` (extract → chunk → hạn mức chunk → nhúng chỉ hash mới → gói → `vectors.ReplaceSourceAsync` → đồ thị).
  File đọc bằng `files.GetAsync(s.CreatedBy, s.FileId)` (`SourceProcessor.cs:44`), sandbox `extract_text` chạy dưới `s.CreatedBy` (`:47`); `text/*` và `application/json` đọc thẳng UTF-8 (`:45-46`, nên HTML thô sẽ bị nhúng nguyên thẻ).
- Worker: `Ingestion/KnowledgeWorker.cs:13-51`; claim `Sql/Knowledge/ClaimSource.sql:4-13` (xoay vòng theo số nguồn `processing` của workspace, SKIP LOCKED);
  `FinishSource.sql` đặt `status` theo id không kiểm phiên bản ⇒ đổi `file_id` khi nguồn đang `processing` sẽ bị ghi đè `ready` với nội dung cũ.
  `RequeueSource.sql:3` đã chặn `status <> 'processing'`.
- Bảng `knowledge.sources`: `db/knowledge/202611261500_knowledge.sql:8-26` (`file_id NOT NULL`, `created_by NOT NULL`), thêm `owner_user_id` (`202611271900_scope_and_scale.sql:4`),
  `instance_wide` (`202611290910_instance_scope.sql:4`), `content_hash` (`202612021000_partition_graph.sql:78`). Chưa có `external_id`/`version`/`connector_id`.
- Files: `src/Modules/Copilot.Modules.Files/Storage/FileStore.cs:12` (`MaxBytes` 25 MB), `:14-23` (`SaveAsync(userId, workspaceId, name, mediaType, bytes, source)`), `:40-45` (tên 1–255 ký tự, không `/`, `\`, NUL);
  file thuộc **người dùng**: `Sql/Files/GetFile.sql:4`, `FileInfos.sql:4` lọc `user_id`; `files.source CHECK IN ('upload','generated')` (`db/files/202611261100_files.sql:13`); chưa có hàm xoá file.
  Media type theo đuôi: `Storage/MediaTypes.cs:5-17` (`.md .txt .csv .json .html .pdf .docx .xlsx .pptx` + ảnh, zip).
- Ký S3: `Storage/S3BlobStore.cs:53-72` (`Sign` riêng tư, chuỗi canonical có **query rỗng** ở dòng 61 ⇒ chưa ký được `ListObjectsV2`); khoá ký `:74-80`.
- Bí mật: `src/Framework/Copilot.Security/SecretBox.cs:29` (`Seal(plaintext, owner)`), `:41` (`Open`); store GĐ2 niêm phong theo id store (`db/knowledge/202612030900_knowledge_stores.sql:3`).
- SSRF GĐ2: `Stores/StoreHostGuard.cs:24-32` (phân giải + chặn `PrivateAddress`), `:46-65` (`CreateHandler`: `ConnectCallback` kiểm IP **mỗi lần nối**, `UseProxy = false`),
  mã lỗi cứng `KNOWLEDGE_STORE_HOST` + câu "A workspace store…" (`:73-74`); đăng ký từ `Knowledge:AllowPrivateStoreHosts` (`KnowledgeModule.cs:25`); Development bật (`src/Hosts/Copilot.Server/appsettings.Development.json`).
- Hạn mức: `Ingestion/KnowledgeQuotas.cs:13-19` (`RequireRoomAsync` ném `ResourceExhaustedException("KNOWLEDGE_QUOTA")`), `:21-35` (chunk/gói lúc xử lý).
- API key: `src/Modules/Copilot.Modules.Identity/Access/RequestAuthenticator.cs:12-24` (`Bearer cpk_…` → `user.SignIn(userId, isInstanceAdmin, KeyWorkspaceId)`);
  `Access/WorkspaceAuthorizer.cs:19-22` (key gắn workspace khác ⇒ từ chối; instance admin ⇒ được). `proto/copilot/v1/identity.proto:129-137` (`CreateApiKey(name, key_workspace_id)`).
- gRPC: `src/Channels/Copilot.Channels.Connect/ConnectModule.cs:16-20` (gRPC + gRPC-Web, `MaxReceiveMessageSize` 27 MB); `KnowledgeGrpcService.cs` 153 dòng; proto `proto/copilot/v1/knowledge.proto` 310 dòng, 14 RPC (`:11-32`).
- Quyền: danh mục `src/Modules/Copilot.Modules.Identity/Access/Permissions.cs:9-10` có `knowledge.manage`, `workspace.read`.
- Cron: audit của phiên chính 2026-12-02: `Cronos` 0.13.0 (MIT, không dependency với net6+), spike publish AOT osx-arm64 **0 cảnh báo IL**; `*/15 * * * *` và `0 2 * * 1-5` đúng giờ
  `Asia/Ho_Chi_Minh` khi `InvariantGlobalization=true` (`Directory.Build.props:9`). `CronExpression.Parse` mặc định 5 trường; `GetNextOccurrence(DateTime utc, TimeZoneInfo)` cần `Kind = Utc`.
  Linux đọc IANA từ `/usr/share/zoneinfo`; ảnh node `deploy/node/node.Dockerfile:3-4` (`debian:bookworm-slim`) **chưa có `tzdata`**. Chưa kiểm linux-x64.
- Package: `Directory.Packages.props` (quản lý tập trung, `Qdrant.Client` ở dòng 25), lock file bật (`Directory.Build.props:13` `RestorePackagesWithLockFile`).
- Scenarios: cấu hình lấy cả biến môi trường (`tools/Copilot.Scenarios/RunsFixture.cs:28-30`, `AddEnvironmentVariables`) ⇒ `Knowledge__EmbeddingEndpoint` dùng được;
  fixture không chạy hosted service (chỉ `BuildServiceProvider`, `RunsFixture.cs:47-52`) ⇒ scenario gọi trực tiếp runner/claim. Kịch bản tri thức hiện có 9 (`KnowledgeScenarios.cs:27-38`);
  số migration kỳ vọng 37 (`IdentityScenarios.cs:18`) = `find db -name '*.sql' | wc -l` → `37`. Chế độ server thật: `--server URL --api-key KEY` → `GrpcScenarios.All` (`Program.cs:13`, `ScenarioOptions.cs`).
  CI chạy scenarios với Postgres AGE + Ollama bge-m3 + versitygw S3 (`deploy/ci/pipeline.sh:36-44`). Ảnh Postgres local có sẵn: `docker images` → `copilot/postgres:age`.
- Dữ liệu mẫu `<thư mục tài liệu>`: **không phải repo git** (`git remote -v` → `fatal: not a git repository`); 103 file, 54 `.md`, 25 `.json` (`find … | sed 's/.*\.//' | sort | uniq -c`).
  ⇒ kiểm stack thật bằng **API đẩy**, không bằng connector Git.
- UI: `web/apps/admin-dashboard/src/pages/Knowledge.tsx` 183 dòng, tab ở dòng 14-22 (`sources|search|graph|infra`); thư mục con `pages/knowledge/` (Store*.tsx, Meter, QuotaCard, format.ts).
  Sinh TS: `web/package.json:6` (`npm run gen` = `buf generate ../proto --template buf.gen.yaml`).
- Quyết định cuối trong sổ: C-54 (`cookbook/00-tong-quan/03-quyet-dinh.md:60`) ⇒ GĐ3 là **C-55**.

## QUYẾT ĐỊNH ĐÃ CHỐT
- D1 **Migration** `db/knowledge/202612040900_knowledge_connectors.sql` (không sửa file cũ, không DROP):
  `knowledge.connectors (id uuid PK, workspace_id uuid NOT NULL REFERENCES iam.workspaces, kind text NOT NULL CHECK (kind IN ('s3','git','web','push')),
  scope text NOT NULL CHECK (scope IN ('workspace','private','instance')), name text NOT NULL, config jsonb NOT NULL DEFAULT '{}', secret bytea, key_version int,
  secret_hint text NOT NULL DEFAULT '', cron text NOT NULL DEFAULT '', timezone text NOT NULL DEFAULT 'UTC', enabled bool NOT NULL DEFAULT true,
  keep_deleted bool NOT NULL DEFAULT false, max_documents int NOT NULL DEFAULT 0, owner_user_id uuid REFERENCES iam.users, created_by uuid NOT NULL REFERENCES iam.users,
  next_run_at timestamptz, run_requested_at timestamptz, locked_at timestamptz, lease_id uuid, cursor text NOT NULL DEFAULT '', last_run_id uuid,
  purge bool NOT NULL DEFAULT false, purged_at timestamptz, created_at timestamptz NOT NULL, updated_at timestamptz NOT NULL, deleted_at timestamptz,
  CHECK ((scope = 'private') = (owner_user_id IS NOT NULL)))`;
  index `connectors_workspace (workspace_id) WHERE deleted_at IS NULL`, `connectors_due (next_run_at) WHERE deleted_at IS NULL`, `connectors_purge (deleted_at) WHERE purge AND purged_at IS NULL`.
  `knowledge.connector_runs (id uuid PK, connector_id uuid NOT NULL REFERENCES knowledge.connectors, workspace_id uuid NOT NULL, status text NOT NULL CHECK (status IN ('running','succeeded','partial','failed')),
  trigger text NOT NULL CHECK (trigger IN ('schedule','manual')), cursor text NOT NULL DEFAULT '', added int NOT NULL DEFAULT 0, updated int NOT NULL DEFAULT 0, deleted int NOT NULL DEFAULT 0,
  skipped int NOT NULL DEFAULT 0, failed int NOT NULL DEFAULT 0, error text NOT NULL DEFAULT '', started_at timestamptz NOT NULL, finished_at timestamptz)`; index `(connector_id, started_at DESC)`.
  `ALTER TABLE knowledge.sources ADD COLUMN connector_id uuid REFERENCES knowledge.connectors, ADD COLUMN external_id text, ADD COLUMN version text NOT NULL DEFAULT '',
  ADD COLUMN document_sha256 text NOT NULL DEFAULT ''`; `CREATE UNIQUE INDEX sources_connector_external ON knowledge.sources (workspace_id, connector_id, external_id)
  WHERE deleted_at IS NULL AND connector_id IS NOT NULL`; `CREATE INDEX sources_connector ON knowledge.sources (connector_id) WHERE deleted_at IS NULL AND connector_id IS NOT NULL`.
  Lịch sử chạy giữ 50 lần mới nhất mỗi connector (xoá cũ khi kết thúc lần chạy). `IdentityScenarios.cs:18` đổi `37` → `38`.
- D2 **Luồng tài liệu**: connector không tự nhúng. Mỗi tài liệu mới/đổi → `FileStore.SaveAsync(connector.created_by, workspace_id, fileName, mediaType, bytes, "upload")` →
  hàng `knowledge.sources` (`status = 'queued'`, `connector_id`, `external_id`, `version`, `document_sha256`) → `KnowledgeWorker`/`SourceProcessor` sẵn có (sandbox trích xuất → chunk →
  nhúng → gói → store của workspace). File của mọi nguồn connector thuộc `connector.created_by`, kể cả khi đẩy bằng API của người khác (`sources.created_by = connector.created_by`).
  Phạm vi nguồn theo scope connector: `workspace` → `owner_user_id NULL, instance_wide false`; `private` → `owner_user_id = connector.owner_user_id`; `instance` → `instance_wide true`; `thread_id` luôn NULL.
  Tên: `sources.name` = `external_id` cắt 255 ký tự; tên file = đoạn cuối đường dẫn (provider trả `ConnectorEntry.Name`, hợp lệ theo `FileStore.Validate`); media type = `MediaTypes.Normalize("", Name)`
  (web: theo D11). Tài liệu không `KnowledgeStore.Indexable` → bỏ qua, đếm `skipped`.
- D3 **Bỏ qua cái không đổi** (thứ tự kiểm, áp cho mọi kind gồm push):
  (a) có nguồn cùng `(workspace, connector, external_id)` và `version` bằng nhau → `skipped`, không đọc nội dung;
  (b) đọc nội dung, `sha256` hex bằng `document_sha256` → chỉ cập nhật `version` (`SetSourceVersion`), `skipped`;
  (c) nguồn đang `processing` → không đổi gì, không lưu version (lần chạy sau thử lại), `skipped` (push: `ConflictException("KNOWLEDGE_SOURCE_BUSY")`);
  (d) còn lại: `quotas.RequireRoomAsync` → lưu file mới → `UPDATE … SET file_id, name, media_type, version, document_sha256, status='queued', stage='', error='', chunks=0, entities=0, relations=0,
  locked_at=NULL WHERE … AND status <> 'processing'`; 0 hàng ⇒ xoá file mới, xử lý như (c); 1 hàng ⇒ xoá mềm file cũ (`FileStore.DeleteAsync`), `updated`.
  Nguồn mới: `INSERT … ON CONFLICT (workspace_id, connector_id, external_id) WHERE deleted_at IS NULL AND connector_id IS NOT NULL DO NOTHING` và chỉ khi connector còn (`WHERE EXISTS … deleted_at IS NULL`);
  0 hàng ⇒ xoá file vừa lưu rồi đọc lại và đi nhánh cập nhật. `added`.
- D4 **Mirror**: chỉ khi lần quét kết thúc không ngoại lệ, `ConnectorScan.Truncated = false`, `ConnectorScan.Unchanged = false`. Nguồn của connector có `external_id` không nằm trong tập đã thấy
  (tập gồm cả tài liệu lỗi/bỏ qua) → nếu `keep_deleted = false`: xoá như `DeleteSourceCommand` (xoá mềm hàng, vector, đồ thị, gói) + `FileStore.DeleteAsync`, đếm `deleted`; nếu `true`: giữ nguyên.
  An toàn: quét ra **0 tài liệu** trong khi connector đang có ≥ 1 nguồn ⇒ không xoá gì, run `partial`, lỗi `KNOWLEDGE_CONNECTOR_EMPTY: the source listed no documents; nothing was deleted`.
- D5 **Hợp đồng provider** (Wave 0, thư mục `Connectors/`): `IConnectorSource { string Kind; void Validate(IReadOnlyDictionary<string,string> config, bool hasSecret);
  IReadOnlyList<Uri> Endpoints(IReadOnlyDictionary<string,string> config); IAsyncEnumerable<ConnectorEntry> ScanAsync(ConnectorSession session, ConnectorScan scan, CancellationToken ct); }`.
  `ConnectorEntry(string ExternalId, string Name, string Version, Func<CancellationToken, Task<byte[]>> ReadAsync)`. `ConnectorSession(Guid ConnectorId, Guid WorkspaceId,
  IReadOnlyDictionary<string,string> Config, string Secret, string Cursor, IReadOnlyDictionary<string,string> Versions, IReadOnlySet<string> Extensions, HttpClient Http, ConnectorLimits Limits)`.
  `ConnectorScan` (class): `Cursor` (string, mặc định ""), `Unchanged` (bool), `Truncated` (bool). `ConnectorLimits(int MaxListed, int MaxFileBytes, long MaxArchiveBytes, long MaxExpandedBytes,
  int MaxArchiveEntries, int MaxPages)`. `ConnectorIo.ReadAllAsync(Stream, long limit, CancellationToken)` ném `InvalidOperationException("KNOWLEDGE_CONNECTOR_LIMIT: …")` khi vượt.
  Luật gọi: core gọi `ReadAsync` của entry **trước** khi lấy entry kế (provider stream được, ví dụ tar); sau khi lấy entry kế thì `ReadAsync` cũ không còn hợp lệ.
  Provider ném `InvalidOperationException` với thông điệp bắt đầu bằng mã (`KNOWLEDGE_CONNECTOR_SOURCE:` lỗi nguồn/xác thực, `KNOWLEDGE_CONNECTOR_LIMIT:` vượt giới hạn) hoặc
  `InvalidArgumentException("VALIDATION_FAILED", …)` từ `Validate`. Không đưa bí mật vào thông điệp. Provider **không** tự kiểm host: core tạo `HttpClient` đã gác (D9).
  Đăng ký: `services.AddSingleton<IConnectorSource, …>()` cho `S3ConnectorSource`, `GitConnectorSource`, `WebConnectorSource` (Wave 0 tạo stub + dòng đăng ký); `push` không có provider.
- D6 **Cấu hình theo kind** (`config` là map chuỗi → chuỗi, lưu jsonb qua `KnowledgeJson` source-gen; khoá lạ ⇒ `VALIDATION_FAILED`; mọi kind trừ push nhận `extensions` = danh sách đuôi cách nhau dấu phẩy,
  là tập con của `.md,.txt,.csv,.json,.html,.pdf,.docx,.xlsx,.pptx`, mặc định cả tập):
  `s3`: `endpoint` (http/https, không userinfo, path rỗng hoặc `/`), `bucket` (3–63 ký tự `a-z0-9.-`), `prefix` (tuỳ chọn), `region` (mặc định `us-east-1`), `access_key` (bắt buộc); bí mật = secret key (bắt buộc). Chỉ path-style.
  `git`: `provider` (`github|gitlab|gitea`), `base_url` (mặc định github `https://api.github.com`, gitlab `https://gitlab.com`; gitea bắt buộc), `repo` (`owner/name`; gitlab cho phép nhóm lồng),
  `branch` (mặc định `main`), `path` (thư mục con tuỳ chọn, không `..`); bí mật = token đọc (tuỳ chọn, repo công khai không cần).
  `web`: `url` (http/https, không userinfo), `mode` (`page|sitemap`, mặc định `page`), `max_pages` (1…`Limits.MaxPages`, mặc định 100); không bí mật.
  `push`: không khoá nào, `cron` phải rỗng.
  Đổi `config` của connector đã có ⇒ `cursor = ''`. `kind` và `scope` không đổi được sau khi tạo (`KNOWLEDGE_CONNECTOR_KIND` / `VALIDATION_FAILED`).
- D7 **Bí mật**: `SecretBox.Seal(secret, connectorId)` vào `secret` + `key_version`; `secret_hint` = `…` + 4 ký tự cuối khi bí mật ≥ 12 ký tự, ngắn hơn thì rỗng; API trả `has_secret`, không bao giờ trả bí mật
  (kể cả log, lỗi, run.error). Sửa với ô bí mật rỗng = giữ bí mật cũ.
- D8 **Quyền** (một hàm `ConnectorAccess` dùng cho mọi RPC connector + push):
  scope `workspace` → `auth.RequireAsync(ws, "knowledge.manage")`; scope `private` → người gọi là `owner_user_id` và có `workspace.read` (tạo được bởi mọi thành viên, như AddSource private);
  scope `instance` → `user.IsInstanceAdmin` và `auth.RequireAsync(ws, "knowledge.manage")` (key gắn workspace khác bị chặn bởi `WorkspaceAuthorizer`).
  Connector không nhìn thấy được (private của người khác, instance khi không phải quản trị hệ thống) ⇒ `NotFoundException("KNOWLEDGE_CONNECTOR_NOT_FOUND")`.
  `ListConnectors`: connector `workspace` (nếu có `knowledge.manage`) + `instance` (nếu quản trị hệ thống) + `private` của chính người gọi.
  Push xác thực bằng API key (`Bearer cpk_…`, nên tạo key gắn workspace qua `CreateApiKey(key_workspace_id)`) hoặc phiên đăng nhập; cùng luật quyền.
- D9 **SSRF**: cờ **riêng** `Knowledge:AllowPrivateConnectorHosts` (mặc định `false`; `appsettings.Development.json` `true`; scenarios đặt `true` trong `RunsFixture`).
  `StoreHostGuard` thêm tham số constructor tuỳ chọn `(bool allowPrivate, string code = "KNOWLEDGE_STORE_HOST", string subject = "A workspace store")`; đăng ký thêm một instance cho connector
  với `"KNOWLEDGE_CONNECTOR_HOST"`, `"A connector"` (bọc trong lớp `ConnectorHostGuard` để DI phân biệt). Connector scope `workspace`/`private`: `SaveConnector`/`TestConnector` kiểm
  `Endpoints(config)` qua guard; mỗi lần chạy core dựng `HttpClient` từ `guard.CreateHandler()` (ghim IP mỗi lần nối, redirect cũng qua `ConnectCallback`, `UseProxy = false`).
  Scope `instance`: không chặn (như store dùng chung GĐ2), handler `SocketsHttpHandler { UseProxy = false }`. Cả hai: `AllowAutoRedirect = true`, `MaxAutomaticRedirections = 5`,
  `AutomaticDecompression = None`, `Timeout = 2 phút`, header `User-Agent: Copilot-Knowledge/1.0`. Lỗi guard bọc trong `HttpRequestException` được core gỡ ra để run.error có mã `KNOWLEDGE_CONNECTOR_HOST`.
- D10 **Lịch**: `Cronos` 0.13.0 (`Directory.Packages.props` + `PackageReference` trong `Copilot.Modules.Knowledge.csproj`); không tự viết parser. `ConnectorSchedule.Next(cron, tz, DateTime utc)`:
  `CronExpression.Parse(cron)` (5 trường) + `TimeZoneInfo.FindSystemTimeZoneById(tz)` + `GetNextOccurrence(utc /* Kind Utc */, zone)`. Lỗi cú pháp/múi giờ ⇒ `InvalidArgumentException("KNOWLEDGE_CONNECTOR_CRON", …)`.
  Khoảng cách giữa hai lần kế tiếp trong 10 lần đầu < `Knowledge:ConnectorMinIntervalMinutes` (mặc định 5) ⇒ cùng lỗi. `cron` rỗng = chỉ chạy tay; `next_run_at = NULL`.
  Lưu/sửa cron hoặc tz ⇒ `next_run_at = Next(now)`; kết thúc lần chạy ⇒ `next_run_at = Next(finished_at)`. `deploy/node/node.Dockerfile` thêm `tzdata` vào `apt-get install`.
- D11 **Worker** `ConnectorWorker` (hosted, mọi node): `Knowledge:ConnectorWorkers` vòng song song (mặc định 2), tick 5 s. Claim (một transaction, khoá tư vấn như `AcquireClaimLock`):
  connector `deleted_at IS NULL AND kind <> 'push' AND ((enabled AND next_run_at <= now) OR run_requested_at IS NOT NULL) AND (locked_at IS NULL OR locked_at < now - 10 phút)`,
  chỉ workspace có ít hơn `Knowledge:ConnectorWorkspaceConcurrency` (mặc định 1) connector đang chạy, ưu tiên workspace ít việc đang chạy rồi `coalesce(run_requested_at, next_run_at)` cũ nhất,
  `FOR UPDATE SKIP LOCKED LIMIT 1` → `locked_at = now, lease_id = new`; đóng các run `running` cũ của connector thành `failed` (`KNOWLEDGE_CONNECTOR_INTERRUPTED`), tạo run mới
  (`trigger = manual` khi `run_requested_at` có giá trị). Nhịp giữ lease: sau mỗi tài liệu và mỗi 60 s (`HoldConnectorLease … WHERE lease_id = @lease AND deleted_at IS NULL`);
  0 hàng ⇒ huỷ lần chạy (mất lease hoặc connector bị xoá), run `failed`. Kết thúc (khớp lease): cập nhật run, `last_run_id`, `cursor` (chỉ khi `succeeded`), `next_run_at`,
  `run_requested_at = NULL` chỉ khi `run_requested_at <= started_at`, `locked_at = NULL`, `lease_id = NULL`.
- D12 **Trạng thái và giới hạn mỗi lần chạy**: `succeeded` (quét đủ, không lỗi tài liệu), `partial` (có tài liệu lỗi, chạm giới hạn, hoặc D4 an toàn), `failed` (ngoại lệ khi quét, hạn mức, mất lease).
  Số tài liệu **mới + đổi** mỗi lần ≤ `max_documents` của connector (0 = mặc định), trần `Knowledge:ConnectorMaxDocuments` (mặc định 1000); chạm thì dừng, `Truncated`, lỗi
  `KNOWLEDGE_CONNECTOR_LIMIT: reached N documents; the rest syncs on the next run`. `ConnectorLimits` từ cấu hình: `MaxListed` `Knowledge:ConnectorMaxListed` 50000,
  `MaxFileBytes` = `FileStore.MaxBytes`, `MaxArchiveBytes` `Knowledge:ConnectorMaxArchiveMb` 100 MB, `MaxExpandedBytes` `Knowledge:ConnectorMaxExpandedMb` 1024 MB,
  `MaxArchiveEntries` `Knowledge:ConnectorMaxArchiveEntries` 20000, `MaxPages` `Knowledge:ConnectorMaxPages` 500. `run.error` ≤ 500 ký tự, gồm tối đa 3 `external_id` lỗi đầu tiên + lý do.
- D13 **Hạn mức** (`KnowledgeQuotas` GĐ2): kiểm `RequireRoomAsync` trước mỗi tài liệu mới/đổi (D3 d); hết hạn mức ⇒ run dừng `failed`, `error` = thông điệp `KNOWLEDGE_QUOTA …`, không mirror.
  Push: ném lại `ResourceExhaustedException("KNOWLEDGE_QUOTA")`. Hạn mức chunk/gói lúc xử lý giữ như GĐ2 (nguồn `failed`).
- D14 **Xoá connector**: `DeleteConnector(keep_sources)`. `keep_sources = true` ⇒ một SQL tách nguồn (`connector_id = NULL`, giữ `external_id`/`version`) rồi `deleted_at`.
  `false` (mặc định) ⇒ `deleted_at = now, purge = true`; `ConnectorWorker` mỗi tick nhận một connector cần dọn (lease như D11, chỉ khi không có lần chạy giữ lease), xoá tối đa 200 nguồn/lượt
  theo đường D4 (kể cả file), lặp tới khi một lượt không còn nguồn thì `purged_at = now`. Đang chạy thì lần chạy tự huỷ ở nhịp lease kế tiếp (D11).
- D15 **Git**: tải tarball nhánh qua HTTP, không cài git. Phiên bản lần đồng bộ = commit SHA đầu nhánh (`scan.Cursor`); bằng `session.Cursor` (cursor chỉ lưu khi run `succeeded`) ⇒
  `scan.Unchanged = true`, không tải tarball, run `succeeded` với mọi bộ đếm 0. Phiên bản tài liệu = `sha256:` + sha256 hex nội dung. Giải nén trong bộ nhớ theo luồng (`GZipStream` + `System.Formats.Tar.TarReader`),
  không ghi đĩa: tải nén ≤ `MaxArchiveBytes`, tổng giải nén ≤ `MaxExpandedBytes`, số entry ≤ `MaxArchiveEntries` (vượt ⇒ `KNOWLEDGE_CONNECTOR_LIMIT`, run `failed`); chỉ entry file thường
  (bỏ symlink, hardlink, thiết bị, thư mục, pax/global header); bỏ đoạn đầu (thư mục gốc của tarball); từ chối đường dẫn tuyệt đối, có `..`, `\`, NUL, đoạn rỗng; lọc `path` và `extensions`;
  file > `MaxFileBytes` vẫn được yield nhưng `ReadAsync` ném `KNOWLEDGE_CONNECTOR_LIMIT` (core đếm `failed`).
- D16 **S3**: `ListObjectsV2` (path-style, phân trang `continuation-token`, `max-keys` 1000), bỏ key kết thúc `/`, lọc `extensions`; `Version` = ETag bỏ dấu nháy; `ReadAsync` = GET object ≤ `MaxFileBytes`.
  Ký SigV4 tách thành `src/Modules/Copilot.Modules.Files/Storage/S3Signer.cs` (public static, có query chuẩn hoá: sắp xếp theo khoá, mã hoá RFC 3986); `S3BlobStore` dùng lại. Chủ file: Wave 2a.
  Parse XML bằng `XmlReader` (`DtdProcessing.Prohibit`, `XmlResolver = null`), không `XmlSerializer`.
- D17 **Web**: `page` = một URL; `sitemap` = sitemap.xml hoặc sitemap index (đi một tầng), chỉ URL cùng scheme+host với `url`, tối đa `max_pages` (vượt ⇒ `Truncated`). Parse như D16 (cấm DTD).
  Mỗi trang: GET có điều kiện từ `session.Versions` (`etag:<giá trị>` ⇒ `If-None-Match`; `lm:<giá trị>` ⇒ `If-Modified-Since`); 304 ⇒ yield `Version` cũ (core bỏ qua). 200 ⇒ `Version` =
  `etag:`+ETag, không có thì `lm:`+Last-Modified, không có thì `sha256:`+hash thân. Chỉ nhận `text/html` (chuyển sang văn bản thuần: bỏ `script/style/noscript`, thẻ khối → xuống dòng, bỏ thẻ,
  `WebUtility.HtmlDecode`, gộp dấu cách và dòng trống liên tiếp; Regex source-gen), `text/plain`, `text/markdown`, `application/pdf`; loại khác bỏ qua (không yield). HTML lưu thành `<slug>.txt` (`text/plain`), slug từ path URL
  (`a-z0-9-`, ≤ 80, rỗng ⇒ `index`). `ExternalId` = URL tuyệt đối bỏ fragment. Không đọc robots.txt.
- D18 **API đẩy**: `UpsertDocument(workspace_id, connector_id, external_id, version, name, media_type, content)` chỉ cho connector kind `push`; `external_id` 1–512 ký tự, `version` 1–200 ký tự,
  `name` theo `FileStore.Validate`, `content` ≤ 25 MB (`FileStore.MaxBytes`); kết quả `added|updated|unchanged` (D3; `unchanged` gồm cả trường hợp b). `DeleteDocument(workspace_id, connector_id, external_id)`
  → `deleted` true/false, cùng đường xoá D4. Push không tạo `connector_runs`. `RunConnector` trên push ⇒ `VALIDATION_FAILED`.
- D19 **Proto** viết ở Wave 0 (nguyên văn ở prompt W0): 8 RPC `ListConnectors, SaveConnector, DeleteConnector, TestConnector, RunConnector, ListConnectorRuns, UpsertDocument, DeleteDocument`;
  `KnowledgeSource` thêm `connector_id = 16`, `external_id = 17`, `version = 18`, `connector_name = 19`. Xem trước 3 lần chạy kế nằm trong `TestConnector` (`schedule_only = true` ⇒ chỉ kiểm cron/tz,
  trả `next_runs`), không thêm RPC thứ 9. `TestConnector` không gọi `ReadAsync`, lấy tối đa 5 entry làm mẫu; lỗi mạng/xác thực ⇒ `ok = false`, message chung
  `KNOWLEDGE_CONNECTOR_SOURCE: cannot reach or read the source` (chi tiết chỉ ghi log); lỗi `VALIDATION_FAILED`/`KNOWLEDGE_CONNECTOR_HOST`/`KNOWLEDGE_CONNECTOR_CRON` trả mã + thông điệp.
- D20 **Mã lỗi** (`KNOWLEDGE_…`): `CONNECTOR_NOT_FOUND`, `CONNECTOR_KIND`, `CONNECTOR_CRON`, `CONNECTOR_HOST`, `CONNECTOR_SOURCE`, `CONNECTOR_LIMIT`, `CONNECTOR_EMPTY`, `CONNECTOR_INTERRUPTED`,
  cộng `SOURCE_BUSY`, `QUOTA` sẵn có.
- D21 **UI**: tab thứ năm "Connector" trong trang Tri thức (`pages/knowledge/ConnectorTab.tsx` + file con): danh sách (tên, kind, phạm vi, lịch, lần chạy kế, trạng thái + bộ đếm lần cuối, số tài liệu,
  nút Đồng bộ ngay / Kiểm tra / Sửa / Lịch sử / Xoá); form theo kind (D6; ô bí mật dạng password, sửa để trống = giữ); ô cron + mẫu nhanh ("Thủ công" = rỗng, "Mỗi giờ" `0 * * * *`,
  "Hằng ngày 2:00" `0 2 * * *`) + múi giờ (mặc định múi giờ của người dùng trong phiên, không có thì `Asia/Ho_Chi_Minh`) + xem trước 3 lần chạy kế (gọi `testConnector` `schedule_only`, trễ 400 ms);
  push: hiện id connector, tên RPC và hướng dẫn tạo API key gắn workspace. Xoá: hộp xác nhận có ô "Giữ tài liệu thành nguồn thường". Lịch sử: 20 lần gần nhất. Có lần chạy đang chạy ⇒ tự làm mới 3 s.
  Tab Nguồn thêm cột "Nguồn": `connector_name` + `external_id` (cắt ngắn, `title` đầy đủ) hoặc "Tải lên". Phạm vi chọn theo quyền (D8). Màn 390 px không cuộn ngang. Chuỗi `t()` tiếng Việt + bản EN.
- D22 **Scenarios**: server HTTP giả trong `tools/Copilot.Scenarios` (`FakeHttpServer` dùng `HttpListener` trên `127.0.0.1`, cổng trống) cho S3 list/get, tarball Git, sitemap; không dùng mạng ngoài,
  không MinIO. Embedding giả: `Knowledge__EmbeddingEndpoint` trỏ server giả (mục Lệnh chung). Kịch bản provider (W2) gọi thẳng `ScanAsync`; kịch bản đầu-cuối Git (W1) chạy qua runner,
  chỉ PASS sau khi gộp W2b.
- D23 **Kiểm dữ liệu thật**: qua **API đẩy** với `<thư mục tài liệu>` (không phải repo git): kịch bản chế độ server `knowledge_push_folder_real_stack` (cờ mới `--knowledge-dir`)
  tạo connector push, đẩy mọi `.md` (external_id = đường dẫn tương đối, version = sha256), đẩy lại ⇒ toàn bộ `unchanged`, chờ nguồn `ready`, tìm thử có kết quả, xoá connector (`keep_sources = false`) trong `finally`.
- D24 Ghi **C-55** và cập nhật tài liệu (Wave 4).

## Luật xử lý mơ hồ
Chọn theo *an toàn hơn > tiện hơn*, *đo được > suy diễn*, *ít bề mặt công khai > nhiều*; làm tiếp; ghi một dòng `DEVIATION` vào RUN-LOG. Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug
- Xoá tay một nguồn của connector trong tab Nguồn: lần đồng bộ sau nạp lại (muốn loại hẳn thì sửa `prefix`/`path`/`extensions` của connector).
- File của nguồn connector thuộc `connector.created_by`; người tạo rời workspace vẫn là chủ file. Không chuyển chủ.
- Nguồn đang `processing` khi nguồn ngoài đổi: lần chạy đó bỏ qua, lần sau cập nhật (push trả `KNOWLEDGE_SOURCE_BUSY`, client thử lại).
- Connector `instance` không bị chặn địa chỉ nội bộ (quản trị hệ thống được tin, như store dùng chung GĐ2).
- Web không đọc robots.txt, không hỗ trợ trang cần đăng nhập; S3 chỉ path-style; Git chỉ một nhánh, không submodule, không LFS.
- Tarball Git được tải lại toàn bộ khi commit đổi (không diff theo commit); tài liệu không đổi vẫn bỏ qua theo hash.
- Push không có lịch sử chạy; số tài liệu của connector push xem ở `documents`.
- Blob của file đã xoá mềm (S3) chỉ bị xoá khi `FileStore.DeleteAsync` chạy; file cũ từ trước GĐ3 không dọn.
- Lịch dùng giờ của node; lệch đồng hồ giữa node chỉ làm lệch giờ chạy, lease vẫn đúng.

## Ownership (file độc quyền theo wave)
Đường dẫn tắt: `K/` = `src/Modules/Copilot.Modules.Knowledge/`, `S/` = `tools/Copilot.Scenarios/`.

| Wave | File |
|---|---|
| W0 (phiên chính) | `proto/copilot/v1/knowledge.proto`, `web/packages/client/src/gen/**`, `K/Connectors/{IConnectorSource,ConnectorEntry,ConnectorSession,ConnectorScan,ConnectorLimits,ConnectorKinds,ConnectorIo}.cs`, stub `K/Connectors/S3/S3ConnectorSource.cs`, `K/Connectors/Git/GitConnectorSource.cs`, `K/Connectors/Web/WebConnectorSource.cs`, `K/KnowledgeModule.cs` (3 dòng đăng ký), `S/FakeHttpServer.cs`, `S/FakeResponse.cs`, `S/FakeArchive.cs`, stub `S/KnowledgeScenarios.ConnectorS3.cs`, `S/KnowledgeScenarios.ConnectorGit.cs`, `S/KnowledgeScenarios.ConnectorWeb.cs`, `S/KnowledgeScenarios.cs` (3 dòng `foreach`) |
| W1 core | `db/knowledge/202612040900_knowledge_connectors.sql`, `K/**` trừ 7 file hợp đồng W0 và `K/Connectors/{S3,Git,Web}/**` (được sửa hợp đồng nếu thật cần — ghi DEVIATION), `src/Modules/Copilot.Modules.Files/Storage/FileStore.cs`, `src/Modules/Copilot.Modules.Files/Sql/Files/DeleteFile.sql` (mới), `src/Modules/Copilot.Modules.Files/Persistence/FilesSql.cs`, `src/Channels/Copilot.Channels.Connect/KnowledgeGrpcService.cs`, `Directory.Packages.props`, `**/packages.lock.json`, `deploy/node/node.Dockerfile`, `src/Hosts/Copilot.Server/appsettings.Development.json`, `S/KnowledgeScenarios.cs`, `S/KnowledgeScenarios.Connectors.cs` (mới), `S/RunsFixture.cs`, `S/IdentityScenarios.cs`, `S/GrpcScenarios.cs`, `S/GrpcScenarios.Knowledge.cs` (mới), `S/ScenarioOptions.cs`, `S/Program.cs` |
| W2a S3 | `K/Connectors/S3/**`, `src/Modules/Copilot.Modules.Files/Storage/S3Signer.cs` (mới), `src/Modules/Copilot.Modules.Files/Storage/S3BlobStore.cs`, `S/KnowledgeScenarios.ConnectorS3.cs` |
| W2b Git | `K/Connectors/Git/**`, `S/KnowledgeScenarios.ConnectorGit.cs` |
| W2c Web | `K/Connectors/Web/**`, `S/KnowledgeScenarios.ConnectorWeb.cs` |
| W3 UI | `web/apps/admin-dashboard/src/pages/Knowledge.tsx`, `web/apps/admin-dashboard/src/pages/knowledge/Connector*.tsx` (mới), `web/packages/ui/src/locales/en.ts` |
| W4 docs | `cookbook/00-tong-quan/03-quyet-dinh.md`, `cookbook/20-kien-truc/09-tri-thuc.md`, `cookbook/20-kien-truc/12-tri-thuc-mo-rong.md`, `cookbook/60-van-hanh/01-infra-va-node.md`, `cookbook/30-ui/01-admin-dashboard.md`, `cookbook/README.md` |

**Phụ thuộc và song song**

| Wave | Cần | Chạy song song với |
|---|---|---|
| W0 | — | (một mình, phiên chính) |
| W1, W2a, W2b, W2c, W3, W4 | W0 đã có trên cây làm việc | Tất cả với nhau (không chung file), mỗi wave một worktree |
| Lượt stack (phiên chính) | W1 + W2a + W2b + W2c + W3 đã gộp | — |

Không wave nào tạo/xoá project ⇒ không sửa `*.slnx`. Mọi dòng `(stack)` do phiên chính gom chạy **một lượt** sau khi gộp.

## Luật chung (mọi wave)
Đọc `CLAUDE.md`. Mã tiếng Anh, **không comment** trong `.cs/.ts/.tsx` (CodeGate CPCODE001, `strip-comments.mjs --assert`), mỗi type một file. SQL chỉ trong `.sql` có header `-- copilot:query`;
bảng có `workspace_id` phải lọc hoặc ghi `-- copilot:no-workspace <lý do>`. Migration không DROP, không sửa file cũ. AOT: không reflection, JSON qua `KnowledgeJson` source-gen. Build đa luồng
(luật máy 2026-11-30: không `-m:1`, không `nice`). **Không commit, không stash, không đổi branch** (worktree: phiên chính gộp). Chỉ sửa file của wave; cần file ngoài Ownership thì ghi DEVIATION.
Container/tiến trình tạm phải dọn khi xong (`docker rm -f`, `kill`). Không in hay ghi bí mật ra log/tài liệu. Trích quyết định theo số `D…` của plan này.

**Lệnh chung** (dùng trong checklist; `SCR` là thư mục tạm ngoài repo, ví dụ `/private/tmp/copilot-gd3`):
```bash
cd <repo>
export SCR=/private/tmp/copilot-gd3 && mkdir -p "$SCR"
# Postgres AGE + pgvector tạm (cổng giống appsettings.Development.json)
docker run -d --name cp-gd3-pg -e POSTGRES_USER=copilot -e POSTGRES_PASSWORD=copilot-dev -e POSTGRES_DB=copilot -p 55432:5432 copilot/postgres:age postgres -c session_preload_libraries=age
until docker exec cp-gd3-pg pg_isready -U copilot -d copilot >/dev/null 2>&1; do sleep 1; done
# Embedding giả (1024 chiều, tất định)
cat > "$SCR/embed.py" <<'PY'
import hashlib, json, math, sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
def vec(t):
    out, i = [], 0
    while len(out) < 1024:
        out += [b / 255 - 0.5 for b in hashlib.sha256(f"{i}:{t}".encode()).digest()]; i += 1
    out = out[:1024]; n = math.sqrt(sum(x * x for x in out)) or 1
    return [x / n for x in out]
class H(BaseHTTPRequestHandler):
    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        inp = body["input"] if isinstance(body["input"], list) else [body["input"]]
        data = json.dumps({"data": [{"index": i, "embedding": vec(t)} for i, t in enumerate(inp)]}).encode()
        self.send_response(200); self.send_header("Content-Type", "application/json"); self.send_header("Content-Length", str(len(data))); self.end_headers(); self.wfile.write(data)
    def log_message(self, *a): pass
ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), H).serve_forever()
PY
python3 -I "$SCR/embed.py" 18081 > "$SCR/embed.log" 2>&1 & echo $! > "$SCR/embed.pid"
export Knowledge__EmbeddingEndpoint=http://127.0.0.1:18081/v1
export PG="Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=postgres"
# Dọn
docker rm -f cp-gd3-pg; kill "$(cat "$SCR/embed.pid")"
```
Scenarios với DB: `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts --pg "$PG" | grep -E '^FAIL|passed'`.

## Wave 0 — hợp đồng (phiên chính)
### Prompt (phiên chính tự làm)
1. Thêm vào `service KnowledgeService` trong `proto/copilot/v1/knowledge.proto` (sau `SetQuota`) và các message cuối file; thêm 4 trường vào `KnowledgeSource`:
```proto
  // Knowledge connectors (C-55): documents synced from S3/MinIO, Git (GitHub/GitLab/Gitea), web pages or sitemaps, or pushed through the API.
  rpc ListConnectors(ListConnectorsRequest) returns (ListConnectorsResponse);
  rpc SaveConnector(SaveConnectorRequest) returns (SaveConnectorResponse);
  // keep_sources: detach the connector's documents into plain sources instead of deleting them.
  rpc DeleteConnector(DeleteConnectorRequest) returns (DeleteConnectorResponse);
  // Checks a draft connector (reaches the source, lists a few documents) or, with schedule_only, its cron and time zone.
  rpc TestConnector(TestConnectorRequest) returns (TestConnectorResponse);
  rpc RunConnector(RunConnectorRequest) returns (RunConnectorResponse);
  rpc ListConnectorRuns(ListConnectorRunsRequest) returns (ListConnectorRunsResponse);
  // Push connectors: add or replace one document by external id; unchanged versions or content are skipped.
  rpc UpsertDocument(UpsertDocumentRequest) returns (UpsertDocumentResponse);
  rpc DeleteDocument(DeleteDocumentRequest) returns (DeleteDocumentResponse);

  // in KnowledgeSource
  string connector_id = 16;
  string external_id = 17;
  string version = 18;
  string connector_name = 19;

message KnowledgeConnector {
  string id = 1;
  string workspace_id = 2;
  string name = 3;
  // s3 | git | web | push
  string kind = 4;
  // workspace | private | instance
  string scope = 5;
  map<string, string> config = 6;
  string secret_hint = 7;
  bool has_secret = 8;
  // Five-field cron; empty: manual only.
  string cron = 9;
  // IANA time zone of the cron.
  string timezone = 10;
  bool enabled = 11;
  // Keep documents that disappeared from the source (default: delete them).
  bool keep_deleted = 12;
  // New or changed documents per run; 0: server default.
  int32 max_documents = 13;
  string owner_user_id = 14;
  google.protobuf.Timestamp next_run_at = 15;
  bool running = 16;
  ConnectorRun last_run = 17;
  int32 documents = 18;
  google.protobuf.Timestamp created_at = 19;
  google.protobuf.Timestamp updated_at = 20;
}
message ConnectorRun {
  string id = 1;
  string connector_id = 2;
  // running | succeeded | partial | failed
  string status = 3;
  // schedule | manual
  string trigger = 4;
  // Git: commit synced.
  string cursor = 5;
  int32 added = 6;
  int32 updated = 7;
  int32 deleted = 8;
  int32 skipped = 9;
  int32 failed = 10;
  string error = 11;
  google.protobuf.Timestamp started_at = 12;
  google.protobuf.Timestamp finished_at = 13;
}
message ListConnectorsRequest {
  string workspace_id = 1;
}
message ListConnectorsResponse {
  repeated KnowledgeConnector connectors = 1;
}
message SaveConnectorRequest {
  string workspace_id = 1;
  // Empty: create.
  string id = 2;
  string name = 3;
  string kind = 4;
  string scope = 5;
  map<string, string> config = 6;
  // Empty: keep the stored secret.
  string secret = 7;
  string cron = 8;
  string timezone = 9;
  bool enabled = 10;
  bool keep_deleted = 11;
  int32 max_documents = 12;
}
message SaveConnectorResponse {
  KnowledgeConnector connector = 1;
}
message DeleteConnectorRequest {
  string workspace_id = 1;
  string id = 2;
  bool keep_sources = 3;
}
message DeleteConnectorResponse {}
message TestConnectorRequest {
  SaveConnectorRequest connector = 1;
  bool schedule_only = 2;
}
message TestConnectorResponse {
  bool ok = 1;
  string message = 2;
  // First external ids found (at most 5).
  repeated string sample = 3;
  repeated google.protobuf.Timestamp next_runs = 4;
}
message RunConnectorRequest {
  string workspace_id = 1;
  string id = 2;
}
message RunConnectorResponse {}
message ListConnectorRunsRequest {
  string workspace_id = 1;
  string connector_id = 2;
  // Default 20, at most 50.
  int32 limit = 3;
}
message ListConnectorRunsResponse {
  repeated ConnectorRun runs = 1;
}
message UpsertDocumentRequest {
  string workspace_id = 1;
  string connector_id = 2;
  string external_id = 3;
  string version = 4;
  // File name with extension (sets the media type when media_type is empty).
  string name = 5;
  string media_type = 6;
  bytes content = 7;
}
message UpsertDocumentResponse {
  string source_id = 1;
  // added | updated | unchanged
  string result = 2;
}
message DeleteDocumentRequest {
  string workspace_id = 1;
  string connector_id = 2;
  string external_id = 3;
}
message DeleteDocumentResponse {
  bool deleted = 1;
}
```
2. `(cd proto && buf lint)`; `(cd web && npm run gen)`.
3. Tạo 7 file hợp đồng `K/Connectors/` đúng chữ ký D5 (namespace `Copilot.Modules.Knowledge.Connectors`); `ConnectorKinds` có hằng `S3 = "s3"`, `Git = "git"`, `Web = "web"`, `Push = "push"`;
   `ConnectorIo.ReadAllAsync` đọc theo khối 81920 byte, vượt `limit` ném `InvalidOperationException($"KNOWLEDGE_CONNECTOR_LIMIT: more than {limit} bytes")`.
4. Ba stub `S3ConnectorSource`, `GitConnectorSource`, `WebConnectorSource` (`public sealed class … : IConnectorSource`, `Kind` đúng hằng, các hàm ném `NotSupportedException`);
   thêm vào `KnowledgeModule.Register` ba dòng `services.AddSingleton<IConnectorSource, …>();`.
5. Scenarios: `FakeHttpServer` (`Start()` tìm cổng trống qua `TcpListener` cổng 0, `HttpListener` prefix `http://127.0.0.1:{port}/`; `Uri BaseUri`; `Func<HttpListenerRequest, FakeResponse> Handler`;
   `ConcurrentQueue<string> Requests` ghi `"{method} {rawUrl}"`; `List<NameValueCollection> Headers`; `DisposeAsync` dừng listener);
   `FakeResponse(int Status, byte[] Body, string ContentType = "application/octet-stream", IReadOnlyDictionary<string, string>? Headers = null)`;
   `FakeArchive.TarGz(params (string Path, byte[] Content)[] files)` (TarWriter PAX, file thường, gzip). Ba file `KnowledgeScenarios.Connector{S3,Git,Web}.cs`
   (`public static partial class KnowledgeScenarios`, `private static IEnumerable<Scenario> {S3,Git,Web}ConnectorScenarios(RunsFixture f) { yield break; }`) và ba dòng
   `foreach (var s in …ConnectorScenarios(f)) yield return s;` cuối `KnowledgeScenarios.All`.
### Checklist
- `(cd proto && buf lint)` → exit 0
- `(cd web && npm run gen && git status --short packages/client/src/gen | grep -c knowledge_pb)` → `1`
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → 0 vi phạm
- `ls src/Modules/Copilot.Modules.Knowledge/Connectors/*.cs | wc -l` → `7`

## Wave 1 — core: migration, runtime, push, gRPC, scenarios
### Prompt sub-agent (dev:dev)
Thực hiện D1–D4, D7–D14, D18–D20, D22 (phần core), D23. Không sửa 7 file hợp đồng W0 và `K/Connectors/{S3,Git,Web}/**` (W2 đang làm song song). Bước:
1. Migration D1. SQL (`K/Sql/Knowledge/*.sql`) + `K/Persistence/ConnectorSql.cs` + row record: Insert/Update/Get/List/Delete connector, `ClaimConnector`, `HoldConnectorLease`, `FinishConnectorRun`,
   `InsertConnectorRun`, `InterruptConnectorRuns`, `TrimConnectorRuns` (giữ 50), `ListConnectorRuns`, `ConnectorSources` (id, external_id, version, document_sha256, status, file_id),
   `InsertConnectorSource` (ON CONFLICT … DO NOTHING + EXISTS connector), `UpdateConnectorSource` (`status <> 'processing'`), `SetSourceVersion`, `DetachConnectorSources`, `ClaimConnectorPurge`, `RequestConnectorRun`.
   Sửa `ListSources.sql`/`GetSource.sql` + `SourceRow` trả `connector_id`, `external_id`, `version`, `connector_name` (LEFT JOIN `knowledge.connectors`).
2. Files: `Sql/Files/DeleteFile.sql` (`UPDATE files.files SET deleted_at = @now WHERE id = @id AND user_id = @user_id AND deleted_at IS NULL RETURNING blob_key`, header `-- copilot:no-workspace files are owned by the user`),
   `FilesSql.cs`, `FileStore.DeleteAsync(Guid userId, Guid fileId, CancellationToken)` (xoá object qua `IFileBlobStore.DeleteObjectAsync` khi có `blob_key`).
3. `StoreHostGuard` thêm tham số code/subject (D9), `ConnectorHostGuard`, cờ `Knowledge:AllowPrivateConnectorHosts`, `appsettings.Development.json` thêm `"AllowPrivateConnectorHosts": true`.
4. `Cronos` (D10): `<PackageVersion Include="Cronos" Version="0.13.0" />` trong `Directory.Packages.props`, `<PackageReference Include="Cronos" />` trong `Copilot.Modules.Knowledge.csproj`,
   `dotnet restore Copilot.slnx` để cập nhật lock. `K/Connectors/ConnectorSchedule.cs`. `deploy/node/node.Dockerfile`: thêm `tzdata` vào danh sách `apt-get install`.
5. `K/Connectors/ConnectorHttp.cs` (D9), `ConnectorDocuments.cs` (D2, D3, D13, xoá theo D4 — dùng chung cho run, push, purge), `ConnectorRunner.cs` (một lần chạy: nạp versions, dựng session + `ConnectorLimits` (D12),
   lặp `ScanAsync`, đếm, mirror D4, kết thúc D11/D12; `public Task<ConnectorRunRow> RunAsync(Guid connectorId, Guid leaseId, Guid runId, CancellationToken ct)`), `ConnectorWorker.cs` (hosted: claim + chạy + dọn D14),
   `ConnectorPurger.cs` (`public Task<int> PurgeOnceAsync(CancellationToken ct)` trả số nguồn đã xoá), `ConnectorAccess.cs` (D8). Đăng ký trong `KnowledgeModule.cs` (giữ 3 dòng W0).
6. Command/query (mỗi type một file, `[Access(...)]` hoặc `[RequiresPermission("workspace.read")]` + kiểm D8 trong handler): `ListConnectorsQuery`, `SaveConnectorCommand`, `DeleteConnectorCommand`, `TestConnectorCommand`,
   `RunConnectorCommand`, `ListConnectorRunsQuery`, `UpsertDocumentCommand`, `DeleteDocumentCommand`. Map 8 RPC + 4 trường `KnowledgeSource` trong `KnowledgeGrpcService.cs`.
7. Scenarios: `RunsFixture.cs` thêm `new("Knowledge:AllowPrivateConnectorHosts", "true")`; `IdentityScenarios.cs:18` `37` → `38`; file mới `KnowledgeScenarios.Connectors.cs` + dòng trong `KnowledgeScenarios.All`:
   `knowledge_connector_push_upsert_skip_update_delete` (thêm → `added`, nguồn có external_id/version; cùng version → `unchanged`, số hàng `files.files` của người tạo không đổi; version mới cùng nội dung → `unchanged`,
   `version` cập nhật; nội dung mới → `updated`, `file_id` đổi, file cũ có `deleted_at`; `DeleteDocument` → nguồn bị xoá),
   `knowledge_connector_push_requires_permission` (thành viên không `knowledge.manage` bị từ chối ở connector `workspace`; connector private của người khác → `KNOWLEDGE_CONNECTOR_NOT_FOUND`),
   `knowledge_connector_secret_never_returned` (connector s3 có bí mật: List/Save không chứa bí mật, cột `secret` khác bytes UTF-8 của bí mật, `has_secret = true`),
   `knowledge_connector_rejects_private_host` (`new StoreHostGuard(false, "KNOWLEDGE_CONNECTOR_HOST", "A connector")`: kiểm endpoint `http://127.0.0.1:…` ném mã đó; `HttpClient` dựng qua `ConnectorHttp` với guard này GET `FakeHttpServer` → lỗi mã đó; scope `instance` không bị chặn),
   `knowledge_connector_cron_schedule` (`0 2 * * 1-5` tz `Asia/Ho_Chi_Minh` từ `2026-12-04T20:00:00Z` → `2026-12-06T19:00:00Z`; `*/15 * * * *` UTC từ `2026-12-04T20:07:00Z` → `2026-12-04T20:15:00Z`;
   `* * * * *` → `KNOWLEDGE_CONNECTOR_CRON`; tz `Mars/Olympus` → `KNOWLEDGE_CONNECTOR_CRON`),
   `knowledge_connector_claim_rotates_workspaces` (2 connector đến hạn ở workspace A + 1 ở B, concurrency 1: hai lần claim đầu thuộc hai workspace khác nhau; claim lại không lấy connector đang giữ lease; kết thúc với lease sai không đổi gì),
   `knowledge_connector_delete_purges_or_detaches` (push 2 tài liệu vào A, xoá `keep_sources=false`, `PurgeOnceAsync` tới 0 → nguồn và file bị xoá, `purged_at` có giá trị; B `keep_sources=true` → nguồn còn, `connector_id` NULL),
   `knowledge_connector_quota_stops_push` (hạn mức chunk đã chạm → `UpsertDocument` lỗi `KNOWLEDGE_QUOTA`),
   `knowledge_connector_git_end_to_end_mirror` (gitea giả trên `FakeHttpServer` với `FakeArchive`: lần 1 thêm 2; lần 2 cùng commit → `succeeded`, mọi bộ đếm 0, server không nhận yêu cầu archive; lần 3 commit mới: a đổi, b mất, c thêm →
   updated 1, deleted 1, added 1; bật `keep_deleted`, lần 4 bỏ c → deleted 0, c còn; archive rỗng → `partial` `KNOWLEDGE_CONNECTOR_EMPTY`, không xoá. Chỉ PASS sau khi gộp W2b),
   `knowledge_connector_run_now_and_history` (RunConnector đặt `run_requested_at`; chạy → run `manual` đứng đầu `ListConnectorRuns`; RunConnector trên push → `VALIDATION_FAILED`).
   Chế độ server (D23): `ScenarioOptions` thêm `--knowledge-dir`; `GrpcScenarios` thành `partial`, `All(url, apiKey, knowledgeDir)`; `GrpcScenarios.Knowledge.cs` với `knowledge_push_folder_real_stack`
   (chờ `ready` tối đa 300 s, thăm dò 3 s; dọn connector trong `finally`); `Program.cs` truyền tham số.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → 0 vi phạm
- `find db -name '*.sql' | wc -l` → `38`
- `grep -c 'tzdata' deploy/node/node.Dockerfile` → `1`
- `grep -rn -E 'Cronos' Directory.Packages.props src/Modules/Copilot.Modules.Knowledge/Copilot.Modules.Knowledge.csproj | wc -l` → `2`
- (stack) Lệnh chung dựng DB + embedding giả, rồi scenarios với `--pg "$PG"`: mọi `knowledge_connector_*` PASS trừ `knowledge_connector_git_end_to_end_mirror` (chờ W2b), `db_migrations_applied` PASS; dọn container/tiến trình
- (stack) Migration áp trên DB trống (scenarios tự tạo) và trên DB đã có dữ liệu GĐ2: `dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll db apply --conn "Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=copilot"` chạy hai lần (trước và sau khi gộp) → exit 0
- Gợi ý commit: `feat(knowledge): ✨ connector runtime, push API, cron schedule (C-55)`

## Wave 2a — provider S3/MinIO
### Prompt sub-agent (dev:dev)
Thực hiện D16 (+ D5, D6 phần `s3`, D12). Chỉ sửa file Ownership W2a.
1. `src/Modules/Copilot.Modules.Files/Storage/S3Signer.cs`: `public static HttpRequestMessage Sign(HttpMethod method, Uri endpoint, string path, IReadOnlyList<KeyValuePair<string, string>> query, byte[]? body,
   string region, string accessKey, string secretKey, DateTime utcNow)` — canonical query: khoá và giá trị mã hoá RFC 3986 (`Uri.EscapeDataString`), sắp xếp theo khoá rồi giá trị, nối `k=v` bằng `&`;
   URL gửi đi dùng đúng chuỗi query đó. Chuyển `S3BlobStore.Sign`/`SigningKey` sang dùng `S3Signer` (query rỗng), hành vi PUT/GET/DELETE giữ nguyên.
2. `K/Connectors/S3/S3ConnectorSource.cs` (+ file phụ trong `K/Connectors/S3/`): `Validate` theo D6; `Endpoints` = `[endpoint]`; `ScanAsync`: GET `/{bucket}` với query `list-type=2`, `prefix`, `max-keys=1000`,
   `continuation-token` khi có; đọc XML bằng `XmlReader` (`DtdProcessing.Prohibit`, `XmlResolver = null`) lấy `Key`, `ETag`, `Size`, `IsTruncated`, `NextContinuationToken`; dừng và `scan.Truncated = true`
   khi đã liệt kê `MaxListed`; HTTP lỗi → `KNOWLEDGE_CONNECTOR_SOURCE: S3 list failed ({status})`. Entry: `ExternalId` = key, `Name` = đoạn cuối, `Version` = ETag bỏ `"`, `ReadAsync` = GET object qua
   `ConnectorIo.ReadAllAsync(stream, MaxFileBytes)`. Ký mọi request bằng `S3Signer` (thời gian `DateTime.UtcNow`).
3. `KnowledgeScenarios.ConnectorS3.cs`: `knowledge_connector_s3_lists_pages_and_signs` (FakeHttpServer trả 2 trang: trang 1 `IsTruncated=true` + token, trang 2 cuối; có key `docs/`, `docs/a.md`, `docs/b.txt`, `docs/c.png`;
   kỳ vọng 2 entry, version không có `"`, yêu cầu trang 2 có `continuation-token`, mọi yêu cầu có `Authorization` bắt đầu `AWS4-HMAC-SHA256 Credential=AKTEST/` và `x-amz-date`; server giả tự tính lại chữ ký
   bằng mã độc lập trong file scenario (không gọi `S3Signer`) và trả 403 khi lệch), `knowledge_connector_s3_file_limit` (object lớn hơn `MaxFileBytes` của session → `ReadAsync` ném thông điệp bắt đầu `KNOWLEDGE_CONNECTOR_LIMIT`).
   Session dựng tay: `new HttpClient()`, `ConnectorLimits` nhỏ, `Extensions` = `.md,.txt`.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0; CodeGate 0 vi phạm
- `grep -c 'S3Signer' src/Modules/Copilot.Modules.Files/Storage/S3BlobStore.cs` → ≥ 1
- (stack) scenarios: `knowledge_connector_s3_*` PASS; `chat_*` liên quan object store không FAIL mới
- Gợi ý commit: `feat(knowledge): ✨ S3/MinIO connector, shared SigV4 signer`

## Wave 2b — provider Git (GitHub/GitLab/Gitea)
### Prompt sub-agent (dev:dev)
Thực hiện D15 (+ D5, D6 phần `git`, D12). Chỉ sửa file Ownership W2b. Không cài/không gọi git; chỉ HTTP.
1. `K/Connectors/Git/GitConnectorSource.cs` (+ file phụ trong `K/Connectors/Git/`): `Validate` theo D6; `Endpoints` = `[base_url]`. Đầu nhánh và tarball theo provider (JSON đọc bằng `JsonDocument`):
   - github: `GET {base}/repos/{owner}/{repo}/commits/{branch}` header `Accept: application/vnd.github.sha` → thân là SHA; tarball `GET {base}/repos/{owner}/{repo}/tarball/{sha}` (redirect được phép); token → `Authorization: Bearer {token}`.
   - gitlab: `GET {base}/api/v4/projects/{Uri.EscapeDataString(repo)}/repository/branches/{Uri.EscapeDataString(branch)}` → `commit.id`; tarball `GET {base}/api/v4/projects/{id mã hoá}/repository/archive.tar.gz?sha={sha}`; token → `PRIVATE-TOKEN: {token}`.
   - gitea: `GET {base}/api/v1/repos/{owner}/{repo}/branches/{branch}` → `commit.id`; tarball `GET {base}/api/v1/repos/{owner}/{repo}/archive/{sha}.tar.gz`; token → `Authorization: token {token}`.
   HTTP 401/403/404 → `KNOWLEDGE_CONNECTOR_SOURCE: {provider} returned {status}` (không kèm token/URL có token).
2. `scan.Cursor = sha`; `sha == session.Cursor` ⇒ `scan.Unchanged = true`, yield break (không tải archive).
3. Tarball: `BoundedStream` tự viết trong thư mục Git (đếm byte nén ≤ `MaxArchiveBytes`, vượt ⇒ `KNOWLEDGE_CONNECTOR_LIMIT`), `GZipStream`, `TarReader` đọc tuần tự; đếm entry ≤ `MaxArchiveEntries`,
   tổng `entry.Length` ≤ `MaxExpandedBytes`. Lọc theo D15 (`GitArchivePath.TryNormalize(string raw, out string path)`: bỏ đoạn đầu; từ chối tuyệt đối, `..`, `\`, NUL, đoạn rỗng). Lọc `path` (tiền tố thư mục) và `Extensions`.
   Entry hợp lệ: đọc `DataStream` vào `byte[]` (≤ `MaxFileBytes`; lớn hơn thì không đọc, yield entry có `ReadAsync` ném `KNOWLEDGE_CONNECTOR_LIMIT`), `Version = "sha256:" + hex`, `ExternalId` = đường dẫn đã chuẩn hoá, đầy đủ trong repo (không bỏ tiền tố `path`), `Name` = đoạn cuối.
   Đếm entry đã yield ≤ `MaxListed`, vượt ⇒ `Truncated`.
4. `KnowledgeScenarios.ConnectorGit.cs`: `knowledge_connector_git_gitea_scan` (cursor = sha; `.png` bị lọc; `path = docs` chỉ lấy `docs/…`; gọi lại với `Cursor = sha` → `Unchanged`, không có yêu cầu `archive` trong `FakeHttpServer.Requests`),
   `knowledge_connector_git_rejects_unsafe_archive` (tar tự dựng bằng `TarWriter`: `root/../evil.md`, `/etc/x.md`, `root/a\..\b.md`, symlink `root/link.md`, hardlink → không yield; archive > `MaxArchiveBytes` → `KNOWLEDGE_CONNECTOR_LIMIT`;
   số entry > `MaxArchiveEntries` → `KNOWLEDGE_CONNECTOR_LIMIT`; file > `MaxFileBytes` → entry có `ReadAsync` ném `KNOWLEDGE_CONNECTOR_LIMIT`),
   `knowledge_connector_git_provider_requests` (github và gitlab với `base_url` = FakeHttpServer: đúng path, đúng header token, gitlab mã hoá `group/sub/repo` thành `group%2Fsub%2Frepo`).
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0; CodeGate 0 vi phạm
- `grep -rn -E 'Process\.Start|"git"' src/Modules/Copilot.Modules.Knowledge/Connectors/Git | wc -l` → `0`
- (stack) scenarios: `knowledge_connector_git_*` PASS (gồm `knowledge_connector_git_end_to_end_mirror` của W1)
- Gợi ý commit: `feat(knowledge): ✨ Git connector over HTTP tarballs with safe extraction`

## Wave 2c — provider URL / sitemap
### Prompt sub-agent (dev:dev)
Thực hiện D17 (+ D5, D6 phần `web`, D12). Chỉ sửa file Ownership W2c.
1. `K/Connectors/Web/WebConnectorSource.cs` (+ `HtmlText.cs`, `Sitemap.cs`… trong `K/Connectors/Web/`): `Validate` theo D6; `Endpoints` = `[url]`.
   `sitemap`: GET `url` (≤ 10 MB qua `ConnectorIo`), `XmlReader` cấm DTD; `<urlset>` → các `<loc>`; `<sitemapindex>` → GET từng sitemap con (một tầng, cùng host) rồi gom `<loc>`; bỏ URL khác scheme/host;
   bỏ trùng; quá `max_pages` ⇒ `Truncated`. `page`: danh sách một URL.
2. Mỗi trang: GET có điều kiện theo `session.Versions[url]` (D17). 304 ⇒ yield `Version` cũ, `ReadAsync` ném `InvalidOperationException` (không bao giờ được gọi). 200 ⇒ đọc thân ≤ `MaxFileBytes`,
   phân loại `Content-Type` (D17), HTML → `HtmlText.ToPlain(html)` + tên `<slug>.txt`; `text/plain`/`text/markdown` giữ thân, tên `<slug>.txt`/`<slug>.md`; PDF tên `<slug>.pdf`. Loại khác: không yield.
   Lỗi HTTP 4xx/5xx của một trang: yield entry có `ReadAsync` ném `KNOWLEDGE_CONNECTOR_SOURCE: {status}` (core đếm `failed`, không xoá nhầm). Lỗi tải sitemap ⇒ ném (run `failed`).
3. `KnowledgeScenarios.ConnectorWeb.cs`: `knowledge_connector_web_sitemap` (sitemap index → sitemap con có 3 URL cùng host + 1 URL host khác; `max_pages = 2` ⇒ 2 entry, `Truncated`; HTML có `<script>secret()</script>` → văn bản không chứa `secret()`;
   `Version` = `etag:…`; quét lại với `Versions` → server nhận `If-None-Match` và trả 304 → cùng version), `knowledge_connector_web_page_and_limits` (`page` với `image/png` → 0 entry; thân lớn hơn `MaxFileBytes` → `ReadAsync` ném `KNOWLEDGE_CONNECTOR_LIMIT`;
   sitemap có `<!DOCTYPE … <!ENTITY …>` → lỗi, không yield).
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0; CodeGate 0 vi phạm
- `grep -rn -E 'DtdProcessing\.Prohibit' src/Modules/Copilot.Modules.Knowledge/Connectors/Web | wc -l` → ≥ 1
- (stack) scenarios: `knowledge_connector_web_*` PASS
- Gợi ý commit: `feat(knowledge): ✨ URL and sitemap connector`

## Wave 3 — UI tab Connector
### Prompt sub-agent (dev:dev)
Thực hiện D21 theo TS đã sinh (`web/packages/client/src/gen/copilot/v1/knowledge_pb.ts`; gọi `api.knowledge.listConnectors/saveConnector/deleteConnector/testConnector/runConnector/listConnectorRuns`).
Quyền hiển thị: `useSession().me.isInstanceAdmin`, `useCan()("knowledge.manage")`. Mẫu code: `pages/knowledge/StoreTab.tsx`, `StoreForm.tsx`, `StoreList.tsx`. File mới: `ConnectorTab.tsx`, `ConnectorList.tsx`,
`ConnectorForm.tsx`, `ConnectorRuns.tsx`, `ConnectorSchedule.tsx` (ô cron + mẫu + múi giờ + 3 lần kế), `ConnectorPushHelp.tsx`. `Knowledge.tsx`: thêm tab `{ key: "connectors", label: t("Connector") }` và cột "Nguồn" trong bảng nguồn.
Chuỗi UI mới viết tiếng Việt trong `t()` và thêm bản EN vào `web/packages/ui/src/locales/en.ts`.
### Checklist
- `cd web && npx tsc --noEmit -p apps/admin-dashboard && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error` → exit 0
- (stack) Admin → Tri thức → Connector ở 1440 px và 390 px: không cuộn ngang; tạo connector push, xem trước 3 lần chạy kế với `0 2 * * 1-5`; tab Nguồn hiện cột "Nguồn" cho tài liệu đẩy
- Gợi ý commit: `feat(admin): ✨ knowledge connectors tab`

## Wave 4 — tài liệu
### Prompt sub-agent (docs:docs-writer)
Đọc D1–D24 của plan này (chỉ mục QUYẾT ĐỊNH ĐÃ CHỐT và "Đã biết, cố ý"). Viết:
1. `03-quyet-dinh.md`: dòng **C-55** (2026-12-02) tóm D1–D18 (một đoạn, dạng các dòng C-53/C-54), trỏ plan 50/08.
2. `09-tri-thuc.md`: mục mới "Connector nguồn (C-55)": bảng bốn kind + cấu hình (D6), luồng tài liệu và bỏ qua (D2, D3), mirror và cờ giữ (D4), lịch cron + múi giờ + "Đồng bộ ngay" + worker/lease (D10, D11),
   giới hạn (D12), hạn mức (D13), xoá connector (D14), quyền (D8), bảo mật (D7, D9, D15–D17), API đẩy kèm cách tạo API key gắn workspace (D18), mã lỗi (D20); thêm các mục "Đã biết" vào "Chưa làm" khi là hạn chế.
3. `12-tri-thuc-mo-rong.md`: dòng trạng thái đầu file thêm GĐ3 đang triển khai (C-55, plan 50/08); §5 ghi phần GĐ3 làm khác thiết kế (không có `index_ops`; connector đi qua hàng đợi nguồn sẵn có).
4. `60-van-hanh/01-infra-va-node.md`: mục "Connector tri thức": cờ `Knowledge:AllowPrivateConnectorHosts`, các khoá `Knowledge:Connector*` và mặc định (D11, D12), ảnh node cần `tzdata`.
5. `30-ui/01-admin-dashboard.md`: tab Connector (D21). 6. `cookbook/README.md`: giữ dòng 08 đã có; sửa nếu tên plan đổi.
### Checklist
- `grep -c 'C-55' cookbook/00-tong-quan/03-quyet-dinh.md` → ≥ 1
- `grep -c 'AllowPrivateConnectorHosts' cookbook/60-van-hanh/01-infra-va-node.md cookbook/20-kien-truc/09-tri-thuc.md | grep -c ':0'` → `0`
- `grep -c '08-plan-tri-thuc-gd3' cookbook/README.md` → `1`

## Lượt stack (phiên chính, sau khi gộp W1 + W2a + W2b + W2c + W3)
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → 0 vi phạm
- `(cd proto && buf lint)` → exit 0
- `(cd web && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx tsc --noEmit -p apps/admin-dashboard && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error)` → exit 0
- `dotnet publish src/Hosts/Copilot.Server -c Release -r osx-arm64 -o artifacts/publish/server 2>&1 | grep -cE 'IL[0-9]{4}'` → `0` (gồm Cronos, `System.Formats.Tar`, `XmlReader`); sau đó
  `git status --short -- '*packages.lock.json'` chỉ còn lock do W1 đổi có chủ đích, còn lại `git checkout --` lock đó
- (stack) Lệnh chung, rồi scenarios với `--pg "$PG"` → `N/N passed`, mọi `knowledge_*` PASS (ghi rõ embedding giả)
- (stack) Dữ liệu thật qua API đẩy (D23):
  `dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll db apply --conn "Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=copilot"`;
  `dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll admin bootstrap --email admin@example.test --name Admin --workspace demo --pepper dev-only-pepper-change-me-in-production-0123456789 --conn "Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=copilot"` (lấy token `cpk_…` ở dòng `api key`);
  `(cd artifacts/publish/server && ASPNETCORE_ENVIRONMENT=Development Knowledge__EmbeddingEndpoint=http://127.0.0.1:18081/v1 Knowledge__GraphMaxCalls=0 ./copilot-server > "$SCR/server.log" 2>&1 & echo $! > "$SCR/server.pid")`;
  `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll --server http://127.0.0.1:5199 --api-key "$KEY" --knowledge-dir <thư mục tài liệu> | grep -E 'knowledge_push_folder_real_stack|passed'` → PASS; `kill "$(cat "$SCR/server.pid")"`
- (stack) Múi giờ trong ảnh node: `deploy/node/build.sh && docker run --rm --entrypoint sh copilot/node:latest -c 'test -f /usr/share/zoneinfo/Asia/Ho_Chi_Minh && echo PASS'` → `PASS`; xoá image tạo ra nếu không dùng tiếp
- Dọn: `docker rm -f cp-gd3-pg; kill "$(cat "$SCR/embed.pid")"`; `docker ps --filter name=cp-gd3` → rỗng

## Review chéo (reviewer ↔ wave)
Reviewer khác người làm, chạy song song với wave sau, đọc diff theo commit/worktree; chỉ trả lỗi chặn (sai nghiệp vụ, lỗ bảo mật, mất/rò dữ liệu, checklist FAIL), nit vào BACKLOG.

| Wave | Reviewer | Trọng tâm |
|---|---|---|
| W1 | review:reviewer | Quyền D8 (rò connector private/instance, key gắn workspace khác), mirror xoá nhầm (D4 khi quét lỗi/cắt/rỗng), race file_id với nguồn `processing`, lease/claim, bí mật trong lỗi/log, SSRF đường `ConnectorHttp` |
| W2a | review:reviewer | SigV4 có query, regression `S3BlobStore`, XML không DTD, giới hạn đọc |
| W2b | review:reviewer | Path traversal, symlink/hardlink, bomb nén (giới hạn nén/giải nén/entry), token không lọt lỗi, `Unchanged` không tải archive |
| W2c | review:reviewer | XXE, giới hạn host/sitemap lồng, redirect qua guard, HTML → text, 304 |
| W3 | review:reviewer | Quyền hiển thị, ô bí mật, 390 px, i18n |
| W4 | review:plan-reader | Khớp D1–D24, không hứa thứ chưa làm |

## RUN-LOG
- 2026-12-02 Plan viết xong (khảo sát + quyết định); chưa chạy wave nào.
- 2026-12-02 W0 xong: proto 8 RPC + message + 4 trường `KnowledgeSource`, `npm run gen`, 7 file hợp đồng `K/Connectors/`, 3 stub provider + 3 dòng đăng ký, `FakeHttpServer`/`FakeResponse`/`FakeArchive`, 3 stub kịch bản. Checklist W0: buf lint 0, gen `knowledge_pb` 1, build 0 lỗi, CodeGate 0, Connectors/*.cs 7.
- DEVIATION (W0): `ListConnectorsRequest`/`ListConnectorsResponse` đã có trong `providers.proto:225,238` (cùng package `copilot.v1`) ⇒ message của tri thức đổi tên `KnowledgeServiceListConnectorsRequest`/`KnowledgeServiceListConnectorsResponse` (buf STANDARD chấp nhận tiền tố tên service); tên RPC giữ `ListConnectors` (TS vẫn `api.knowledge.listConnectors`). W1 map theo tên mới.
- DEVIATION (W0): `FakeHttpServer.Start()` là hàm instance trả `this` (dùng `await using var s = new FakeHttpServer { Handler = … }.Start();`); request xử lý song song, `Headers` ghi dưới `lock`; `Handler` ném ⇒ 500 kèm tên lỗi.
- 2026-12-02 W2a xong: `S3Signer` (query chuẩn hoá RFC 3986, sắp theo khoá rồi giá trị), `S3BlobStore` dùng lại (query rỗng), `S3ConnectorSource` + `S3ConnectorConfig`/`S3ObjectList`/`S3ListedObject`. Checklist: build 0 lỗi; CodeGate không vi phạm ở file W2a; `grep -c S3Signer S3BlobStore.cs` → 1; scenarios (PG 55442) `knowledge_connector_s3_lists_pages_and_signs`, `knowledge_connector_s3_file_limit`, `knowledge_connector_s3_validates_config_and_refuses_dtd`, `files_s3_blob_store_signing_unchanged` PASS (164/167; 3 FAIL ngoài W2a: `db_migrations_applied` 38 của W1, 2 kịch bản tìm kiếm với embedding giả).
- DEVIATION (W2a): thời gian ký lấy từ `IClock` (inject vào `S3ConnectorSource`) thay vì `DateTime.UtcNow` — luật repo chỉ có một nguồn "now".
- DEVIATION (W2a): `Validate` chặt hơn D6: bucket phải bắt đầu/kết thúc bằng chữ/số; region `A-Za-z0-9-_` ≤ 64; `access_key` 1–128 ký tự in được, không khoảng trắng/`,`/`/`; `prefix` ≤ 1024, không ký tự điều khiển; endpoint không query/fragment; `extensions` cũng được kiểm trong provider.
- DEVIATION (W2a): key có đoạn `.`/`..`, ký tự điều khiển hoặc dài hơn 1024 không được yield (Uri sẽ chuẩn hoá đường dẫn, lệch chữ ký/đọc nhầm object); `Name` thay `\` bằng `_`, cắt 255 ký tự giữ đuôi. ETag rỗng ⇒ `Version` = `lm:<LastModified>:<Size>`.
- DEVIATION (W2a): `ReadAsync` ném `KNOWLEDGE_CONNECTOR_LIMIT` ngay khi `Size` liệt kê hoặc `Content-Length` > `MaxFileBytes` (không tải); thân `ListObjectsV2` giới hạn 16 MB; `IsTruncated` mà không có token mới ⇒ `KNOWLEDGE_CONNECTOR_SOURCE`; số trang vượt `MaxListed` ⇒ `Truncated`. `HttpRequestException` không bọc lại (core gỡ lỗi guard theo D9).
- 2026-12-02 W2b xong: `K/Connectors/Git/` (`GitConnectorSource`, `GitConfig`, `GitRequests`, `GitArchiveReader`, `GitArchivePath`, `GitArchiveFile`, `BoundedStream`), 5 kịch bản `knowledge_connector_git_*` PASS (Postgres tạm 55443, embedding giả 18143); build 0 lỗi; CodeGate không có vi phạm ở file W2b; grep `Process.Start|"git"` → 0. Kiểm đột biến: bỏ lọc loại entry ⇒ `rejects_unsafe_archive` FAIL (`link.md,hard.md,fifo.md` lọt).
- DEVIATION (W2b): thêm 2 kịch bản ngoài plan: `knowledge_connector_git_archive_limits` (tách các ca giới hạn khỏi `rejects_unsafe_archive` vì CPCODE004 ≤ 40 dòng; thêm ca `MaxListed` ⇒ `Truncated`, ca không phải gzip ⇒ `KNOWLEDGE_CONNECTOR_SOURCE`) và `knowledge_connector_git_validates_config`.
- DEVIATION (W2b): ngoài tổng `entry.Length` ≤ `MaxExpandedBytes`, luồng sau giải nén bị chặn ở `MaxExpandedBytes + 4 KB × MaxArchiveEntries + 1 MB` (TarReader nạp header PAX/GNU long name vào bộ nhớ trước khi trả entry); `Content-Length` của tarball > `MaxArchiveBytes` ⇒ từ chối trước khi đọc.
- DEVIATION (W2b): `GitArchivePath` từ chối thêm đoạn `.` và ký tự điều khiển; file > `MaxFileBytes` có `Version = "size:{bytes}"` (không có hash vì không đọc); lỗi gzip/tar ⇒ `KNOWLEDGE_CONNECTOR_SOURCE: the archive is not a valid tar.gz`.
- DEVIATION (W2b): `Validate` chặt hơn D6: `repo` mỗi đoạn `[A-Za-z0-9_.-]{1,100}` (gitlab 2–20 đoạn), `branch` chỉ `[A-Za-z0-9_./-]`, không `..`/`//`/`-` đầu/`.lock` cuối; `base_url` không query/fragment; token có ký tự ngoài ASCII in được ⇒ `KNOWLEDGE_CONNECTOR_SOURCE` (chặn chèn header, không lặp lại token). SHA chỉ nhận hex 40 hoặc 64.
- DEVIATION (W2b): rủi ro còn lại: header `PRIVATE-TOKEN` (gitlab) bị HttpClient mang theo khi redirect (còn `Authorization` của github/gitea bị .NET bỏ, kịch bản github đã kiểm); chỉ chính server gitlab đã cấu hình mới redirect được nên giữ theo plan.
- 2026-12-02 W2c xong: `K/Connectors/Web/` (WebConnectorSource, WebSettings, WebAddress, SitemapReader, SitemapDocument, SitemapPages, HtmlText, WebContent, WebContentTypes) + 2 kịch bản. Checklist: build 0 lỗi, CodeGate 0, `DtdProcessing.Prohibit` 1, `knowledge_connector_web_*` 2/2 PASS (166/167, FAIL còn lại `db_migrations_applied` của W1).
- DEVIATION (W2c): `Validate` không có `ConnectorLimits` và constructor phải không tham số (fixture không đăng ký `IConfiguration`) ⇒ `max_pages` kiểm 1…500 (mặc định của `Knowledge:ConnectorMaxPages`); `ScanAsync` kẹp thêm theo `session.Limits.MaxPages`.
- DEVIATION (W2c): sitemap index tải tối đa 50 sitemap con (vượt ⇒ `Truncated`); sitemap con lại là index ⇒ bỏ qua (một tầng); mỗi file sitemap đọc tối đa `MaxListed` `<loc>` (vượt ⇒ `Truncated`); chỉ lấy `<loc>` cùng namespace gốc (bỏ `image:loc`); "cùng host" = cùng scheme + host + port.
- DEVIATION (W2c): lọc `extensions` theo đuôi file sinh ra; HTML (lưu `.txt`) được nhận khi tập có `.html` hoặc `.txt`; tập rỗng = không lọc.
- DEVIATION (W2c): Version đặc biệt để core không bao giờ khớp bản đã lưu: trang 4xx/5xx (và 304 khi không gửi điều kiện) ⇒ `error:<status>` + `ReadAsync` ném `KNOWLEDGE_CONNECTOR_SOURCE: <status>`; thân không có ETag/Last-Modified và vượt `MaxFileBytes` ⇒ `oversize` + `ReadAsync` ném `KNOWLEDGE_CONNECTOR_LIMIT`. Lỗi mạng/guard khi tải một trang không bắt ⇒ cả lần chạy `failed` (không mirror), để `KNOWLEDGE_CONNECTOR_HOST` không bị nuốt.
- DEVIATION (W2c): HTML → văn bản: phần sau một `<script|style|noscript|template` hoặc `<!--` không đóng bị cắt bỏ (không lộ mã); tất cả regex dùng `RegexOptions.NonBacktracking` (thời gian tuyến tính, không cần timeout); charset lấy từ `Content-Type`, không nhận ra ⇒ UTF-8.
- 2026-12-02 W2a sau review: trần số trang `MaxListed/1000 + 1` (thay `MaxListed`); list gửi `encoding-type=url`, Key được giải mã kiểu `unquote_plus` (`+` → dấu cách rồi `Uri.UnescapeDataString`) chỉ khi phản hồi có `<EncodingType>url</EncodingType>`; `extensions` kiểm bằng `ConnectorConfig.Extensions` của W1. Build 0 lỗi, CodeGate 0, scenarios 166/167 (4 `s3` PASS; FAIL duy nhất `db_migrations_applied` 38 của W1).
- DEVIATION (W2a): giải mã Key theo `unquote_plus` (như botocore) và chỉ khi server xác nhận `EncodingType=url`: AWS mã hoá dấu cách thành `+`; server bỏ qua `encoding-type` thì key thô không bị giải mã nhầm.
- Sau review W2b (phiên chính): gitlab đổi `PRIVATE-TOKEN` → `Authorization: Bearer` để .NET tự bỏ token khi redirect; DEVIATION W2b ở trên hết hiệu lực.
- BACKLOG (review W2b): nhánh có đoạn `.` (`a/./b`) lọt validate `GitConfig.cs`; file > MaxFileBytes làm run `partial` nên mỗi lần tải lại tarball.
- BACKLOG (review W2c): entry 304 không qua lọc `extensions`, luôn tên `.txt`; trang 200 thiếu/lạ `Content-Type` không yield nên mirror có thể xoá nguồn cũ; 304 khi không gửi điều kiện yield version cũ thay vì `error:304`.
- 2026-12-02 W3 xong: tab "Connector" (`ConnectorTab/List/Form/Schedule/Runs/PushHelp.tsx` + `ConnectorFormat.ts`), cột "Nguồn" ở tab Nguồn, 78 chuỗi EN. Checklist W3: tsc 0, i18n ok, comments 0, vite build 0. Kiểm trực quan bằng trang tạm + dữ liệu giả (đã xoá): 390/768/1440 px không cuộn ngang; đổi kind xoá cấu hình + bí mật; kiểm tra theo từng connector; xem trước cron lỗi hiện `KNOWLEDGE_CONNECTOR_CRON`.
- DEVIATION (W3): tab Nguồn đã cuộn ngang ở 390 px từ trước (448 px, đo trên bản HEAD) ⇒ sửa tối thiểu trong `Knowledge.tsx`: thanh tìm/nạp `flex-wrap`, ô tìm `w-full sm:w-56`, cột "Thực thể"/"Cập nhật" ẩn dưới `sm`, cột "Nguồn" ẩn dưới `md` (hiện dưới tên tài liệu).
- DEVIATION (W3): sau "Đồng bộ ngay" connector hiện "Đang chờ chạy" và danh sách làm mới 3 s cho tới khi `running`/`last_run` đổi hoặc quá 60 s (worker nhận việc sau tối đa một tick); ngoài ra chỉ làm mới khi có connector `running`.
- DEVIATION (W3): `extensions` chỉ gửi khi chọn tập con (đủ 9 đuôi ⇒ bỏ khoá = mặc định); khoá cấu hình rỗng không gửi; git luôn gửi `provider` (mặc định `github`). `secret_hint` hiện nguyên văn (server đã thêm `…`), không qua `maskHint` của store.
- DEVIATION (W3): hướng dẫn API đẩy chỉ nêu tên RPC đầy đủ + trường + header `Authorization: Bearer <key>` (không có ví dụ curl: server chỉ mở gRPC/gRPC-Web); múi giờ là ô tự do + gợi ý 10 múi phổ biến (server kiểm, lỗi hiện ở xem trước).
- Review W3: PASS. Phiên chính sửa 2 nit: mutation kiểm tra `gcTime: 0` (không giữ bí mật trong MutationCache), `navigator.clipboard?.`. BACKLOG: `ConnectorSchedule.tsx:26` debounce object gây render mỗi 400 ms; `ConnectorForm.tsx:89` kiểm `max_pages` khi mode `page`; `extensions` lạ bị lọc khi mở form sửa.
- 2026-12-02 W1 xong: migration D1, 25 SQL connector + `ListSources`/`GetSource` trả connector, `FileStore.DeleteAsync`, `StoreHostGuard(code, subject)` + `ConnectorHostGuard`, Cronos 0.13.0 + `tzdata`, `ConnectorDocuments`/`ConnectorRunner`/`ConnectorWorker`/`ConnectorPurger`, 8 RPC, 10 kịch bản core + `knowledge_push_folder_real_stack`. Checklist: build 0 lỗi, CodeGate 0, migration 38, tzdata 1, Cronos 2; scenarios `--pg` (Postgres AGE cổng 55441, embedding giả bag-of-words) 176/177, FAIL duy nhất `knowledge_connector_git_provider_requests` (gitlab header, W2b/phiên chính đang sửa); `db apply` trên DB có dữ liệu GĐ2 rồi chạy lại → exit 0 cả hai; server Debug (JIT) + `--knowledge-dir <thư mục tài liệu>` → `knowledge_push_folder_real_stack` PASS, worker trên server tự dọn connector đã xoá (`purged_at` có giá trị, 0 nguồn sống).
- DEVIATION (W1): `ConnectorRunner.RunAsync(workspaceId, connectorId, leaseId, runId, ct)` thêm `workspaceId` (mọi SQL lọc workspace, không cần query no-workspace); claim tách thành `ConnectorRunner.ClaimAsync` trả `ConnectorClaim`.
- DEVIATION (W1): `TestConnector` là `TestConnectorQuery` (theo mẫu `TestStoreQuery`, không giữ transaction ghi trong lúc gọi mạng tới 2 phút).
- DEVIATION (W1): giữ lease sau mỗi tài liệu có ghi (thêm/đổi/xoá) và ít nhất mỗi 5 s, không phải sau mọi tài liệu bỏ qua (50 000 entry không đổi ⇒ không 50 000 UPDATE); mất lease phát hiện trễ tối đa ~5 s.
- DEVIATION (W1, theo review phiên chính): mỗi lần chạy có hạn `Knowledge:ConnectorRunTimeoutMinutes` (mặc định 30) — hết hạn ⇒ run `failed` `KNOWLEDGE_CONNECTOR_LIMIT: the run took longer…`, không mirror; `ConnectorIo.ReadAllAsync` (file hợp đồng W0) thêm tham số tuỳ chọn `TimeSpan timeout` (mặc định 2 phút) ⇒ đọc thân quá hạn ném `KNOWLEDGE_CONNECTOR_SOURCE: reading the document took too long`; provider không cần đổi lời gọi.
- DEVIATION (W1, theo review phiên chính): sửa connector có bí mật mà đổi host của `Endpoints(config)` với ô bí mật trống ⇒ `VALIDATION_FAILED` (bắt nhập lại bí mật), không gửi bí mật cũ tới host mới.
- DEVIATION (W1): `FinishConnectorRun` chỉ đóng run khi còn giữ lease (kịch bản "lease sai không đổi gì"); worker bị chiếm lease không ghi gì, run của nó đã bị claim mới đánh `KNOWLEDGE_CONNECTOR_INTERRUPTED`.
- DEVIATION (W1): kịch bản "archive rỗng" của `knowledge_connector_git_end_to_end_mirror` dùng archive chỉ có `logo.png` (bị lọc đuôi): tarball không entry nào bị provider Git coi là `not a valid tar.gz` (run `failed`, cũng không xoá) — server Git thật luôn có thư mục gốc.
- Review W1 (bảo mật + dữ liệu): 4 lỗi chặn giao W1 sửa (TestConnector đổi host dùng bí mật cũ; Finish ghi đè cursor/next_run_at sau Update; mirror xoá nguồn đã tách/sau khi mất lease; rò file khi lỗi giữa chừng). BACKLOG: không có heartbeat nền khi provider im lâu (lease hết hạn, hai run song song, ghi vẫn an toàn); purge luôn lỗi chặn purge khác; push vào connector đã xoá trả SOURCE_BUSY thay vì NOT_FOUND; `ConnectorErrors.cs:19` nối thông điệp InvalidOperationException vào run.error.
- Lượt stack phiên chính (AOT osx-arm64, 0 IL): kịch bản gRPC 35/35 gồm `knowledge_push_folder_real_stack`; UI tab Connector với server thật: tạo push, xem trước cron `0 2 * * 1-5` (3 lần kế đúng), hướng dẫn push, xoá; 390 px không tràn.
- 2026-12-02 W1 sửa theo review chéo (4 lỗi chặn): TestConnector không mở bí mật đã lưu khi host đổi; run không ghi đè cursor/next_run_at của connector sửa trong lúc chạy (`updated_at <= started_at`); mirror giữ lease trước mỗi lần xoá và xoá qua `DeleteConnectorSource.sql` (lọc `connector_id`); file mới bị xoá khi ghi nguồn lỗi, dọn sau commit dùng `CancellationToken.None`. Thêm: `ConnectorSession.PrintMembers` không in bí mật, `UpsertDocument` từ chối ký tự điều khiển. Build 0 lỗi, CodeGate 0, scenarios `--pg` 177/177.
- DEVIATION (W1): `ConnectorSession.cs` (file hợp đồng W0) thêm `PrintMembers` để `ToString()` không in `Secret`/`Config`; chữ ký record không đổi.
- Lượt stack qua Ollama infra (qwen3:8b, tunnel SSH, không dùng GPU local): push 54 tài liệu được nhận; 14 ready rồi kẹt vì một lời gọi trích đồ thị treo 16 phút (Ollama log `16m4s`). BACKLOG (có từ GĐ1/2, không do C-55): trích đồ thị không có hạn thời gian cho mỗi lời gọi LLM, một lời gọi treo chặn hàng đợi của workspace (WorkspaceConcurrency=1). `ReadyWait` kịch bản nâng lên 20 phút.
- D23 PASS (stack thật, AOT): push 54 tài liệu `.md`, embedding thật bge-m3 (1024 chiều) qua tunnel SSH tới Ollama infra, `Knowledge:GraphMaxCalls=0` (không gọi LLM): 54/54 ready, kịch bản gRPC 35/35.
- Rà soát cuối (phiên chính sửa): timeout HttpClient của một tài liệu chỉ đếm `failed` cho tài liệu đó, thông điệp LIMIT chỉ khi hết hạn chạy thật; `DeleteConnector` đánh dấu xoá trước rồi mới tách nguồn; `ListSources`/`GetSource` bỏ tên connector đã xoá; plan bỏ đường dẫn tuyệt đối. BACKLOG: chạm đúng `MaxDocuments` ở entry cuối vẫn thành `partial`.
- Quyết định chủ repo (2026-12-02): kiểm Qdrant trên prod để sau; store mặc định giữ builtin Postgres (pgvector).

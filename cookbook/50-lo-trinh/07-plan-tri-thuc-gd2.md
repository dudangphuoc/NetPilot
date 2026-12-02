# PLAN-tri-thuc-gd2 — Store vector theo workspace, gói chunk, chuyển store, Qdrant, hạn mức

## Mục tiêu
Giai đoạn 2 của [20/12](../20-kien-truc/12-tri-thuc-mo-rong.md) (người dùng duyệt 2026-12-02): mỗi workspace dùng một vector store
(pgvector sẵn có, Postgres pgvector ngoài, Qdrant); store do quản trị hệ thống (dùng chung) hoặc quản trị workspace (riêng) khai báo;
gói chunk là nguồn sự thật để chuyển store không nhúng lại; hạn mức theo workspace; tab "Hạ tầng" trong Tri thức. Đồ thị giữ ở DB chính.
Commit vào branch `feat/knowledge-phase1` (PR 25) khi người dùng bảo.

## Khảo sát (số liệu có nguồn)
- GĐ1: `Stores/PgVectorIndex.cs`, `Stores/IVectorIndex.cs`, `Ingestion/SourceProcessor.cs`, bảng `knowledge.chunk_vectors` (`db/knowledge/202612021000_partition_graph.sql`).
- Blob: `src/Modules/Copilot.Modules.Files/Storage/IFileBlobStore.cs` (Put theo fileId, Get theo key), `S3BlobStore`, `RowBlobStore`; chọn bằng `Files:Store` (`FilesModule.cs:34-38`).
- Niêm phong bí mật: `src/Framework/Copilot.Security/SecretBox.cs` (`Seal(plaintext, owner)`), đăng ký ở `ToolsModule.cs:20`.
- Audit AOT `Qdrant.Client` 1.20.0 (2026-12-02): publish AOT 0 cảnh báo IL **khi** Google.Protobuf 3.36.2 + Grpc.Net.Client 2.85.0 (bản trung tâm); để transitive 3.31.0 thì IL3050. `SearchAsync` obsolete → dùng `QueryAsync`.
- Qdrant thật: cụm k3s prod, namespace `qdrant`, `qdrant/qdrant:v1.17.1`, cần API key. Ollama (bge-m3) ở máy infra, không mở cổng ra host.
- Wave 0 (phiên chính, xong): proto `KnowledgeService` thêm `ListStores/SaveStore/DeleteStore/TestStore/GetWorkspaceStore/SetWorkspaceStore/SetQuota`
  + message `KnowledgeStore`, `KnowledgeQuota`, `WorkspaceStoreStatus`; TS đã sinh; interface `Stores/IVectorStore.cs`, `IVectorStoreFactory.cs`,
  `VectorStoreSettings.cs`, `SourceMeta.cs`, `VectorChunk.cs`, `VectorHit.cs`.

## QUYẾT ĐỊNH ĐÃ CHỐT
- D1 Migration mới `db/knowledge/202612030900_knowledge_stores.sql`:
  `knowledge.stores (id uuid PK, workspace_id uuid NULL REFERENCES iam.workspaces, kind text CHECK IN ('builtin','pgvector','qdrant'), name text, endpoint text NOT NULL DEFAULT '',
  collection text NOT NULL DEFAULT '', secret bytea, key_version int, secret_hint text NOT NULL DEFAULT '', is_default bool NOT NULL DEFAULT false, created_by uuid, created_at, updated_at, deleted_at)`;
  một hàng seed `builtin` id `00000000-0000-0000-0000-0000000000b1`, tên "Postgres (built-in)", `is_default = true`; unique partial một default.
  `knowledge.workspace_stores (workspace_id PK, store_id, state CHECK IN ('active','migrating','failed'), target_store_id, sources_total, sources_done, error, locked_at, updated_at)`.
  `knowledge.packs (workspace_id, source_id, content_hash, chunks int, bytes bigint, blob_key text, content bytea, created_at, PK (workspace_id, source_id))`.
  `knowledge.quota_default (id smallint PK CHECK (id = 1), max_chunks bigint, max_pack_bytes bigint)` seed (1, 0, 0); `knowledge.workspace_quotas (workspace_id PK, max_chunks, max_pack_bytes)`. 0 = không giới hạn.
- D2 Không có hàng `workspace_stores` = dùng store `is_default`. Nguồn `instance_wide` **luôn** ở store builtin (tìm toàn hệ thống như C-48).
- D3 Hợp đồng provider = interface Wave 0. `VectorChunk.Embedding` là `float[]`. `IVectorStoreFactory` đăng ký DI (`services.AddSingleton<IVectorStoreFactory, …>()`) theo `Kind`.
  Core có `VectorStoreRegistry` (cache theo store id, xoá cache khi SaveStore/DeleteStore) và façade `IVectorIndex` (đổi chữ ký nếu cần) để `SourceProcessor`/`KnowledgeSearch` không biết provider.
- D4 Provider `builtin` = code `PgVectorIndex` hiện tại chuyển thành `IVectorStore` (bảng `knowledge.chunk_vectors`). Provider `pgvector` (Postgres ngoài) nằm trong module Knowledge:
  `secret` = connection string (niêm phong), `endpoint` hiển thị = host:port tách từ connection string, `collection` = schema (mặc định `copilot_knowledge`);
  `EnsureAsync` tạo extension `vector` (nếu chưa có), schema, bảng `chunk_vectors` partition HASH(workspace_id) 32 + HNSW như builtin. SQL nằm trong `.sql` (tìm cách chạy file `.sql` của module trên data source riêng; không viết SQL trong C#).
- D5 Provider `qdrant` = project mới `src/Modules/Copilot.Modules.Knowledge.Qdrant` (module `knowledge-qdrant`, layer Foundation, uses `knowledge`), `Qdrant.Client` 1.20.0
  (thêm vào `Directory.Packages.props`), tham chiếu **trực tiếp** `Google.Protobuf` và `Grpc.Net.Client`. Một collection mỗi store (`collection`, mặc định `copilot_knowledge`):
  vector 1024 cosine, `on_disk = true`, scalar int8 quantization `always_ram`; payload `workspace_id` (keyword, `is_tenant = true`), `source_id` (keyword), `owner_user_id`, `thread_id`
  (chuỗi rỗng khi null, keyword), `instance_wide` (bool), `ordinal`, `text`, `text_hash`. Point id = chunk id. Lọc: `workspace_id` khớp **bắt buộc**, `owner_user_id ∈ {"", user}`,
  `thread_id ∈ {"", thread}`. Search = `QueryAsync`; export = scroll theo ws+source có vector; count chính xác theo ws; drop = delete theo filter ws. `secret` = API key; `endpoint` = URL gRPC.
- D6 Gói chunk (nguồn sự thật): định dạng nhị phân gzip `CKP1` | int32 count | mỗi chunk: guid id, int32 ordinal, string text_hash, string text (UTF-8, int32 độ dài), 1024 × `Half`.
  Ghi mỗi lần nạp/xử lý lại (sau khi nhúng). `Files:Store = s3` → object key `knowledge/{ws}/{source}.ckp` (thêm Put/Get/Delete theo key vào `IFileBlobStore`), ngược lại `packs.content`.
  Xoá nguồn → xoá gói. Dùng lại embedding = gói cũ của chính nguồn (theo `text_hash`) ∪ `ExistingEmbeddings` khi store đang dùng là builtin.
- D7 Ghi chỉ mục: store đang dùng; khi `state = migrating` ghi **kép** vào cả store đích. Đọc (search) chỉ store đang dùng.
- D8 Chuyển store: `SetWorkspaceStore` → `state = migrating`, `target_store_id`, `sources_total` = số nguồn ready không instance-wide. `StoreMoveWorker` (hosted, 5 s, claim SKIP LOCKED + lease `locked_at` 5 phút):
  target.EnsureAsync → mỗi nguồn: đọc gói (thiếu → `ExportSourceAsync` từ store cũ rồi ghi gói) → target.ReplaceSourceAsync → `sources_done++`. Xong: target.CountAsync == tổng chunk các nguồn đó
  → `store_id = target`, `state = active` → old.DropWorkspaceAsync (builtin: chỉ chunk không instance-wide). Lỗi → `state = failed`, `error`, store giữ nguyên; gọi lại SetWorkspaceStore để thử lại. Đang migrating thì SetWorkspaceStore trả `KNOWLEDGE_STORE_BUSY`.
- D9 Quyền: store instance (tạo/sửa/xoá/default) + `SetQuota` = quản trị hệ thống. Store của workspace + `SetWorkspaceStore` = `workspace.manage` của workspace đó; chỉ chọn store instance hoặc store của chính workspace.
  `ListStores`/`GetWorkspaceStore`/`TestStore` = `knowledge.manage`. Không xoá store đang được workspace dùng (`KNOWLEDGE_STORE_IN_USE`); không xoá/sửa kind store builtin.
- D10 Bảo mật endpoint: store của **workspace** không được trỏ tới địa chỉ loopback/private/link-local/metadata (phân giải DNS rồi kiểm) trừ khi `Knowledge:AllowPrivateStoreHosts = true`
  (mặc định false; `appsettings.Development.json` true). Store instance không bị chặn. Bí mật niêm phong bằng `SecretBox.Seal(secret, storeId)`, `secret_hint` = 4 ký tự cuối; không bao giờ trả bí mật ra API/log.
- D11 Hạn mức: hiệu lực = `workspace_quotas` nếu có, không thì `quota_default`. Dùng: chunk = tổng `sources.chunks` chưa xoá của workspace; dung lượng = tổng `packs.bytes`.
  `AddSource` từ chối `KNOWLEDGE_QUOTA` khi đã chạm hạn; `SourceProcessor` sau khi chia chunk: dùng (trừ nguồn này) + số chunk mới > hạn → nguồn `failed` với lỗi bắt đầu bằng `KNOWLEDGE_QUOTA`.
- D12 gRPC: map đủ 7 RPC trong `KnowledgeGrpcService`. Proto đã chốt (Wave 0), không sửa proto (cần thì ghi DEVIATION và báo).
- D13 UI: tab thứ tư "Hạ tầng" trong trang Tri thức (`web/apps/admin-dashboard/src/pages/knowledge/StoreTab.tsx` + file con): thẻ trạng thái (store đang dùng, tiến độ chuyển, lỗi,
  chunk / dung lượng gói so với hạn mức, thanh tiến độ); danh sách store (dùng chung / của workspace) với Thêm/Sửa (form kind → trường phù hợp: Qdrant: URL + API key + collection;
  Postgres ngoài: connection string + schema), Kiểm tra kết nối, Xoá, "Dùng cho workspace này" (xác nhận: sẽ chuyển dữ liệu); quản trị hệ thống: đặt mặc định, hạn mức mặc định và hạn mức workspace.
  Đang migrating thì tự làm mới 2 s. Ô bí mật dạng password, sửa để trống = giữ. Màn hẹp 390 không cuộn ngang. Chuỗi `t()` tiếng Việt + EN.
- D14 Ghi quyết định **C-54** và cập nhật tài liệu (Wave 4).

## Luật xử lý mơ hồ
Chọn theo *an toàn hơn > tiện hơn*, *đo được > suy diễn*, *ít bề mặt công khai > nhiều*; làm tiếp; ghi một dòng `DEVIATION` vào RUN-LOG. Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug
- Đồ thị không chuyển store (ở DB chính). Nguồn instance-wide luôn ở builtin.
- Nguồn có từ trước chưa có gói; gói được tạo khi xử lý lại hoặc khi chuyển store (xuất từ store cũ).
- Xoá mềm workspace chưa dọn dữ liệu tri thức.
- Không có mã hoá phía client cho dữ liệu trong store của khách (họ tự quản lý hạ tầng).
- Store đổi endpoint khi đang có dữ liệu: dữ liệu ở endpoint cũ không tự chuyển (người dùng phải tạo store mới rồi chuyển).

## Ownership
| Wave | File |
|---|---|
| W0 (xong) | `proto/copilot/v1/knowledge.proto`, `web/packages/client/src/gen/**`, `src/Modules/Copilot.Modules.Knowledge/Stores/{IVectorStore,IVectorStoreFactory,VectorStoreSettings,SourceMeta,VectorChunk,VectorHit}.cs` |
| W1 core | `db/knowledge/202612030900_knowledge_stores.sql`, `src/Modules/Copilot.Modules.Knowledge/**` (trừ 6 file W0, được sửa nếu thật cần — ghi DEVIATION), `src/Modules/Copilot.Modules.Files/Storage/**`, `src/Channels/Copilot.Channels.Connect/KnowledgeGrpcService.cs`, `tools/Copilot.Scenarios/KnowledgeScenarios*.cs`, `tools/Copilot.Scenarios/IdentityScenarios.cs`, `src/Hosts/Copilot.Server/appsettings.Development.json` |
| W2 Qdrant | `src/Modules/Copilot.Modules.Knowledge.Qdrant/**` (mới), `Directory.Packages.props`, `Copilot.slnx`, `modules.json`, `src/Hosts/Copilot.Server/Copilot.Server.csproj`, `tools/Copilot.Scenarios/Copilot.Scenarios.csproj` (nếu cần tham chiếu) |
| W3 UI | `web/apps/admin-dashboard/src/pages/Knowledge.tsx`, `web/apps/admin-dashboard/src/pages/knowledge/**` (mới), `web/packages/ui/src/locales/en.ts` |
| W4 docs | `cookbook/00-tong-quan/03-quyet-dinh.md`, `cookbook/20-kien-truc/09-tri-thuc.md`, `cookbook/20-kien-truc/12-tri-thuc-mo-rong.md`, `cookbook/60-van-hanh/01-infra-va-node.md`, `cookbook/README.md` |

W1–W4 chạy **song song** (không chung file). W2 chỉ phụ thuộc interface W0. Kiểm stack (phiên chính) sau W1 + W2 + W3.

## Luật chung
Đọc `CLAUDE.md`. Mã tiếng Anh, **không comment** trong `.cs/.ts/.tsx`, mỗi type một file. SQL chỉ trong `.sql` có header `-- copilot:query`; bảng có `workspace_id` phải lọc hoặc
`-- copilot:no-workspace <lý do>`. Migration không DROP, không sửa file cũ. AOT: không reflection. Build đa luồng. **Không commit, không stash, không đổi branch.** Chỉ sửa file của wave.
Container tạm phải `docker rm -f` khi xong. Không in hay ghi bí mật ra log/tài liệu.

## Wave 1 — core
### Prompt sub-agent (dev:dev)
Thực hiện D1–D4, D6–D12. Bước: migration → SQL + `Persistence/*Sql.cs` → `VectorStoreRegistry`, factory `builtin` + `pgvector`, façade → gói chunk (`Ingestion/ChunkPack*.cs`, blob theo key) →
`SourceProcessor` (gói, dùng lại embedding, ghi kép, hạn mức) → `StoreMoveWorker` → command/query cho 7 RPC + quyền (D9, D10) → `KnowledgeGrpcService` → scenarios:
`knowledge_store_move_builtin_to_external_pgvector` (Postgres ngoài = database khác trên cùng server scenarios, tạo trong scenario và dọn), `knowledge_quota_blocks_ingest`,
`knowledge_workspace_store_rejects_private_host` (khi cờ tắt), `knowledge_store_secret_never_returned`; cập nhật số migration trong `IdentityScenarios` (+1).
Embedding cho scenarios: nếu không có bge-m3 thì dùng server embedding giả như GĐ1 và ghi rõ.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → 0 vi phạm
- Migration áp trên DB trống và trên DB đã có dữ liệu GĐ1
- Scenarios `knowledge_*` PASS (ghi rõ embedding thật hay giả)

## Wave 2 — provider Qdrant
### Prompt sub-agent (dev:dev)
Thực hiện D5 (+ D3 cho cách đăng ký). Project mới theo mẫu module khác (`[assembly: HarnessModule(...)]`, `IHarnessModule.Register`), đăng ký `IVectorStoreFactory` Kind `qdrant`;
thêm vào `Copilot.slnx`, `modules.json`, `Copilot.Server.csproj`. Không có Qdrant thật trên máy: viết đúng API, build + publish AOT kiểm 0 cảnh báo IL. Phiên chính sẽ kiểm trên Qdrant thật.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0; CodeGate 0 vi phạm
- `dotnet publish src/Hosts/Copilot.Server -c Release -r osx-arm64 -o <scratch> 2>&1 | grep -cE 'IL[0-9]{4}'` → 0; sau đó `git checkout -- '**/packages.lock.json'` nếu publish làm đổi lock
- cổng slnx: mọi csproj có trong `Copilot.slnx`

## Wave 3 — UI tab Hạ tầng
### Prompt sub-agent (dev:dev)
Thực hiện D13 theo hợp đồng TS đã sinh (`web/packages/client/src/gen/copilot/v1/knowledge_pb.ts`; gọi `api.knowledge.*`). Quyền hiển thị: `useSession().me.isInstanceAdmin`, `useCan()("workspace.manage")`.
### Checklist
- `cd web && npx tsc --noEmit -p apps/admin-dashboard && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error` → exit 0

## Wave 4 — tài liệu
### Prompt sub-agent (docs:docs-writer)
C-54 (2026-12-02) tóm D1–D11; cập nhật `09-tri-thuc.md` (store, gói, chuyển store, hạn mức, bảo mật endpoint), `12-tri-thuc-mo-rong.md` (GĐ2 đang triển khai), `60-van-hanh/01-infra-va-node.md`
(cách khai báo store Qdrant/Postgres ngoài trong Admin, cờ `Knowledge:AllowPrivateStoreHosts`), README nếu có bảng.

## Review chéo
| Wave | Reviewer |
|---|---|
| W1 | review:reviewer (rò workspace, bí mật, SSRF, mất dữ liệu khi chuyển store, race worker) |
| W2 | review:reviewer (lọc tenant bắt buộc, null payload, AOT) |
| W3 | review:reviewer |
| W4 | review:plan-reader |

## RUN-LOG
- 2026-12-02 W0 xong: proto 7 RPC + TS gen + 6 interface Stores; buf lint, build module xanh.
- 2026-12-02 W2 xong: `Copilot.Modules.Knowledge.Qdrant` (module `knowledge-qdrant`), build + CodeGate xanh, publish AOT 0 IL; chưa chạy trên Qdrant thật.
- DEVIATION (W2): `Qdrant.Client` 1.20 đánh dấu `VectorParams.OnDisk` và `ScalarQuantization.AlwaysRam` là obsolete (thay bằng `Memory`); đặt cả hai (`Memory = Cold` + `OnDisk = true`, `Memory = Pinned` + `AlwaysRam = true`, `#pragma warning disable CS0612` hẹp) để server Qdrant cũ chưa biết `memory` vẫn nhận đúng cấu hình.
- DEVIATION (W2): `QdrantVectorStore` giữ một `QdrantClient` (kênh gRPC) và hiện thực `IDisposable` (hợp đồng `IVectorStore` không có); `VectorStoreRegistry` (W1) cần `(store as IDisposable)?.Dispose()` khi xoá cache.
- DEVIATION (W2): `EnsureAsync` chỉ tạo payload index còn thiếu (đọc `payload_schema`), kiểm cả số chiều và distance Cosine, collection dùng named vectors cũng bị từ chối (`KNOWLEDGE_STORE_INCOMPATIBLE`); tạo collection bị đua giữa hai node thì chấp nhận nếu collection đã tồn tại. Endpoint có userinfo hoặc scheme khác http/https bị từ chối (`VALIDATION_FAILED`); thiếu cổng thì dùng 6334. Search không lọc `instance_wide` (D2: nguồn instance-wide không bao giờ vào Qdrant).
- DEVIATION (W3): store builtin không có nút Sửa (chỉ Kiểm tra / Đặt mặc định); ô "Mặc định cho workspace mới" không bỏ chọn được trên store đang mặc định (tránh trạng thái không có default) — đổi default bằng cách đặt store khác.
- DEVIATION (W3): nút Xoá bị khoá khi `workspaces > 0` hoặc store đang dùng/đang là đích chuyển (server vẫn là nơi chặn `KNOWLEDGE_STORE_IN_USE`). DeleteStore gửi `workspace_id` = chủ store (rỗng cho store dùng chung); TestStore gửi workspace hiện tại.
- DEVIATION (W3): hạn mức nhập dung lượng theo MB (đổi sang byte khi gửi); pgvector gửi lại `endpoint` cũ khi sửa (server tự tách host từ connection string). Header trang Tri thức vẫn ghi "(pgvector)" — chưa sửa.
- 2026-12-02 W1 xong: migration `202612030900_knowledge_stores.sql`, registry/façade/builtin + pgvector ngoài, gói CKP1, hạn mức, `StoreMover`/`StoreMoveWorker`, 7 RPC, 4 kịch bản; build 0 lỗi, CodeGate 0, scenarios 155/155 (embedding giả `fake/embed.py`, không phải bge-m3), migration áp trên DB trống và DB có dữ liệu GĐ1.
- DEVIATION (W1): `tools/Copilot.Scenarios/RunsFixture.cs` thêm `Security:SecretKeys` (ngoài Ownership) — module Knowledge cần `SecretBox`, fixture chưa có khoá.
- DEVIATION (W1): `IVectorIndex` đổi chữ ký (float[], `SourceMeta`, thêm `ReusableEmbeddingsAsync`/`ChunksAsync`); `SourceDetail.Chunks` thành `List<VectorChunk>`; `ChunkInput`, `ChunkRow`, `PgVectorIndex`, `SearchChunks.sql`, `ListChunks.sql` bỏ. 6 interface W0 giữ nguyên.
- DEVIATION (W1): đổi store mặc định → trước đó ghim (`workspace_stores`) mọi workspace có nguồn mà chưa có hàng vào store mặc định cũ, để dữ liệu không "biến mất" (D2 chỉ nói không có hàng = dùng mặc định).
- DEVIATION (W1): bỏ chọn mặc định trên store đang mặc định bị bỏ qua (luôn phải có một mặc định; đặt store khác làm mặc định thay vì tắt).
- DEVIATION (W1): `secret_hint` chỉ trả khi bí mật ≥ 12 ký tự (ngắn hơn thì rỗng, tránh lộ gần hết bí mật); `endpoint` của pgvector = `host:port/database`.
- DEVIATION (W1): kết thúc chuyển store: còn nguồn queued/processing thì hoãn ~10 s; số chunk lệch thì xoá ở store đích chunk của nguồn đã xoá/failed rồi đếm lại; nguồn `failed` không chuyển theo (xử lý lại để có lại vector).
- DEVIATION (W1): `ListStores` trả `workspaces = 0` cho store dùng chung khi người gọi không phải quản trị hệ thống (không lộ số workspace khác dùng store).
- DEVIATION (W1): cache store trong registry kiểm lại `updated_at` mỗi 30 s (nhiều node thấy store đổi cấu hình); thay/xoá thì `Dispose` store cũ (theo W2).
- 2026-12-02 W1 sửa sau review (4 lỗi chặn + nit): lease `workspace_stores.lease_id` cho mỗi lần claim (progress/finish/fail/defer phải khớp lease, kiểm trước mỗi nguồn); xuất từ store cũ phải ra đúng `sources.chunks` (khác/0 → failed, không ghi gói rỗng, không Replace rỗng); gói xuất chỉ chèn nếu chưa có; object S3 mỗi lần ghi một key mới, xoá object cũ sau khi thay; `KNOWLEDGE_STORE_SAME_LOCATION` (pgvector trỏ DB chính khi SaveStore; đích trùng vị trí với store hiện tại khi SetWorkspaceStore); chống DNS rebinding (pgvector: Host thay bằng IP đã kiểm; Qdrant: `ConnectCallback` kiểm IP mỗi lần nối); IPv6 nhúng IPv4 bị chặn; giải nén gói có trần; processor kiểm `max_pack_bytes`. Scenarios 156/156 (embedding giả), CodeGate 0, migration áp lại trên DB trống và DB có dữ liệu GĐ1.
- DEVIATION (W1, thay dòng cũ): `secret_hint` của pgvector = `Username@Host`; Qdrant = `…` + 4 ký tự cuối khi key ≥ 12 ký tự.
- DEVIATION (W1, thay dòng cũ): xong chuyển store thì chỉ xoá ở store cũ các nguồn đã chép (`DeleteSourceAsync` từng nguồn), không gọi `DropWorkspaceAsync`.
- DEVIATION (W1, thay dòng cũ): registry so "dấu vân tay" cấu hình (kind, endpoint, collection, bí mật niêm phong) thay vì `updated_at` (đổi tên không dựng lại store); store bị thay/xoá được `Dispose` sau 15 phút, mover lấy lại store từ registry ở mỗi nguồn.
- DEVIATION (W0 + W2): `VectorStoreSettings` thêm tham số tuỳ chọn `StoreHostGuard? Guard = null` (khác null = store của workspace, phải nối qua guard); sửa `QdrantVectorStore` dựng `GrpcChannel` với `SocketsHttpHandler.ConnectCallback` + interceptor `api-key` khi có guard.
- DEVIATION (W1): store pgvector của workspace bị ghim IP nên `SslMode=VerifyFull` (kiểm tên máy trong chứng chỉ) sẽ lỗi; dùng `Require`/`VerifyCA`. Npgsql không có tuỳ chọn tách tên TLS khỏi Host.
- DEVIATION (W1): `TestStore` trả lỗi chung `KNOWLEDGE_STORE_UNREACHABLE` cho lỗi mạng/xác thực (chi tiết chỉ ghi log); lỗi `AppException` (`KNOWLEDGE_STORE_HOST`, `KNOWLEDGE_STORE_INCOMPATIBLE`, `VALIDATION_FAILED`) vẫn trả mã + thông điệp.
- 2026-12-02 W1 sửa review vòng 2: mover đọc lại nguồn trước mỗi lần chép (đã xoá / không còn ready → bỏ qua; xuất lệch chỉ lỗi khi nguồn vẫn ready, không đổi và chưa có gói); đọc gói gặp 404 thì đọc lại hàng gói (tối đa 4 lần); Finish giữ lease, dọn store cũ theo lease (`HoldStoreLease` trước mỗi nguồn) rồi `ReleaseStoreLease`, `StartStoreMove`/`KeepWorkspaceStore` từ chối (BUSY) khi lease còn hạn; pgvector ghim mọi IP hợp lệ (sắp xếp), kiểm lại mỗi 30 s, tập IP đổi thì dựng store mới; `UseProxy = false` cho đường có guard (`StoreHostGuard.CreateHandler`); Verify đọc lại trạng thái, hoãn khi có nguồn ready mới chưa chép. Scenarios 156/156 (embedding giả), CodeGate 0.
- DEVIATION (W1): chuyển xong chỉ dọn ở store cũ các nguồn đã chép trong lượt đó; nguồn được ghi kép trong lúc chuyển còn bản thừa ở store cũ (không ai đọc).
- DEVIATION (W1): lượt chuyển chết sau Finish giữ lease tới 5 phút, trong thời gian đó chọn store trả `KNOWLEDGE_STORE_BUSY`.
- 2026-12-02 Kiểm cuối (phiên chính): build 0 lỗi; CodeGate 0; buf lint; i18n 1048 key; strip-comments 0; tsc admin-dashboard; publish AOT osx-arm64 0 cảnh báo IL (lock do publish đã hoàn lại, chỉ giữ lock Server + project Qdrant); scenarios 156/156 (W1, embedding giả).
- 2026-12-02 Stack thật (AOT, Postgres tạm, embedding giả, model chat local): tab Hạ tầng ở 1440 và 375 px không cuộn ngang; thêm store pgvector trỏ DB chính → `KNOWLEDGE_STORE_SAME_LOCATION`; thêm store DB ngoài, kiểm tra kết nối 65 ms; hint `copilot@127.0.0.1`; chuyển builtin → ngoài (6 chunk sang, DB chính 0, tìm thử ra kết quả) và ngược lại (6 chunk về, ngoài 0, lease nhả, log không lỗi). Đã dọn container/tiến trình.
- 2026-12-02 Chưa kiểm: Qdrant thật (cần API key thử trên cụm prod), gói trên S3, hai node tranh lease, ghim IP tới host công khai.
- BACKLOG: kịch bản hai mover tranh lease; kịch bản 404 S3 khi đọc gói; `SetWorkspaceStore` SAME_LOCATION bằng kịch bản; nguồn ghi kép còn bản thừa ở store cũ (dọn định kỳ); `ListStores` hiện "0 workspace đang dùng" cho builtin khi workspace chưa có hàng `workspace_stores`.

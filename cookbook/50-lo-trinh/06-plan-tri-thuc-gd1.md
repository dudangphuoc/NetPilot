# PLAN-tri-thuc-gd1 — Tri thức giai đoạn 1: vector partition, graph bảng quan hệ, ingest gia tăng, UI Đồ thị

## Mục tiêu
Triển khai giai đoạn 1 của [20/12](../20-kien-truc/12-tri-thuc-mo-rong.md) (người dùng duyệt 2026-12-02): vector chia partition theo
workspace + `halfvec`, đồ thị thực thể bằng bảng Postgres thay AGE, nhúng lại chỉ chunk đổi, worker song song công bằng giữa
workspace, giao diện `IVectorIndex`/`IGraphIndex`, làm lại tab Đồ thị. **Không commit** (người dùng sẽ bảo).

## Khảo sát (số liệu có nguồn)
- Chunk: một bảng `knowledge.chunks`, `vector(1024)`, một HNSW — `db/knowledge/202611261500_knowledge.sql:31-42`.
- Graph: một graph AGE `kgraph`, lọc thuộc tính `ws`, cypher dựng trong C# — `src/Modules/Copilot.Modules.Knowledge/Graph/GraphStore.cs:12-49,69-79`.
- Tìm: `Sql/Knowledge/SearchChunks.sql` lọc `(workspace_id = @ws OR instance_wide)` → không cắt partition được.
- Worker tuần tự một nguồn/lần, lấy nguồn cũ nhất mọi workspace — `Ingestion/KnowledgeWorker.cs:283-287`, `Sql/Knowledge/ClaimSource.sql`.
- Xử lý lại nhúng lại toàn bộ — `Ingestion/SourceProcessor.cs:337`.
- UI: `web/apps/admin-dashboard/src/pages/ForceGraph.tsx` kẹp toạ độ vào `[-480,420]×[-280,280]` (dòng cuối `layout`) trong viewBox cố định → node dồn mép.
- Migration chạy theo timestamp, mỗi file một transaction (`src/Framework/Copilot.Data/ScriptRunner.cs`); CodeGate cấm `DROP TABLE/COLUMN` (CPMIG001).
- Dùng ngoài module: `src/Channels/Copilot.Channels.Connect/FlowStats.cs:27,53` (đếm `knowledge.chunks`, `kgraph`), `KnowledgeGrpcService.cs:71-81`, `tools/Copilot.Scenarios/KnowledgeScenarios.cs`.
- Mốc: `dotnet build Copilot.slnx` exit 0; CodeGate 0 vi phạm (2026-12-02).

## QUYẾT ĐỊNH ĐÃ CHỐT
- D1 Migration mới `db/knowledge/202612021000_partition_graph.sql` (một file). Không sửa migration cũ, không `DROP TABLE/COLUMN`.
- D2 Bảng chunk mới `knowledge.chunk_vectors` `PARTITION BY HASH (workspace_id)` 32 partition (`chunk_vectors_p00`…`p31`, tạo bằng vòng `DO`).
  Cột: `id uuid, source_id uuid NOT NULL REFERENCES knowledge.sources(id) ON DELETE CASCADE, workspace_id uuid NOT NULL, thread_id uuid,
  owner_user_id uuid, instance_wide boolean NOT NULL DEFAULT false, ordinal int NOT NULL, text text NOT NULL, text_hash text NOT NULL,
  embedding halfvec(1024) NOT NULL, created_at timestamptz NOT NULL`, `PRIMARY KEY (workspace_id, id)`.
  Index (tạo **sau** khi chép dữ liệu): HNSW `(embedding halfvec_cosine_ops)`; `(workspace_id, source_id, ordinal)`; `(workspace_id, text_hash)`;
  `(workspace_id, owner_user_id, thread_id)`; partial `(id) WHERE instance_wide`.
  Chép từ `knowledge.chunks` (`text_hash = encode(sha256(convert_to(text,'UTF8')),'hex')`, `embedding::halfvec`), rồi `TRUNCATE knowledge.chunks`.
  Bảng cũ để trống, không còn mã nào đọc/ghi.
- D3 Đồ thị bằng bảng, đều `PARTITION BY HASH (workspace_id)` 16 partition:
  `knowledge.entities (workspace_id, id uuid, key text, name text, type text, created_at, updated_at, PK (workspace_id, id), UNIQUE (workspace_id, key))`;
  `knowledge.entity_sources (workspace_id, entity_id, source_id, PK (workspace_id, entity_id, source_id))` + index `(workspace_id, source_id)`;
  `knowledge.relations (workspace_id, from_id, to_id, type text, source_id, PK (workspace_id, from_id, to_id, type, source_id))` + index
  `(workspace_id, to_id)`, `(workspace_id, source_id)`. `CREATE EXTENSION IF NOT EXISTS pg_trgm` + GIN `(key gin_trgm_ops)` trên `entities`.
  Không FK sang `sources` (xoá theo nguồn do mã làm).
- D4 Chép đồ thị cũ trong migration từ `ag_catalog.cypher('kgraph', …)`: thực thể có `ws` là uuid hợp lệ; quan hệ nối theo `(ws, key)`;
  `entity_sources` lấy từ `source` của quan hệ (cả hai đầu). Thực thể không có quan hệ nào **không** chép (không biết nguồn). Đổi agtype
  → text bằng `(x::text)::jsonb #>> '{}'`. Bọc trong `DO $$ … IF EXISTS (SELECT 1 FROM ag_catalog.ag_graph WHERE name = 'kgraph') …`.
  Graph `kgraph` giữ nguyên (không drop).
- D5 `ALTER TABLE knowledge.sources ADD COLUMN content_hash text NOT NULL DEFAULT ''` (sha256 của chuỗi các `text_hash` nối bằng `\n`);
  index `(workspace_id) WHERE status = 'processing'`.
- D6 Giao diện trong module, thư mục `Stores/`, mỗi type một file: `IVectorIndex` + `PgVectorIndex`; `IGraphIndex` + `PgGraphIndex`.
  Đăng ký singleton trong `KnowledgeModule`. Mọi hàm nhận `Guid workspaceId` đầu tiên. Xoá `Graph/GraphStore.cs`; `DataSources.Graph` không còn dùng trong module.
  - `IVectorIndex`: `ReplaceSourceAsync(ClaimedSource s, IReadOnlyList<ChunkInput> chunks, ct)`, `DeleteSourceAsync(ws, sourceId, ct)`,
    `ExistingEmbeddingsAsync(ws, string[] hashes, ct) → Dictionary<string,string>` (hash → vector text), `SearchAsync(ws, userId?, threadId?, string vector, int limit, ct) → List<HitRow>`.
  - `IGraphIndex`: `MergeAsync(ws, sourceId, entities, relations, ct) → int relations`, `DeleteSourceAsync(ws, sourceId, ct)`,
    `NeighborsAsync(ws, terms, ct) → List<string[]>` (from, type, to; ≤ 30), `ViewAsync(ws, GraphFilter, ct) → GraphView`, `CountsAsync(ws, ct)`.
- D7 Tìm kiếm = hai truy vấn gộp theo điểm, cắt `limit`: `SearchChunks` (`workspace_id = @workspace_id AND NOT instance_wide` + lọc owner/thread như cũ,
  HNSW trong một partition) và `SearchInstanceChunks` (`instance_wide`, CTE `MATERIALIZED` lọc trước rồi sắp theo khoảng cách — quét chính xác,
  `-- copilot:no-workspace instance-wide documents are searched from every workspace (C-48)`). Cả hai join `sources` lấy tên, bỏ nguồn đã xoá.
  Tham số vector cast `@query::halfvec`.
- D8 Ingest: `SourceProcessor` tính `text_hash` từng chunk, gọi `ExistingEmbeddingsAsync` (cùng workspace), chỉ nhúng hash chưa có, rồi
  `ReplaceSourceAsync` (xoá chunk cũ của nguồn + chèn mới, chèn theo lô bằng mảng `unnest`). Ghi `content_hash`. Đồ thị: luôn rút lại khi nguồn
  được xử lý (xử lý lại là yêu cầu tường minh) — `DeleteSourceAsync` graph rồi `MergeAsync` từng lô như cũ.
- D9 Merge đồ thị bằng mảng: `UpsertEntities` (`INSERT … SELECT unnest(@keys), unnest(@names), unnest(@types) ON CONFLICT (workspace_id, key) DO UPDATE SET name, type, updated_at RETURNING key, id`),
  `LinkEntitySources` (ON CONFLICT DO NOTHING), `InsertRelations` (ON CONFLICT DO NOTHING, trả số hàng chèn). Xoá theo nguồn
  (`DeleteSourceGraph`, một file nhiều câu được phép nếu generator hỗ trợ; không thì 3 truy vấn): xoá `relations` + `entity_sources` của nguồn, rồi
  xoá `entities` của workspace không còn `entity_sources` lẫn quan hệ.
- D10 Lân cận cho `knowledge_search`: thực thể có `key LIKE '%term%'` (≤ 6 term dài ≥ 3, ≤ 20 thực thể) → quan hệ 1 bước hai chiều, ≤ 30 dòng (from name, type, to name).
- D11 Xem đồ thị (`GetGraphQuery(Guid WorkspaceId, int Limit, string[] Types, string Query, Guid? SourceId, string Focus)`):
  `limit` mặc định 300, kẹp 1..2000. Không `Focus`: chọn thực thể theo bộ lọc (types rỗng = mọi loại; `name ILIKE '%q%'`; có `SourceId` thì
  phải có trong `entity_sources`), sắp theo bậc (số quan hệ trong workspace) giảm dần, lấy `limit`; `Truncated` = số khớp > limit.
  Có `Focus` (key): thực thể đó + lân cận ≤ 2 bước (CTE), cắt `limit` theo bậc. Cạnh = quan hệ giữa các node đã chọn (gộp trùng `(from,to,type)`, giữ một `source_id`).
  Trả `GraphView(List<GraphNodeRow> Nodes, List<GraphEdgeRow> Edges, int Entities, int Relations, List<GraphTypeRow> Types, bool Truncated)`;
  `GraphNodeRow(string Key, string Name, string Type, int Degree)`, `GraphEdgeRow(string From, string To, string Type, Guid SourceId)`,
  `GraphTypeRow(string Type, int Count)` (đếm toàn workspace). Proto đã có sẵn (Wave 0): `GraphNode.degree`, `GetGraphRequest.types/query/source_id/focus`,
  `GetGraphResponse.types/truncated`.
- D12 Worker: `Knowledge:Workers` (mặc định 2) vòng claim song song trong một node; `ClaimSource` chỉ lấy nguồn của workspace đang có
  < `@workspace_cap` nguồn `processing` (cấu hình `Knowledge:WorkspaceConcurrency`, mặc định 1), ưu tiên workspace ít nguồn đang chạy rồi `created_at`.
  Tham số mới truyền từ cấu hình qua `ActivatorUtilities` như `graphMaxCalls`.
- D13 `FlowStats.GraphAsync` đếm `knowledge.entities` / `knowledge.relations` qua `data.Read` (giữ hình dạng `FlowCounter`).
- D14 UI tab Đồ thị: khung canvas cao `clamp(560px, 70vh, 900px)` đặt ở wrapper (không phụ thuộc `Card fill`); layout lực tự viết (không thêm
  thư viện): khởi tạo theo vòng xoắn, lực đẩy + lò xo + trọng tâm, 300 bước, **không kẹp toạ độ**; sau layout co vừa khung (bbox + lề 40px).
  Zoom bằng bánh xe (quanh con trỏ, 0.2–6), kéo nền để pan, nút Vừa khung / +/−. Kích thước node theo bậc. Nhãn: luôn hiện cho top 30 theo bậc,
  node đang hover/chọn và lân cận; còn lại hiện khi zoom ≥ 1.6; bỏ nhãn chồng lên nhãn đã vẽ (kiểm hộp chữ nhật, ưu tiên bậc cao).
  Thanh lọc: chip loại (màu + số đếm từ `types`, bấm bật/tắt), ô tìm tên (debounce 300 ms → `query`), chọn số node (100/300/1000).
  Bấm node → panel bên phải (hẹp: dưới canvas) liệt kê quan hệ của node, nút "Mở rộng quanh đây" (`focus`) và "Bỏ tập trung".
  Báo `truncated` ("Đang hiện N/M thực thể"). Chuỗi UI tiếng Việt trong `t()` + bản EN trong `web/packages/ui/src/locales/en.ts`. Không comment.
- D15 Cổng gate `WorkspaceTables` nhận cả `CREATE TABLE … ) PARTITION BY …;` (đã sửa ở Wave 0).
- D16 Quyết định mới **C-53** trong `cookbook/00-tong-quan/03-quyet-dinh.md`; C-31 thêm ghi chú "đồ thị thay bởi C-53"; cập nhật `20-kien-truc/09-tri-thuc.md`,
  trạng thái `20-kien-truc/12-tri-thuc-mo-rong.md` (GĐ1 đang làm), khai plan này trong `cookbook/README.md` nếu README có bảng lộ trình.

## Luật xử lý mơ hồ
Chọn theo *an toàn hơn > tiện hơn*, *đo được > suy diễn*, *ít bề mặt công khai > nhiều*; làm tiếp; ghi một dòng `DEVIATION` vào RUN-LOG.
Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug
- `knowledge.chunks` cũ và graph AGE `kgraph` còn trong DB (trống/không dùng) vì cấm DROP trong migration.
- Thực thể cũ không có quan hệ không được chép; xử lý lại nguồn sẽ rút lại.
- Chưa có store tách DB, Qdrant, gói chunk blob, hạn mức, dọn workspace đã xoá mềm (giai đoạn 2).
- `FlowStats` vẫn giữ SQL trong C# (có từ trước).
- Đồ thị của nguồn `instance_wide` chỉ nằm trong workspace đã nạp (như C-48).
- Layout đồ thị chạy trên luồng chính, O(n²) mỗi bước; ≤ 1000 node chấp nhận được.

## Ownership (file độc quyền theo wave)
| Wave | File |
|---|---|
| W0 (phiên chính, xong) | `proto/copilot/v1/knowledge.proto`, `web/packages/client/src/gen/**`, `tools/Copilot.CodeGate/Rules/WorkspaceTables.cs`, file plan này |
| W1 backend | `db/knowledge/202612021000_partition_graph.sql`, `src/Modules/Copilot.Modules.Knowledge/**`, `src/Channels/Copilot.Channels.Connect/KnowledgeGrpcService.cs`, `src/Channels/Copilot.Channels.Connect/FlowStats.cs`, `tools/Copilot.Scenarios/KnowledgeScenarios.cs` |
| W2 UI | `web/apps/admin-dashboard/src/pages/Knowledge.tsx`, `web/apps/admin-dashboard/src/pages/ForceGraph.tsx` (được tách thêm file mới trong `web/apps/admin-dashboard/src/pages/graph/`), `web/packages/ui/src/locales/en.ts` |
| W3 docs | `cookbook/00-tong-quan/03-quyet-dinh.md`, `cookbook/20-kien-truc/09-tri-thuc.md`, `cookbook/20-kien-truc/12-tri-thuc-mo-rong.md`, `cookbook/README.md` |

| Phụ thuộc | |
|---|---|
| W1, W2, W3 | chỉ cần W0 → **chạy song song** (không chung file) |
| Kiểm stack | sau W1 + W2 (phiên chính) |

## Luật chung cho mọi wave
Đọc `CLAUDE.md`. Mã tiếng Anh, **không comment** trong `.cs/.ts/.tsx`, mỗi type một file. SQL chỉ trong `.sql` có header `-- copilot:query Name :kind`.
AOT: không reflection. Build đa luồng (không `-m:1`, không `nice`). **Không commit, không stash, không đổi branch.** Chỉ sửa file của wave mình.

## Wave 0 — làm cho repo kiểm được (xong)
Checklist (PASS 2026-12-02): `dotnet build Copilot.slnx` exit 0 · CodeGate 0 vi phạm · `(cd proto && buf lint)` · `(cd web && npm run gen)`.

## Wave 1 — backend
### Prompt sub-agent (dev:dev)
Thực hiện D1–D13 trong file này (đọc mục QUYẾT ĐỊNH ĐÃ CHỐT, Ownership, Luật chung). Bước:
1. Viết migration D1–D5. Thử SQL trên Postgres thật: `docker run -d --name kg-w1 -e POSTGRES_PASSWORD=x -e POSTGRES_USER=copilot -e POSTGRES_DB=copilot copilot/postgres:age postgres -c session_preload_libraries=age`,
   áp toàn bộ `db/**/*.sql` theo thứ tự `ScriptRunner.Discover` (hoặc chạy server/scenarios với `--pg`), có dữ liệu mẫu trong `kgraph` + `knowledge.chunks` trước khi áp file mới để kiểm phần chép. Xong thì `docker rm -f kg-w1`.
2. SQL query mới/sửa trong `src/Modules/Copilot.Modules.Knowledge/Sql/Knowledge/`, khai báo trong `Persistence/KnowledgeSql.cs` (mảng `string[]`, `Guid[]` được hỗ trợ — xem `FilesSql.cs`).
3. `Stores/` (D6), sửa `SourceProcessor`, `KnowledgeSearch`, `KnowledgeWorker` (D8, D12), `Commands/GetGraph.cs` + `GraphView` + type mới (D11), `DeleteSource`, `KnowledgeModule`.
4. `KnowledgeGrpcService.GetGraph` map request/response mới (`GraphNode.Degree`, `Types`, `Truncated`); `FlowStats` (D13).
5. Cập nhật `KnowledgeScenarios.cs` theo `GraphView` mới (giữ nguyên ý kiểm: cạnh Lan —phụ trách→ Phòng Nhân sự, xoá nguồn thì mất cạnh); thêm kiểm: xử lý lại cùng nội dung không gọi embedding mới (đếm qua chunk `text_hash` giống nhau là đủ) nếu làm được không cần hạ tầng mới.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → exit 0
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → 0 vi phạm
- `grep -rn "cypher\|kgraph" src/Modules/Copilot.Modules.Knowledge --include='*.cs'` → rỗng
- `grep -rln "//" src/Modules/Copilot.Modules.Knowledge --include='*.cs' | xargs grep -n "^\s*//"` → rỗng
- (stack) scenarios `knowledge_*` PASS (phiên chính chạy)

## Wave 2 — UI Đồ thị
### Prompt sub-agent (dev:dev)
Thực hiện D14 (đọc Ownership, Luật chung). Proto TS đã sinh: `GetGraphRequest { workspaceId, limit, types, query, sourceId, focus }`,
`GraphNode.degree`, `GetGraphResponse.types: {type, count}[]`, `truncated` (`web/packages/client/src/gen/copilot/v1/knowledge_pb.ts`).
Gọi `api.knowledge.getGraph({...})` như cũ trong `Knowledge.tsx` (`GraphTab`). Dùng component sẵn có của `@copilot/ui` (`Card`, `Badge`, `Empty`, `t`…),
Tailwind token sẵn có (`bg-surface-2`, `text-fg-muted`, `border-line`…). Tách: `pages/graph/GraphCanvas.tsx` (SVG, zoom/pan, nhãn),
`pages/graph/layout.ts` (thuần hàm), `pages/graph/colours.ts`; `ForceGraph.tsx` có thể xoá nếu không còn ai import.
Không đổi tab Sources/Try search ngoài phần cần thiết.
### Checklist
- `cd web && npx tsc --noEmit -p apps/admin-dashboard` → exit 0
- `cd web && node scripts/i18n-check.mjs` → exit 0
- `cd web && node scripts/strip-comments.mjs --assert` → exit 0
- `cd web && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error` → exit 0
- (stack) ảnh chụp tab Đồ thị rộng 1440 và hẹp 390 (phiên chính)

## Wave 3 — tài liệu
### Prompt sub-agent (docs:docs-writer)
Thực hiện D16 bằng tiếng Việt, ngắn gọn, theo định dạng bảng sẵn có của sổ quyết định (cột: số, ngày, quyết định, lý do, đánh đổi, trạng thái).
C-53 (2026-12-02): tóm D2, D3, D6–D8, D12, D14; lý do: dữ liệu GB, nhiều nguồn, AGE không index thuộc tính, cypher trong C#, UI vỡ; đánh đổi:
mục "Đã biết, cố ý" + giai đoạn 2. Sửa `09-tri-thuc.md` mô tả luồng/lưu trữ mới (bỏ mô tả AGE, giữ lịch sử ở một dòng "trước C-53").
### Checklist
- `grep -n "C-53" cookbook/00-tong-quan/03-quyet-dinh.md` → ≥ 1 dòng
- `grep -n "kgraph" cookbook/20-kien-truc/09-tri-thuc.md` → chỉ dòng lịch sử

## Review chéo (reviewer ↔ wave)
| Wave | Reviewer |
|---|---|
| W1 | review:reviewer (đọc diff, chạy build + CodeGate; chỉ trả lỗi chặn) |
| W2 | review:reviewer |
| W3 | review:plan-reader |
Một vòng sửa; vòng 2 chỉ khi bản sửa gây lỗi mới hoặc lỗi có thể mất/rò dữ liệu.

## RUN-LOG
- 2026-12-02 W0 xong: proto mở rộng GetGraph, buf lint + gen, gate partition, build/CodeGate xanh.
- 2026-12-02 W2 xong: `pages/graph/{GraphTab,GraphCanvas}.tsx`, `layout.ts`, `colours.ts`; `ForceGraph.tsx` xoá; tsc, i18n, strip-comments, vite build exit 0; kiểm trực quan bằng dữ liệu giả 25–1500 thực thể (1440/390, sáng/tối).
- DEVIATION: W2 layout thêm trọng lực tỉ lệ √n và chuẩn hoá toạ độ theo trung vị khoảng cách láng giềng gần nhất (36 đơn vị) để vừa khung không chạm zoom 0.2; "Vừa khung" giới hạn zoom tối đa 2.
- DEVIATION: W2 "Đang hiện N/M thực thể" dùng M = `entities` (toàn workspace) vì proto không trả số khớp bộ lọc.
- DEVIATION: W2 tắt hết chip loại thì không gọi server (types rỗng = mọi loại) mà hiện "Chưa chọn loại thực thể nào."; loại lạ ngoài 7 loại cũ lấy màu theo băm từ bảng phụ.
- DEVIATION: W2 mô tả PageHeader của trang Tri thức vẫn nhắc Apache AGE (ngoài phần GraphTab) — để phiên chính quyết.
- DEVIATION (W1): D4 đổi agtype → text bằng `ag_catalog.agtype_to_json(x)::jsonb #>> '{}'`; AGE 1.6 `agtype::text` trả chuỗi không nháy nên `::jsonb` lỗi (đã đo trên `copilot/postgres:age`).
- DEVIATION (W1): migration chỉ chép quan hệ có `source` là nguồn còn sống (chưa xoá) của cùng workspace; quan hệ mồ côi không xoá được bằng mã nên bỏ.
- DEVIATION (W1): migration backfill `sources.content_hash` cho nguồn đã có chunk (nguồn không có chunk giữ '').
- DEVIATION (W1): D9 gộp `UpsertEntities` + `LinkEntitySources` thành một câu (CTE), `InsertRelations` nối thực thể theo key trong SQL; `DeleteSourceGraph` một câu CTE, chỉ xét thực thể gắn với nguồn đó thay vì quét cả workspace.
- DEVIATION (W1): D10 trả quan hệ đúng chiều (from → to) thay vì "thực thể khớp trước".
- DEVIATION (W1): D11 lọc tên bằng `strpos(lower(name), lower(q)) > 0` (không cần thoát `%`/`_`); `SearchInstanceChunks` giữ lọc owner/thread như truy vấn cũ.
- DEVIATION (W1): D12 truyền cấu hình worker bằng singleton `KnowledgeWorkerOptions(Workers, WorkspaceConcurrency)` thay vì hai `int` qua `ActivatorUtilities` (hai tham số cùng kiểu dễ khớp nhầm).
- DEVIATION (W1): `FlowStats` đếm `store:chunks` từ `knowledge.chunk_vectors` (bảng cũ đã trống) và bỏ `catch (PostgresException)` của đếm đồ thị.
- DEVIATION (W1): scenario `db_migrations_applied` (`tools/Copilot.Scenarios/IdentityScenarios.cs`, ngoài phạm vi W1) còn so `== 35`, nay là 36 → FAIL cho tới khi phiên chính sửa số.
- DEVIATION (W1 review): `text_hash` của chunk = sha256(model + "\n" + text) (đổi model không dùng lại vector cũ); chunk chép từ migration mang sha256(text) nên lần xử lý lại đầu tiên nhúng lại một lần. `content_hash` vẫn tính từ sha256(text) từng chunk.
- DEVIATION (W1 review): ghi đồ thị (merge/xoá) chạy trong transaction có `pg_advisory_xact_lock(hashtextextended(workspace_id::text, 0))`; claim nguồn chạy trong transaction có khoá toàn cục `pg_advisory_xact_lock(1262, 1)`; `SetStage` làm mới `locked_at`; nguồn bị xoá giữa chừng thì processor dọn chunk + đồ thị rồi dừng.
- 2026-12-02 Review W2: 3 lỗi (fit lại khi đổi kích thước, hover kẹt, lọc loại khi focus) đã sửa. Review W1: 4 lỗi chặn (race xoá đồ thị, vượt hạn mức claim, text_hash thiếu model, ghi lại nguồn đã xoá) đã sửa, scenarios 151/151 (embedding giả).
- DEVIATION (phiên chính): `web/apps/admin-dashboard/src/Shell.tsx` thêm sidebar dạng ngăn kéo dưới `md` (admin trước đây không dùng được ở 390px); `IdentityScenarios` đếm 36 migration; PageHeader Tri thức bỏ chữ Apache AGE.
- 2026-12-02 Kiểm cuối: build, CodeGate, buf lint, i18n, strip-comments, tsc, publish AOT osx-arm64 exit 0. Trình duyệt (bản AOT + DB tạm, 160 thực thể/205 quan hệ + workspace khác): 1440 canvas 628px, 390 canvas 589px, không cuộn ngang, không lộ thực thể workspace khác, focus + lọc loại đúng. Chưa: bge-m3 thật, rolling deploy (node cũ ghi bảng cũ sau TRUNCATE).

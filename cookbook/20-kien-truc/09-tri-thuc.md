# Tri thức: vector + đồ thị (C-31, C-53, C-54, C-55, C-56)

Module `knowledge` nạp tài liệu thành chunk có embedding và đồ thị thực thể/quan hệ, cô lập theo workspace. Vector của mỗi
workspace nằm ở một store chọn được (mục [Store vector](#store-vector-c-54)); đồ thị luôn ở DB chính. Tài liệu vào bằng tải lên
hoặc tự đồng bộ từ nguồn ngoài (mục [Connector nguồn](#connector-nguồn-c-55)). Luật, kỹ năng, quy ước dùng chung nằm ở
[Ngữ cảnh làm việc](#ngữ-cảnh-làm-việc-c-56). Thiết kế dài hạn: [20/12](12-tri-thuc-mo-rong.md).

## Luồng nạp
```
file (Admin Dashboard "Nạp tài liệu" | 📎 trong chat | connector, C-55) ─▶ knowledge.sources (queued)
   KnowledgeWorker (Knowledge:Workers vòng song song, SKIP LOCKED, mọi node) ─▶ trích text (UTF-8 | sandbox extract_text)
   ─▶ TextChunker (~1800 ký tự, chồng 200) ─▶ text_hash từng chunk
   ─▶ kiểm hạn mức chunk (vượt → nguồn failed, lỗi KNOWLEDGE_QUOTA)
   ─▶ bge-m3 /v1/embeddings (1024 chiều) chỉ cho hash chưa có trong gói cũ của nguồn / store builtin
   ─▶ ghi gói chunk (blob theo Files:Store)
   ─▶ IVectorIndex: store đang dùng của workspace (+ store đích khi đang chuyển)
   ─▶ model rút thực thể/quan hệ (3 chunk/lần, tối đa Knowledge:GraphMaxCalls lần)
   ─▶ IGraphIndex: knowledge.entities / entity_sources / relations
```
1. Worker nhận nguồn qua `ClaimSource`: chỉ lấy nguồn của workspace đang có ít hơn `Knowledge:WorkspaceConcurrency` nguồn
   `processing` (mặc định 1), ưu tiên workspace ít nguồn đang chạy rồi nguồn cũ nhất. Một workspace lớn không chặn workspace khác.
2. Xử lý lại: chunk có `text_hash` (sha256 của tên model embedding + text, đổi model thì nhúng lại) đã có trong gói cũ của
   nguồn, hoặc trong workspace khi store đang dùng là `builtin`, thì dùng lại embedding cũ; chỉ chunk đổi mới gọi model.
   Chunk cũ của nguồn bị thay toàn bộ; nguồn ghi `content_hash` (sha256 của các sha256(text) từng chunk).
   Ghi đồ thị (merge/xoá theo nguồn) khoá tư vấn theo workspace; claim nguồn khoá tư vấn toàn cục để giữ hạn mức;
   nguồn bị xoá giữa lúc xử lý thì worker dọn chunk + đồ thị của nó rồi dừng.
3. Đồ thị của nguồn luôn rút lại khi nguồn được xử lý: xoá quan hệ của nguồn rồi gộp lô mới.

- **Phạm vi (C-41)**, một cột `owner_user_id` trên `sources` và `chunk_vectors`:

  | Phạm vi | Ai nạp | Ai tra được |
  |---|---|---|
  | **Dùng chung** (`owner_user_id` NULL, không `thread_id`) | Admin Dashboard → Tri thức (agent.write) | mọi thành viên workspace |
  | **Riêng tư** (`owner_user_id` = người nạp) | Chat → Tài liệu của tôi (mọi thành viên) | chỉ người đó, trong mọi hội thoại của họ |
  | **Đính kèm hội thoại** (`thread_id`) | 📎 trong chat | chỉ hội thoại đó |
  | **Toàn hệ thống** (`instance_wide`, C-48) | Admin Dashboard → Tri thức → Toàn hệ thống (quản trị hệ thống) | mọi workspace (chỉ vector) |

  Kịch bản `knowledge_thread_attachments_stay_in_thread`, `knowledge_private_sources_stay_with_owner`. Ảnh không nhúng (plugin
  vision đọc). Nguồn riêng tư: chủ sở hữu xoá được; người khác cần agent.write.

## Lưu trữ
| Bảng | Partition | Nội dung |
|---|---|---|
| `knowledge.sources` | không | nguồn, trạng thái, `content_hash`; nguồn của connector thêm `connector_id`, `external_id`, `version`, `document_sha256` |
| `knowledge.connectors`, `connector_runs` | không | connector (C-55) và 50 lần chạy gần nhất của mỗi connector |
| `knowledge.chunk_vectors` | hash `workspace_id`, 32 phần | store `builtin`: text, `text_hash`, `embedding halfvec(1024)`, phạm vi; HNSW mỗi phần |
| `knowledge.packs` | không | gói chunk của từng nguồn: số chunk, byte, `blob_key` hoặc `content` |
| `knowledge.stores`, `workspace_stores` | không | store đã khai báo; store đang dùng và trạng thái chuyển của từng workspace |
| `knowledge.quota_default`, `workspace_quotas` | không | hạn mức mặc định và theo workspace |
| `knowledge.entities` | hash `workspace_id`, 16 phần | thực thể, `key` = tên viết thường, duy nhất trong workspace; GIN `pg_trgm` trên `key` |
| `knowledge.entity_sources` | hash `workspace_id`, 16 phần | thực thể ↔ nguồn đã nhắc tới nó |
| `knowledge.relations` | hash `workspace_id`, 16 phần | cạnh `(from, to, type)` kèm `source_id` |

- Mã module chỉ đi qua `IVectorIndex` / `IGraphIndex`; `IVectorIndex` chuyển tiếp tới `IVectorStore` của store đang dùng. Mọi hàm nhận `workspaceId` đầu tiên.
- Xoá nguồn: xoá chunk, gói, quan hệ và liên kết thực thể của nguồn, rồi xoá thực thể không còn nguồn lẫn quan hệ.
- Đồ thị của nguồn `instance_wide` chỉ nằm trong workspace đã nạp nó.
- Lịch sử: trước C-53 chunk ở `knowledge.chunks` (`vector(1024)`) và đồ thị ở graph AGE `kgraph`; cả hai còn trong DB nhưng trống/không dùng.

## Tra cứu
Plugin `knowledge` → `knowledge_search(query, limit)`: nhúng câu hỏi → chunk gần nhất (dùng chung + riêng tư của người hỏi + hội thoại hiện tại + toàn hệ thống) + quan hệ
1 bước quanh thực thể có trong câu hỏi; kết quả đánh số `[n]` để chuyên gia trích nguồn (prompt `expert` dặn trích).

### Khi dữ liệu phình to
- Tìm = hai truy vấn gộp theo điểm rồi cắt `limit`: chunk của workspace (`workspace_id = @ws AND NOT instance_wide`, lọc
  owner/thread) chỉ chạm một partition và dùng HNSW của nó; nguồn `instance_wide` lọc trước rồi quét chính xác (ít dữ liệu).
- `halfvec` giảm một nửa dung lượng vector so với `vector` float32.
- HNSW iterative scan (`hnsw.iterative_scan = relaxed_order`, `ef_search = 100`, đặt ở mức database) giữ đủ k kết quả khi lọc phạm vi.
- Đồ thị tra theo `(workspace_id, key)` có index; tìm tên bằng `pg_trgm`, không quét toàn bộ.
- Xoá nguồn xoá luôn chunk (không giữ chunk "chết" trong index).
- Danh sách nguồn: phân trang keyset `(created_at, id)` 50/trang, lọc theo tên, đếm theo phạm vi bằng một truy vấn (`SourceCounts`).
- Vượt sức một Postgres: chuyển workspace sang Postgres ngoài hoặc Qdrant (mục dưới).

## Store vector (C-54)
Mỗi workspace dùng đúng một store vector. Workspace chưa gán store thì dùng store đặt làm mặc định (ban đầu là `builtin`).
Đổi mặc định: workspace đã có nguồn mà chưa gán store bị ghim vào mặc định cũ, nên mặc định mới chỉ áp cho workspace mới
(muốn chuyển workspace cũ thì chọn store cho nó).

| Kind | Nơi lưu | Cấu hình | Ghi chú |
|---|---|---|---|
| `builtin` | `knowledge.chunk_vectors` của DB chính | không | Có sẵn, không xoá/đổi kind được. Nguồn `instance_wide` **luôn** ở đây |
| `pgvector` | Postgres ngoài, bảng `chunk_vectors` trong schema riêng | connection string (bí mật), schema (mặc định `copilot_knowledge`) | Cần pgvector ≥ 0.7 (`halfvec`), nên ≥ 0.8. Lần đầu dùng tạo extension `vector`, schema, bảng partition + HNSW như builtin. Không được trỏ vào DB chính |
| `qdrant` | Một collection trên Qdrant | URL gRPC, API key (bí mật), collection (mặc định `copilot_knowledge`) | Module `knowledge-qdrant` |

API không bao giờ trả bí mật. Trường hiển thị:

| Kind | `endpoint` | `secret_hint` |
|---|---|---|
| `pgvector` | `host:port/database` | `Username@Host` |
| `qdrant` | URL gRPC | `…` + 4 ký tự cuối khi key ≥ 12 ký tự; ngắn hơn thì rỗng |

**Ai khai báo**
| Việc | Quyền |
|---|---|
| Store dùng chung (instance): tạo, sửa, xoá, đặt mặc định; đặt hạn mức | Quản trị hệ thống |
| Store riêng của workspace; chọn store cho workspace (store dùng chung hoặc của chính workspace) | `workspace.manage` của workspace đó |
| Xem danh sách store, trạng thái, kiểm tra kết nối | `knowledge.manage` |

Không xoá được store đang có workspace dùng, đang là mặc định hoặc đang là đích của một lần chuyển (`KNOWLEDGE_STORE_IN_USE`).
Giao diện: Admin Dashboard → Tri thức → tab **Hạ tầng**; cách khai báo store ngoài: [60/01](../60-van-hanh/01-infra-va-node.md#store-vector-ngoài).

**Cấu hình đổi khi đang chạy**: mỗi node giữ store theo dấu vân tay (kind, endpoint, collection, bí mật) và kiểm lại mỗi 30 s.
Sửa store thì node khác có thể còn dùng cấu hình cũ tới 30 s; kết nối cũ được dispose sau 15 phút.

**Gói chunk** là nguồn sự thật, store chỉ là chỉ mục dựng lại được.
- Định dạng: gzip, mở đầu `CKP1`, số chunk (int32), rồi mỗi chunk: id (guid), ordinal (int32), `text_hash`, text (UTF-8), 1024 giá trị `Half`.
- Ghi sau mỗi lần nạp/xử lý lại. `Files:Store = s3` → mỗi lần ghi một object mới `knowledge/{workspace}/{source}/{guid}.ckp`,
  object cũ bị xoá sau khi hàng `knowledge.packs` đã trỏ sang object mới; còn lại → cột `knowledge.packs.content`.
- Nguồn có từ trước C-54 chưa có gói; gói được tạo khi xử lý lại nguồn hoặc khi chuyển store (xuất từ store cũ).

**Chuyển store** (không gọi lại model nhúng):
1. Người có quyền chọn store mới cho workspace → `workspace_stores.state = migrating`, ghi `target_store_id` và số nguồn cần chuyển.
   Đích trùng vị trí với store đang dùng → `KNOWLEDGE_STORE_SAME_LOCATION`. Chọn lại chính store đang dùng chỉ xoá trạng thái `failed`.
2. Từ lúc này nạp mới ghi **kép** vào store cũ và store đích; tra cứu vẫn đọc store cũ.
3. `StoreMoveWorker` (mọi node, `SKIP LOCKED`, lease 5 phút) chuẩn bị store đích. Chỉ nguồn `ready` (trừ `instance_wide`) được chuyển:
   nguồn `failed` không đi theo (xử lý lại sau khi chuyển); còn nguồn `queued`/`processing` thì worker hoãn khoảng 10 s rồi thử lại.
   Mỗi nguồn: đọc gói (thiếu thì xuất từ store cũ và ghi gói) → thay chunk của nguồn ở store đích → tăng `sources_done`.
4. Đối chiếu bằng đếm chunk: số chunk ở store đích khớp tổng chunk các nguồn → đổi sang store đích, `state = active`.
5. Dọn store cũ: xoá từng nguồn đã chép trong lượt (không xoá cả workspace). Nguồn ghi kép trong lúc chuyển còn bản thừa ở store cũ.
   Lỗi khi dọn chỉ ghi log. Lease được giữ trong lúc dọn.
6. Lỗi khi chép → `state = failed` kèm lỗi, workspace vẫn dùng store cũ; chọn lại store đích để thử lại.

| Trạng thái | Nghĩa |
|---|---|
| `active` | Đang dùng một store, không chuyển |
| `migrating` | Đang chuyển |
| `failed` | Lần chuyển gần nhất lỗi; store cũ vẫn dùng |

Chọn store khác trả `KNOWLEDGE_STORE_BUSY` khi đang `migrating` và tới 5 phút sau khi chuyển xong (lease còn giữ để dọn store cũ).
Đồ thị không chuyển theo store. Đổi endpoint của store đang có dữ liệu không mang dữ liệu theo: tạo store mới rồi chuyển.

**Hạn mức**: số chunk (tổng `sources.chunks` chưa xoá) và dung lượng gói (tổng `packs.bytes`) theo workspace; 0 = không giới hạn.
Workspace không có hạn mức riêng dùng hạn mức mặc định. Đã chạm hạn thì thêm nguồn bị từ chối (`KNOWLEDGE_QUOTA`). Nguồn vượt hạn chunk
sau khi chia, hoặc vượt hạn dung lượng sau khi đóng gói, thì `failed` với lỗi bắt đầu bằng `KNOWLEDGE_QUOTA`.

**Bảo mật endpoint**
- Store của workspace không được trỏ tới địa chỉ nội bộ (kiểm sau khi phân giải DNS), trừ khi `Knowledge:AllowPrivateStoreHosts = true`
  (mặc định `false`; `appsettings.Development.json` bật). Store dùng chung không bị chặn. Dải bị chặn: loopback; `localhost`/`*.localhost`;
  `0.0.0.0/8`; mạng private (IPv4 và IPv6 ULA/site-local); link-local và metadata; CGNAT `100.64.0.0/10` (mạng overlay hay dùng dải này);
  multicast và `240.0.0.0/4`; `192.0.0.0/24`; `198.18.0.0/15`; `2001:db8::/32`; IPv6 nhúng IPv4 (mapped, compatible, 6to4, NAT64) xét theo IPv4 bên trong.
- Store `pgvector` của workspace kết nối thẳng tới IP đã kiểm (phân giải lại mỗi 30 s), nên `SslMode=VerifyFull` không dùng được;
  dùng `Require` hoặc `VerifyCA`. Kết nối tới store của workspace (đường có kiểm host) không đi qua proxy.
- Bí mật niêm phong bằng `SecretBox` gắn với id store. Sửa store với ô bí mật trống = giữ bí mật cũ.
- Dữ liệu trong store của khách không mã hoá phía client; khách tự quản lý hạ tầng đó.

**Mã lỗi**
| Mã (`KNOWLEDGE_…`) | Khi nào |
|---|---|
| `STORE_UNREACHABLE` | `TestStore` không kết nối hoặc xác thực được; chi tiết chỉ ở log node |
| `STORE_HOST` | Endpoint store của workspace trỏ tới dải bị chặn |
| `STORE_INCOMPATIBLE` | Collection Qdrant có sẵn khác cấu hình cần (vector có tên, số chiều, khoảng cách, payload) |
| `STORE_KIND` | Kind sai, node không có provider cho kind đó, hoặc đổi kind của store |
| `STORE_BUILTIN` | Xoá store `builtin` hoặc đặt bí mật cho nó |
| `STORE_NOT_FOUND` | Store không tồn tại hoặc không thuộc phạm vi được dùng |
| `STORE_MOVE` | Chuyển store thất bại: nguồn đổi liên tục lúc chép, hoặc số chunk không khớp |
| `STORE_BUSY` | Đang chuyển, hoặc trong 5 phút sau khi chuyển xong |
| `STORE_IN_USE` | Xoá store đang dùng, đang là mặc định hoặc đích chuyển |
| `STORE_SAME_LOCATION` | `pgvector` trỏ vào DB chính, hoặc đích trùng vị trí store đang dùng |
| `QUOTA` | Vượt hạn mức |

**Qdrant**
- Collection: vector 1024 cosine, `on_disk`, scalar int8 quantization giữ trong RAM. Point id = id chunk.
- Payload: `workspace_id` (keyword, `is_tenant`), `source_id`, `owner_user_id`, `thread_id` (chuỗi rỗng khi không có), `instance_wide`, `ordinal`, `text`, `text_hash`.
- Mọi truy vấn lọc `workspace_id` bắt buộc, cộng `owner_user_id ∈ {"", người hỏi}` và `thread_id ∈ {"", hội thoại}`.
- `Qdrant.Client` không cam kết AOT: chỉ sạch IL khi ghim `Google.Protobuf` và `Grpc.Net.Client` bản trung tâm; nâng phiên bản thì publish kiểm 0 cảnh báo IL.

## Connector nguồn (C-55)
Connector giữ tri thức của workspace khớp với một nguồn ngoài: thư mục S3/MinIO, repo Git, trang web/sitemap, hoặc client tự đẩy
qua API. Mỗi tài liệu có danh tính ngoài (`external_id`) và phiên bản (`version`); tài liệu không đổi không tạo file, không nhúng lại.
Giao diện: Admin Dashboard → Tri thức → tab **Connector** ([30/01](../30-ui/01-admin-dashboard.md#9-tri-thức)); cấu hình node: [60/01](../60-van-hanh/01-infra-va-node.md#connector-tri-thức).

```
S3 | Git | web ─▶ ConnectorWorker (theo lịch hoặc "Đồng bộ ngay") ─┐
client ─▶ UpsertDocument / DeleteDocument (kind push) ───────────────┤
                                                                     ▼
          bỏ qua tài liệu không đổi ─▶ file của người tạo connector ─▶ knowledge.sources (queued)
          ─▶ KnowledgeWorker (luồng nạp ở trên) ─▶ store của workspace
```

**Bốn kind**

| Kind | Nguồn | Cấu hình (`config`) | Bí mật | `version` của tài liệu |
|---|---|---|---|---|
| `s3` | Bucket S3/MinIO, **chỉ path-style** | `endpoint` (http/https, chỉ scheme + host + cổng), `bucket`, `prefix`, `region` (mặc định `us-east-1`), `access_key` | secret key (bắt buộc) | ETag; không có ETag thì `lm:` + Last-Modified + kích thước |
| `git` | GitHub, GitLab, Gitea qua HTTP API (không cài git) | `provider` (`github`/`gitlab`/`gitea`, bắt buộc), `base_url` (mặc định `https://api.github.com` hoặc `https://gitlab.com`; Gitea bắt buộc), `repo` (`owner/name`, GitLab cho nhóm lồng), `branch` (mặc định `main`), `path` | token đọc (repo công khai không cần) | `sha256:` + hash nội dung |
| `web` | Một trang (`mode = page`, mặc định) hoặc sitemap (`mode = sitemap`) | `url`, `mode`, `max_pages` (1–500, mặc định 100) | không (có bí mật → `VALIDATION_FAILED`) | `etag:…`, không có thì `lm:…` (Last-Modified), không có thì `sha256:…` |
| `push` | Client đẩy từng tài liệu qua API | không | không | do client đặt |

- Mọi kind trừ `push` nhận thêm `extensions`: danh sách đuôi cách nhau dấu phẩy, tập con của `.md,.txt,.csv,.json,.html,.pdf,.docx,.xlsx,.pptx` (mặc định cả tập).
- Khoá cấu hình lạ → `VALIDATION_FAILED`. `push` không được có `cron`.
- Sửa `config` thì cursor bị xoá (lần sau quét lại từ đầu). Không đổi được `kind` và phạm vi sau khi tạo.
- Web: sitemap index đi một tầng (tối đa 50 sitemap con); chỉ lấy URL cùng scheme + host + cổng với `url`; nhận `text/html`, `text/plain`, `text/markdown`, `application/pdf`,
  loại khác bỏ qua. HTML được chuyển sang văn bản thuần (bỏ `script`/`style`/`noscript` và thẻ) và lưu thành `<slug>.txt`. `external_id` = URL bỏ fragment.
- Git: `external_id` = đường dẫn đầy đủ trong repo; `path` lọc theo thư mục con. Commit đã đồng bộ lưu ở `cursor` của connector (chỉ ghi khi lần chạy `succeeded`).
- S3: liệt kê bằng `ListObjectsV2` với `encoding-type=url`; key có đoạn `.`/`..` hoặc ký tự điều khiển bị bỏ qua.

**Phạm vi** (chọn khi tạo, nguồn sinh ra theo phạm vi của connector; không bao giờ gắn hội thoại)

| Phạm vi connector | Nguồn sinh ra | Ai quản lý connector |
|---|---|---|
| `workspace` | Dùng chung | `knowledge.manage` |
| `private` | Riêng tư của chủ connector | Chính chủ (thành viên có `workspace.read`) |
| `instance` | Toàn hệ thống | Quản trị hệ thống và `knowledge.manage` của workspace |

Connector không được thấy (riêng tư của người khác, `instance` khi không phải quản trị hệ thống) trả `KNOWLEDGE_CONNECTOR_NOT_FOUND`.
`ListConnectors` trả connector `workspace` (khi có `knowledge.manage`), `instance` (khi là quản trị hệ thống và có `knowledge.manage`) và connector
riêng tư của người gọi. Cùng luật áp cho API đẩy.

**Một tài liệu đi thế nào** (mọi kind, gồm `push`)
1. Đã có nguồn cùng `external_id` và cùng `version` → bỏ qua, không đọc nội dung.
2. Đọc nội dung; sha256 trùng `document_sha256` của nguồn → chỉ cập nhật `version`, bỏ qua.
3. Nguồn đang `processing` → không đổi gì, lần chạy sau thử lại (`push` trả `KNOWLEDGE_SOURCE_BUSY`, client thử lại).
4. Còn lại: kiểm hạn mức → lưu file mới → nguồn về `queued`, file cũ bị xoá (dòng xoá mềm, blob S3 xoá hẳn). Tài liệu mới thì tạo nguồn mới.
5. Worker nạp như tải lên: trích text trong sandbox, chunk, nhúng chunk mới, ghi gói, đồ thị.

- File của mọi nguồn thuộc **người tạo connector**, kể cả khi người khác đẩy bằng API. Người tạo rời workspace vẫn là chủ file.
- Tên nguồn = `external_id` (cắt 255 ký tự); tên file = đoạn cuối đường dẫn; media type theo đuôi.
- Tài liệu không nạp được (ảnh, zip, đuôi không hỗ trợ) → bỏ qua.
- Xoá tay một nguồn của connector trong tab Nguồn: lần đồng bộ sau nạp lại. Muốn loại hẳn thì sửa `prefix`/`path`/`extensions`.

**Mirror.** Tài liệu biến mất ở nguồn thì nguồn tương ứng bị xoá (chunk, vector, đồ thị, gói, file), trừ khi bật
**giữ tài liệu đã xoá ở nguồn** (`keep_deleted`). Chỉ xoá khi lần quét kết thúc đủ: không ngoại lệ, không chạm giới hạn, không phải
lần Git bỏ qua vì commit không đổi. Tài liệu lỗi hoặc bị bỏ qua vẫn tính là "còn". Quét ra 0 tài liệu khi connector đang có nguồn
→ không xoá gì, lần chạy `partial` với `KNOWLEDGE_CONNECTOR_EMPTY`. Worker giữ lease trước mỗi lần xoá và chỉ xoá nguồn còn thuộc
connector: nguồn vừa được tách (xoá connector với `keep_sources`) không bị xoá.

**Lịch và chạy**
- Cron 5 trường + múi giờ IANA (mặc định `UTC`); cron rỗng = chỉ chạy tay. Hai lần chạy kế tiếp cách nhau ít hơn
  `Knowledge:ConnectorMinIntervalMinutes` (mặc định 5) → `KNOWLEDGE_CONNECTOR_CRON`. Múi giờ lạ cũng trả `KNOWLEDGE_CONNECTOR_CRON`.
  Lần chạy kế tính lại khi lưu với cron/múi giờ mới và khi mỗi lần chạy kết thúc. Lịch theo đồng hồ của node. Tắt `enabled` chỉ tắt lịch.
- **Đồng bộ ngay** (`RunConnector`) đặt yêu cầu chạy, kể cả khi lịch tắt; worker nhận ở tick kế. `push` không chạy được (`VALIDATION_FAILED`).
- `ConnectorWorker` chạy trên mọi node, `Knowledge:ConnectorWorkers` vòng song song (mặc định 2), tick 5 s. Mỗi workspace chạy tối đa
  `Knowledge:ConnectorWorkspaceConcurrency` connector cùng lúc (mặc định 1); ưu tiên workspace ít việc đang chạy, rồi yêu cầu cũ nhất.
- Lease: worker giữ lease sau mỗi tài liệu có ghi (thêm/đổi/xoá) và ít nhất mỗi 5 s khi đang duyệt tài liệu; không có nhịp nền
  khi nguồn im. Lease bỏ quá 10 phút thì worker khác nhận lại, lần chạy cũ đóng `failed` (`KNOWLEDGE_CONNECTOR_INTERRUPTED`).
  Mất lease hoặc connector bị xoá giữa chừng → lần chạy tự huỷ; worker đã mất lease không ghi gì vào connector hay lần chạy.
- Mỗi lần chạy có hạn `Knowledge:ConnectorRunTimeoutMinutes` (mặc định 30); quá hạn → `failed` với `KNOWLEDGE_CONNECTOR_LIMIT`, không mirror.
  Node dừng giữa chừng → `failed` với `KNOWLEDGE_CONNECTOR_INTERRUPTED`.
- Connector bị sửa trong lúc đang chạy: lần chạy kết thúc không ghi đè `cursor` và lần chạy kế đã tính theo bản sửa.
- Git: commit đầu nhánh trùng commit của lần chạy thành công trước → không tải tarball, lần chạy `succeeded` với mọi bộ đếm 0.
- `TestConnector` (nút **Kiểm tra**) chỉ đọc, không ghi gì: kiểm cấu hình, tới được nguồn và liệt kê tối đa 5 tài liệu mẫu, không đọc nội dung;
  kèm 3 lần chạy kế. Kết quả trả `ok = false` + `message` thay vì lỗi gRPC. Lỗi cấu hình trả nguyên mã (`VALIDATION_FAILED`, `KNOWLEDGE_CONNECTOR_CRON`…);
  địa chỉ bị chặn trả `KNOWLEDGE_CONNECTOR_HOST`; mọi lỗi mạng/xác thực khác chỉ trả `KNOWLEDGE_CONNECTOR_SOURCE: cannot reach or read the source`
  (chi tiết ở log node). Kiểm connector đã lưu với ô bí mật trống: dùng bí mật đã lưu, trừ khi host đổi (khi đó báo lỗi như lúc lưu).
  Với `schedule_only` chỉ kiểm cron + múi giờ và trả 3 lần chạy kế.

| Trạng thái lần chạy | Khi nào |
|---|---|
| `running` | Đang chạy |
| `succeeded` | Quét đủ, không tài liệu nào lỗi |
| `partial` | Có tài liệu lỗi, chạm giới hạn, hoặc quét ra 0 tài liệu (không xoá gì) |
| `failed` | Lỗi khi quét, hết hạn mức, quá hạn lần chạy, mất lease, node dừng |

Mỗi lần chạy đếm `added`, `updated`, `deleted`, `skipped`, `failed`; `error` tối đa 500 ký tự, gồm tối đa 3 `external_id` lỗi đầu tiên.
Mỗi connector giữ 50 lần chạy gần nhất.

**Giới hạn mỗi lần chạy.** Số tài liệu mới + đổi mỗi lần ≤ `max_documents` của connector (0 = mặc định của node, trần
`Knowledge:ConnectorMaxDocuments`); chạm thì dừng, `partial`, phần còn lại đồng bộ lần sau. Các trần khác (số tài liệu liệt kê,
kích thước file, tarball nén/giải nén, số entry, số trang web) vượt thì báo `KNOWLEDGE_CONNECTOR_LIMIT`. Khoá và mặc định:
[60/01](../60-van-hanh/01-infra-va-node.md#connector-tri-thức). File lớn hơn 25 MB (giới hạn của Files) là tài liệu lỗi.

**Hạn mức.** Kiểm trước mỗi tài liệu mới/đổi (hạn mức theo workspace ở [Store vector](#store-vector-c-54)). Hết hạn mức → lần chạy dừng
`failed`, không mirror; `UpsertDocument` trả `KNOWLEDGE_QUOTA`. Hạn chunk/dung lượng gói lúc xử lý vẫn làm nguồn `failed` như trước.

**Xoá connector** (`DeleteConnector`)
- Mặc định: connector bị xoá, worker dọn dần nguồn của nó (tối đa 200 nguồn/lượt, gồm file) tới khi hết.
- **Giữ tài liệu thành nguồn thường** (`keep_sources`): nguồn tách khỏi connector, thành nguồn tải lên bình thường.
- Đang chạy thì lần chạy tự huỷ ở nhịp lease kế tiếp.

**Bảo mật**
- Bí mật niêm phong bằng `SecretBox` theo id connector; API chỉ trả `has_secret` và `secret_hint` (`…` + 4 ký tự cuối khi bí mật ≥ 12 ký tự).
  Bí mật không vào log, lỗi hay lịch sử chạy. Sửa với ô bí mật trống = giữ bí mật cũ, trừ khi host của nguồn đổi (`endpoint`, `base_url`, `url`):
  khi đó trả `VALIDATION_FAILED`, phải nhập lại bí mật để bí mật cũ không bị gửi tới host mới.
- Connector `workspace`/`private` không được trỏ tới địa chỉ nội bộ (cùng danh sách dải chặn như [store](#store-vector-c-54)) trừ khi
  `Knowledge:AllowPrivateConnectorHosts = true` (cờ riêng, mặc định `false`; `appsettings.Development.json` bật). Kiểm khi lưu, khi kiểm tra,
  và mỗi lần nối khi chạy (redirect cũng qua). Lỗi: `KNOWLEDGE_CONNECTOR_HOST`. Connector `instance` không bị chặn.
- HTTP của connector: không qua proxy, tối đa 5 redirect, không giải nén tự động, timeout 2 phút, `User-Agent: Copilot-Knowledge/1.0`.
- Git: tarball giải nén trong bộ nhớ theo luồng, không ghi đĩa, có trần byte nén, byte giải nén và số entry. Chỉ lấy file thường
  (bỏ symlink, hardlink, thiết bị, thư mục); từ chối đường dẫn tuyệt đối, có `..`, `\`, NUL hoặc đoạn rỗng.
- Git gửi token qua `Authorization` (GitHub/GitLab: `Bearer`, Gitea: `token`); HTTP client bỏ header này khi redirect.
- S3 và sitemap: XML đọc với DTD bị cấm. S3 ký SigV4 bằng bộ ký dùng chung với kho file.

**API đẩy** (connector kind `push`)
1. Tạo connector `push` ở tab Connector; ghi lại id connector.
2. Tạo API key gắn workspace: Admin Dashboard → Thành viên & key (`CreateApiKey` với `key_workspace_id`). Key gắn workspace khác bị từ chối.
3. Gọi `KnowledgeService` bằng gRPC hoặc gRPC-Web với header `Authorization: Bearer cpk_…`. Quyền như bảng Phạm vi.

| RPC | Trường | Kết quả |
|---|---|---|
| `UpsertDocument` | `workspace_id`, `connector_id`, `external_id` (1–512 ký tự), `version` (1–200), `name` (tên file có đuôi), `media_type` (rỗng thì theo đuôi), `content` (≤ 25 MB) | `source_id`, `result` = `added` / `updated` / `unchanged` |
| `DeleteDocument` | `workspace_id`, `connector_id`, `external_id` | `deleted` true/false |

Push không có lịch sử chạy; số tài liệu xem ở cột tài liệu của connector. Đổi `version` mà nội dung giữ nguyên vẫn trả `unchanged`.
`external_id`/`version` có ký tự điều khiển hoặc connector không phải kind `push` → `VALIDATION_FAILED`; tài liệu không nạp được → `KNOWLEDGE_UNSUPPORTED`.

**Mã lỗi**
| Mã (`KNOWLEDGE_…`) | Khi nào |
|---|---|
| `CONNECTOR_NOT_FOUND` | Connector không có hoặc người gọi không được thấy |
| `CONNECTOR_KIND` | Node không có provider cho kind, hoặc đổi kind của connector đã có (kind lạ: `VALIDATION_FAILED`) |
| `CONNECTOR_CRON` | Cron sai, múi giờ không có trên node, lịch không bao giờ chạy, hoặc dày hơn khoảng tối thiểu |
| `CONNECTOR_HOST` | Endpoint trỏ tới dải bị chặn |
| `CONNECTOR_SOURCE` | Nguồn lỗi, từ chối xác thực, hoặc đọc một tài liệu quá 2 phút |
| `CONNECTOR_LIMIT` | Vượt giới hạn tài liệu, file, tarball, số trang, hoặc lần chạy quá hạn |
| `CONNECTOR_EMPTY` | Quét ra 0 tài liệu khi connector đang có nguồn; không xoá gì |
| `CONNECTOR_INTERRUPTED` | Lần chạy bị bỏ dở (node dừng, lease hết hạn hoặc bị nhận lại, connector bị xoá giữa chừng) |
| `SOURCE_BUSY` | `UpsertDocument` vào nguồn đang `processing` |
| `UNSUPPORTED` | `UpsertDocument` với tài liệu không nạp được |
| `QUOTA` | Hết hạn mức |

## Ngữ cảnh làm việc (C-56)
Ngữ cảnh làm việc là luật, kỹ năng, quy ước mà agent cần biết khi làm việc, khác tài liệu tra cứu ở các mục trên. Nó nằm trong
context pack, được ghép vào lượt chạy của Chat và mở cho app bên ngoài qua `/mcp` ([20/10](10-connector-tai-khoan.md#5c-ngữ-cảnh-qua-mcp-c-56)).
Giao diện: Admin Dashboard → Tri thức → tab **Ngữ cảnh** ([30/01](../30-ui/01-admin-dashboard.md#9-tri-thức)). Thiết kế: [20/12](12-tri-thuc-mo-rong.md) §9.

```
Admin (sửa tay) | connector đích context (C-55) ─▶ knowledge.context_items (tóm tắt theo hash, phiên bản)
   ContextEmbedWorker ─▶ bge-m3 ─▶ knowledge.context_chunks (DB chính)
đọc:  AgentLoop (khối "Working context", kết quả tool_load) | tool context_* | /mcp resources, prompts
```

**Ba lớp**

| Lớp | Áp cho | Đọc | Sửa |
|---|---|---|---|
| `shared` (Chung) | Mọi workspace của instance | Mọi người đã đăng nhập | Quản trị hệ thống, bằng phiên đăng nhập hoặc key **không** gắn workspace |
| `workspace` | Một workspace | `workspace.read` | `knowledge.manage` |
| `personal` (Cá nhân) | Một người trong một workspace | Chính chủ (+ `workspace.read`) | Chính chủ |

- Quản trị hệ thống không đọc được lớp cá nhân của người khác.
- Không thấy pack/item → `KNOWLEDGE_CONTEXT_NOT_FOUND`; thấy mà không được sửa → `IAM_PERMISSION_DENIED`.
- Xem cấu hình ngữ cảnh: mọi người đã đăng nhập; sửa: quản trị hệ thống.
- Lớp, workspace của pack và pack của item không đổi sau khi tạo.

**URI.** `context://{layer}/{pack}/{path}`, ví dụ `context://shared/knowledge/planning/skills/plan-authoring/SKILL.md`.
Liệt kê và phân trang theo thứ tự chuỗi URI.

**Ràng buộc**

| Trường | Luật |
|---|---|
| Tên pack | `^[a-z0-9][a-z0-9-]{0,63}$`, duy nhất trong cùng (lớp, workspace, chủ) |
| `mcp_server` của pack | Rỗng hoặc `^[a-z0-9][a-z0-9-]{0,23}$` (cùng luật tên server C-08) |
| Path | 1–512 ký tự, không ký tự điều khiển, không `\`, không bắt đầu bằng `/`, không đoạn `.`/`..` |
| Nội dung | UTF-8 hợp lệ, ≤ 262 144 byte |
| Tiêu đề / mô tả pack / tóm tắt nhập tay | ≤ 200 / ≤ 2000 / ≤ 2000 ký tự; tiêu đề và tóm tắt của item là một dòng, không ký tự điều khiển |
| Câu tìm (`context_search`, tìm trong Admin, câu hỏi của **Xem trước**) | ≤ 2000 ký tự |
| Số lượng | ≤ 5000 item mỗi pack, ≤ 100 pack mỗi (lớp, workspace, chủ) |

**Tóm tắt và loại** (không gọi model)
- Tóm tắt = `description` trong frontmatter; không có thì đoạn văn đầu của phần thân (bỏ tiêu đề và khối code); không có thì dòng tiêu đề đầu.
  Cắt ở `summary_tokens × 3` ký tự tại ranh giới từ, thêm `…`. Frontmatter đọc từng dòng `key: value`, không dùng thư viện YAML.
- Tiêu đề = `name` trong frontmatter → dòng `# ` đầu → tên thư mục cha nếu file là `SKILL.md` → tên file bỏ đuôi.
- Tóm tắt chỉ sinh lại khi hash nội dung đổi. Nhập tóm tắt tay thì giữ nguyên; gửi tóm tắt rỗng thì quay về tự động.
  Đổi `summary_tokens` không tóm lại item cũ cho tới khi nội dung đổi.
- Loại: `kind` trong frontmatter nếu hợp lệ; ngược lại theo path, xét lần lượt:

| Path | Loại |
|---|---|
| File `SKILL.md` trong thư mục `skills` | `skill` |
| Thư mục `agents` | `agent` |
| Thư mục `hooks` | `hook` |
| Thư mục `styles` hoặc `output-styles` | `style` |
| Đoạn đầu `tools` | `tool` |
| File `CLAUDE.md` / `AGENTS.md`, hoặc thư mục `rules` | `rule` |
| Còn lại | `doc` |

  Loại đổi tay trong Admin được giữ, đồng bộ sau không ghi đè.

**Phiên bản.** Mỗi lần lưu làm đổi path, loại, tiêu đề, tóm tắt hoặc nội dung tăng `version` của item và pack, ghi một bản vào
`knowledge.context_item_versions`, rồi chỉ giữ `keep_versions` bản mới nhất. Lưu y nguyên không tăng gì. Đọc bản đã bị dọn → `KNOWLEDGE_CONTEXT_NOT_FOUND`.
"Khôi phục" trong Admin là lưu lại nội dung cũ thành bản mới.

**Nhúng và tìm theo nghĩa**
- Văn bản nhúng = tiêu đề + tóm tắt + nội dung, cắt chunk như tài liệu; chunk cùng hash trong item dùng lại vector cũ. Chỉ đổi loại hoặc path thì không nhúng lại.
- `ContextEmbedWorker` chạy trên mọi node (`Knowledge:ContextWorkers` vòng, mặc định 1, tick 3 s), nhận việc bằng `SKIP LOCKED`.
  Item đổi trong lúc đang nhúng thì kết quả cũ bị bỏ, item nhúng lại.
- Nhúng lỗi thì item thành `failed` và được thử lại sau 5 phút, tối đa 3 lần; nhúng treo quá 10 phút tính là một lần lỗi.
  Item `failed` vẫn đọc và liệt kê được, không ra trong tìm theo nghĩa. Lưu đổi tiêu đề, tóm tắt hoặc nội dung thì đếm lại từ đầu.
- Vector nằm ở DB chính, quét chính xác (không HNSW), không đi store của workspace (C-54) và không tính vào hạn mức tri thức.
- Tìm: nhúng câu hỏi, lấy chunk gần nhất trong các pack người gọi thấy, gộp theo item, điểm = `1 - khoảng cách cosine`; mặc định 6 kết quả, tối đa 20.

**Cấu hình ngữ cảnh** (bảng `knowledge.context_settings`, một bộ cho cả instance, sửa ở Admin → Tri thức → Ngữ cảnh → **Ngân sách ngữ cảnh**)

| Khoá | Mặc định | Miền | Ý nghĩa |
|---|---|---|---|
| `shared_tokens` / `workspace_tokens` / `personal_tokens` | 1200 / 1200 / 600 | 0–20 000 (0 = tắt lớp) | Ngân sách khối chung của từng lớp trong một lượt |
| `mcp_tokens` | 1500 | 0–20 000 | Ngân sách cho mỗi MCP server được gắn |
| `summary_tokens` | 300 | 50–1000 | Độ dài tóm tắt tự động |
| `stale_days` | 90 | 0–3650 (0 = không đánh dấu) | Số ngày không dùng thì đánh dấu stale |
| `keep_versions` | 5 | 1–50 | Số phiên bản giữ mỗi item |

Token là ước lượng `(số ký tự + 2) / 3`, không theo tokenizer của model. Node đọc cấu hình qua bộ đệm 60 s: node đã lưu thấy ngay, node khác chậm tối đa 60 s.

**Ghép vào lượt chạy**
1. Đầu lượt, `AgentLoop` hỏi nguồn ngữ cảnh với câu hỏi cuối của người dùng và tên các tool của agent. Khối "Working context" gồm item của pack
   bật **tự nạp** (`auto_inject`) mà người chạy thấy, trừ item stale. Phần ngữ cảnh nối sau instructions, cách một dòng trống, thành system message đầu tiên.
2. Mỗi lớp có ngân sách riêng; ngân sách 0 thì bỏ lớp. Mọi dòng vừa ngân sách thì lấy hết theo thứ tự path. Vượt thì:
   - giữ chỗ trước cho dòng `(+N more; use context_search)`; dòng này tính vào ngân sách;
   - xếp item theo khoảng cách cosine gần nhất giữa câu hỏi và chunk của item, rồi theo path. Câu hỏi cắt còn 4000 ký tự, nhúng một lần mỗi lần
     dựng ngữ cảnh, hạn 10 s. Lỗi hoặc quá hạn thì xếp theo path; item chưa có chunk xếp cuối;
   - lấy lần lượt các dòng còn vừa chỗ (dòng quá dài thì bỏ qua, xét dòng sau), in theo path, rồi thêm dòng `(+N more; …)`.
   Không còn chỗ cho dòng nào thì bỏ cả lớp. Mỗi lớp đọc tối đa 2000 item.
3. Có ít nhất một khối thì chuyên gia động được nạp thêm tool `context_*` để đọc chi tiết (khi chưa chạm trần 32 mẫu tool đã nạp).
4. Tool tên `<server>__…` gắn ngữ cảnh của `<server>` nếu có pack đặt `mcp_server` = `<server>`. Tool có sẵn của agent thì khối nằm trong system message
   đầu lượt; tool chuyên gia nạp bằng `tool_load` thì khối nằm ở trường `context` của kết quả `tool_load`.
   Khối của server lấy item mọi lớp, kể cả item stale. Toàn văn của cả nhóm vừa `mcp_tokens` (và ≤ `3 × mcp_tokens` ký tự) thì đưa toàn văn,
   xếp chung → workspace → cá nhân rồi theo path; vượt thì dạng mục lục như bước 2. Nhiều server thì xếp theo tên server. `mcp_tokens` = 0 thì không gắn.
5. Mỗi khối chỉ gắn một lần mỗi run (ghi trong checkpoint, giữ qua resume). Khối chung được tính là đã gắn ngay ở lần dựng đầu, kể cả khi rỗng.
   Nguồn lỗi thì lượt chạy tiếp như không có ngữ cảnh.
6. Item được đưa vào được đánh dấu đã dùng: bỏ stale ngay, `last_used_at` ghi tối đa một lần mỗi giờ.

```
## Working context
Index of shared, workspace and personal context (summaries only). Read an item with context_get {"uri": "<uri>"}; search with context_search.
### Shared
- context://shared/… [skill] plan-authoring — …
(+3 more; use context_search)
### Personal
- context://personal/… [rule] … — …
```
```
## Context for MCP server "docs"
### <title> (<uri>)
<content>
```
Mỗi dòng mục lục có dạng `- <uri> [<kind>] <title> — <summary>`; ký tự điều khiển và xuống dòng trong tiêu đề, tóm tắt thành khoảng trắng.
Câu `Read an item with context_get …` chỉ có khi lượt chạy có tool `context_get` hoặc `tool_load`. Lớp không có dòng nào thì bỏ cả tiêu đề lớp
(ví dụ trên không có `### Workspace`). Khối nằm trong system message tính vào phần `System` của kích thước ngữ cảnh; khối trong kết quả
`tool_load` tính vào `Messages` và đi qua compaction của thread. Chỉ `AgentLoop` ghép ngữ cảnh; lượt chạy của MAF runner (C-30) thì không.

**Tool cho model** (plugin `context`, "Ngữ cảnh làm việc"; chỉ đọc)

| Tool | Tham số | Trả |
|---|---|---|
| `context_list` | `layer`, `kind`, `limit` (1–200, mặc định 100) | `items` (uri, kind, title, summary, stale), `more` |
| `context_get` | `uri`, `offset`, `length` (1–100 000, mặc định 20 000 ký tự) | uri, title, kind, version, content, truncated |
| `context_search` | `query` (≤ 2000 ký tự), `limit` (1–20, mặc định 6) | `results` (n, uri, title, kind, score, snippet ≤ 400 ký tự) |

Lời gọi không có người dùng đăng nhập trả `{"error":"context needs a signed-in user"}`. `context_get` không thấy item trả
`{"error":"KNOWLEDGE_CONTEXT_NOT_FOUND: …"}`. `context_get` và `context_search` đánh dấu item đã dùng.

**Gắn ngữ cảnh cho MCP server ngoài.** Đặt `mcp_server` của pack bằng **tên** MCP server (C-08). Pack chung gắn `docs` áp cho server tên `docs`
ở mọi workspace; pack workspace/cá nhân chỉ áp trong workspace đó. Một server nhận được nhiều pack. Đổi tên server ở workspace thì phải sửa `mcp_server` của pack.

**Connector đích context.** Connector C-55 (`s3`, `git`, `web`, `push`) chọn **Đích** khi tạo: `sources` (nguồn tri thức, như cũ) hoặc `context` (một pack).
Không đổi được đích và pack sau khi tạo (`VALIDATION_FAILED`).

| Phạm vi connector | Lớp pack phải có |
|---|---|
| `instance` | `shared` |
| `workspace` | `workspace`, cùng workspace |
| `private` | `personal`, cùng workspace, chủ pack = chủ connector |

- Sai lớp → `KNOWLEDGE_CONTEXT_TARGET`; pack không thấy → `KNOWLEDGE_CONTEXT_NOT_FOUND`.
- Connector `instance` đích context (ghi vào pack chung) chỉ tạo, sửa, xoá được bằng phiên đăng nhập hoặc key **không** gắn workspace;
  ngược lại → `IAM_PERMISSION_DENIED`.
- Path của item = `external_id`. Bỏ qua tài liệu không đổi như C-55 (cùng `version` → không đọc; cùng hash → chỉ cập nhật `version`).
  Chỉ nhận `text/markdown`, `text/plain`; loại khác bị bỏ qua. Nội dung không phải UTF-8 → `KNOWLEDGE_CONTEXT_ENCODING`;
  quá 262 144 byte → `KNOWLEDGE_CONTEXT_LIMIT`.
- Path đã có item nhập tay hoặc item của connector khác → tài liệu đó lỗi (`KNOWLEDGE_CONTEXT_PATH_TAKEN`), không ghi đè. Item do connector ghi mà sửa tay sẽ bị ghi đè khi nguồn đổi;
  xoá tay thì lần đồng bộ sau thêm lại.
- Mirror chỉ xoá item của chính connector. Xoá connector: mặc định dọn item của nó theo lô 200; **giữ tài liệu** thì item ở lại, tách khỏi connector.
- Số tài liệu của connector = số item còn sống của nó. Push: `UpsertDocument` trả `source_id` là id item.

**Xoá và stale**
- Xoá item: xoá mềm item, xoá chunk. Xoá pack: xoá mềm pack và item; pack đang là đích của connector → `KNOWLEDGE_CONTEXT_PACK_IN_USE`.
- Lúc khởi động và sau đó mỗi giờ, worker đánh dấu `stale` item không dùng quá `stale_days` (tính từ lần dùng cuối, chưa dùng thì từ lúc tạo). Chỉ đánh dấu, không xoá.
  Item stale bị loại khỏi khối chung nhưng vẫn đọc, tìm, gắn MCP được; dùng lại thì hết stale. **Xem trước** trong Admin cũng tính là một lần dùng.

**Mã lỗi**

| Mã (`KNOWLEDGE_…`) | Khi nào |
|---|---|
| `CONTEXT_NOT_FOUND` | Pack/item/phiên bản không có hoặc người gọi không thấy |
| `CONTEXT_NAME_TAKEN` | Trùng tên pack trong cùng (lớp, workspace, chủ) |
| `CONTEXT_PATH_TAKEN` | Trùng path trong pack, kể cả khi connector ghi vào path của item nhập tay hoặc của connector khác |
| `CONTEXT_LIMIT` | Vượt giới hạn nội dung (cả tệp connector đẩy vào), số item hoặc số pack |
| `CONTEXT_TARGET` | Phạm vi connector không khớp lớp pack |
| `CONTEXT_PACK_IN_USE` | Xoá pack đang là đích của connector |
| `CONTEXT_ENCODING` | Connector đẩy nội dung không phải UTF-8 |

Sai định dạng trường (kể cả câu tìm quá 2000 ký tự, đổi đích hoặc pack của connector) → `VALIDATION_FAILED`.

## Quan sát (Admin Dashboard)
- **Tri thức**: nguồn (trạng thái theo bước, chunk, thực thể, quan hệ), chunk + 16 giá trị đầu của vector + chuẩn, tìm thử,
  đồ thị (layout lực co vừa khung, zoom/pan, lọc theo loại/tên/số node, bấm node để xem quan hệ và tập trung quanh nó).
- **Dòng dữ liệu**: sơ đồ đường đi yêu cầu (trình duyệt → node → `runs.queue` → chuyên gia → model / sandbox / vision / tri thức /
  MAF runner) và đường tri thức (worker → embedding → pgvector/bảng đồ thị) với số liệu thật theo cửa sổ thời gian (`OpsService.GetFlowStats`).
- **Session → Luồng**: sơ đồ tuần tự trực tiếp của một run (người dùng ↔ Copilot ↔ model ↔ tool/dịch vụ ↔ người duyệt).

## Chưa làm
Tìm kết hợp từ khoá (BM25) + vector; rerank; dọn dữ liệu tri thức khi xoá mềm workspace; đồ thị nhiều bước trong tra cứu; trích nguồn có link
mở đúng đoạn trong UI.

Store vector (C-54):
- Dọn bản thừa ở store cũ của nguồn ghi kép trong lúc chuyển.
- Chưa chạy với Qdrant thật; chưa kiểm gói chunk trên S3; chưa có kịch bản hai mover tranh lease.
- `ListStores` báo `builtin` "0 workspace" khi các workspace dùng nó chưa có hàng `workspace_stores`.

Connector nguồn (C-55):
- Web: không đọc robots.txt, không hỗ trợ trang cần đăng nhập.
- S3: chỉ path-style (chưa virtual-hosted).
- Git: một nhánh, không submodule, không LFS; commit đổi thì tải lại cả tarball (không diff theo commit; tài liệu không đổi vẫn bỏ qua theo hash).
- Push không có lịch sử chạy.
- Không chuyển chủ file của nguồn connector khi người tạo rời workspace.
- Blob của file cũ (S3) chỉ bị xoá khi file được xoá qua `FileStore`; file có từ trước C-55 không được dọn.

Ngữ cảnh làm việc (C-56):
- Lớp chung áp cho cả instance; chưa chia sẻ theo nhóm workspace. Ngân sách chỉ cấp instance, không ghi đè theo workspace.
- Token là ước lượng theo ký tự, không theo tokenizer của model.
- Vector ngữ cảnh quét chính xác ở DB chính, không HNSW, không chuyển store.
- Gắn MCP theo tên server, không theo id.
- MAF runner (C-30) không được ghép ngữ cảnh.
- Xoá workspace chưa dọn pack của nó.

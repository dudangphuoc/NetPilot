# Tri thức: vector + đồ thị (C-31, C-53, C-54)

Module `knowledge` nạp tài liệu thành chunk có embedding và đồ thị thực thể/quan hệ, cô lập theo workspace. Vector của mỗi
workspace nằm ở một store chọn được (mục [Store vector](#store-vector-c-54)); đồ thị luôn ở DB chính. Thiết kế dài hạn: [20/12](12-tri-thuc-mo-rong.md).

## Luồng nạp
```
file (Admin Dashboard "Nạp tài liệu" | 📎 trong chat) ─▶ knowledge.sources (queued)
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
| `knowledge.sources` | không | nguồn, trạng thái, `content_hash` |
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

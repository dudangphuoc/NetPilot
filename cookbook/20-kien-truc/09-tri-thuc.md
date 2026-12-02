# Tri thức: vector + đồ thị (C-31, C-53)

Module `knowledge` nạp tài liệu thành chunk có embedding và đồ thị thực thể/quan hệ, cô lập theo workspace. Hướng mở rộng
(store tách DB, Qdrant, gói chunk, hạn mức): [20/12](12-tri-thuc-mo-rong.md).

## Luồng nạp
```
file (Admin Dashboard "Nạp tài liệu" | 📎 trong chat) ─▶ knowledge.sources (queued)
   KnowledgeWorker (Knowledge:Workers vòng song song, SKIP LOCKED, mọi node) ─▶ trích text (UTF-8 | sandbox extract_text)
   ─▶ TextChunker (~1800 ký tự, chồng 200) ─▶ text_hash từng chunk
   ─▶ bge-m3 /v1/embeddings (1024 chiều) chỉ cho hash chưa có trong workspace
   ─▶ IVectorIndex: knowledge.chunk_vectors (halfvec(1024), HNSW cosine)
   ─▶ model rút thực thể/quan hệ (3 chunk/lần, tối đa Knowledge:GraphMaxCalls lần)
   ─▶ IGraphIndex: knowledge.entities / entity_sources / relations
```
1. Worker nhận nguồn qua `ClaimSource`: chỉ lấy nguồn của workspace đang có ít hơn `Knowledge:WorkspaceConcurrency` nguồn
   `processing` (mặc định 1), ưu tiên workspace ít nguồn đang chạy rồi nguồn cũ nhất. Một workspace lớn không chặn workspace khác.
2. Xử lý lại: chunk có `text_hash` (sha256 của tên model embedding + text, đổi model thì nhúng lại) đã có trong workspace dùng lại embedding cũ, chỉ chunk đổi mới gọi model.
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
| `knowledge.chunk_vectors` | hash `workspace_id`, 32 phần | text, `text_hash`, `embedding halfvec(1024)`, phạm vi; HNSW mỗi phần |
| `knowledge.entities` | hash `workspace_id`, 16 phần | thực thể, `key` = tên viết thường, duy nhất trong workspace; GIN `pg_trgm` trên `key` |
| `knowledge.entity_sources` | hash `workspace_id`, 16 phần | thực thể ↔ nguồn đã nhắc tới nó |
| `knowledge.relations` | hash `workspace_id`, 16 phần | cạnh `(from, to, type)` kèm `source_id` |

- Mã module chỉ đi qua `IVectorIndex` / `IGraphIndex` (bản Postgres `PgVectorIndex`, `PgGraphIndex`); mọi hàm nhận `workspaceId` đầu tiên.
- Xoá nguồn: xoá chunk, quan hệ và liên kết thực thể của nguồn, rồi xoá thực thể không còn nguồn lẫn quan hệ.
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
- Vượt sức một Postgres: giai đoạn 2 ở [20/12](12-tri-thuc-mo-rong.md).

## Quan sát (Admin Dashboard)
- **Tri thức**: nguồn (trạng thái theo bước, chunk, thực thể, quan hệ), chunk + 16 giá trị đầu của vector + chuẩn, tìm thử,
  đồ thị (layout lực co vừa khung, zoom/pan, lọc theo loại/tên/số node, bấm node để xem quan hệ và tập trung quanh nó).
- **Dòng dữ liệu**: sơ đồ đường đi yêu cầu (trình duyệt → node → `runs.queue` → chuyên gia → model / sandbox / vision / tri thức /
  MAF runner) và đường tri thức (worker → embedding → pgvector/bảng đồ thị) với số liệu thật theo cửa sổ thời gian (`OpsService.GetFlowStats`).
- **Session → Luồng**: sơ đồ tuần tự trực tiếp của một run (người dùng ↔ Copilot ↔ model ↔ tool/dịch vụ ↔ người duyệt).

## Chưa làm
Tìm kết hợp từ khoá (BM25) + vector; rerank; hạn mức dung lượng tri thức; đồ thị nhiều bước trong tra cứu; trích nguồn có link
mở đúng đoạn trong UI.

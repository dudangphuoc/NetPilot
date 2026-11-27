# Tri thức: vector + graph (C-31)

## Luồng nạp
```
file (Admin Dashboard "Nạp tài liệu" | 📎 trong chat) ─▶ knowledge.sources (queued)
   KnowledgeWorker (SKIP LOCKED, mọi node) ─▶ trích text (UTF-8 | sandbox extract_text)
   ─▶ TextChunker (~1800 ký tự, chồng 200) ─▶ bge-m3 /v1/embeddings (1024 chiều)
   ─▶ knowledge.chunks (vector(1024), HNSW cosine)
   ─▶ model rút thực thể/quan hệ (3 chunk/lần, tối đa Knowledge:GraphMaxCalls lần) ─▶ Apache AGE graph "kgraph"
```
- **Phạm vi (C-41)**, một cột `owner_user_id` trên `sources` và `chunks`:

  | Phạm vi | Ai nạp | Ai tra được |
  |---|---|---|
  | **Dùng chung** (`owner_user_id` NULL, không `thread_id`) | Admin Dashboard → Tri thức (agent.write) | mọi thành viên workspace |
  | **Riêng tư** (`owner_user_id` = người nạp) | Chat → Tài liệu của tôi (mọi thành viên) | chỉ người đó, trong mọi hội thoại của họ |
  | **Đính kèm hội thoại** (`thread_id`) | 📎 trong chat | chỉ hội thoại đó |

  Kịch bản `knowledge_thread_attachments_stay_in_thread`, `knowledge_private_sources_stay_with_owner`. Ảnh không nhúng (plugin
  vision đọc). Nguồn riêng tư: chủ sở hữu xoá được; người khác cần agent.write.
- Đồ thị: `(:Entity {ws, key, name, type})-[:REL {type, source}]->(:Entity)`; `key` = tên viết thường; xoá nguồn → xoá cạnh của
  nguồn đó và thực thể mồ côi. AGE tạo một schema theo tên graph (nên graph tên `kgraph`, schema bảng là `knowledge`); toán tử của
  AGE phân giải qua `search_path` → `DataSources.Graph` (search_path `ag_catalog,public`).
- Postgres infra: ảnh `copilot/postgres:age` = `pgvector/pgvector:pg17` + AGE `PG17/v1.6.0-rc0` (build từ mã nguồn),
  `session_preload_libraries=age`.

## Tra cứu
Plugin `knowledge` → `knowledge_search(query, limit)`: nhúng câu hỏi → chunk gần nhất (dùng chung + riêng tư của người hỏi + hội thoại hiện tại) + quan hệ
1 bước quanh thực thể có trong câu hỏi; kết quả đánh số `[n]` để chuyên gia trích nguồn (prompt `expert` dặn trích).

### Khi dữ liệu phình to
- Lọc phạm vi nằm **trên chunk** (`workspace_id, owner_user_id, thread_id` + index `chunks_scope`), không join khi lọc; chỉ join
  `sources` lấy tên cho top-k.
- k-NN có lọc dùng **HNSW iterative scan** (pgvector ≥ 0.8, `hnsw.iterative_scan = relaxed_order`, `ef_search = 100` đặt ở mức
  database trong migration): workspace nhỏ giữa nhiều workspace lớn vẫn đủ k kết quả; kết quả sắp lại theo khoảng cách sau quét.
- Xoá nguồn xoá luôn chunk (không giữ chunk "chết" trong index).
- Danh sách nguồn: phân trang keyset `(created_at, id)` 50/trang, lọc theo tên, đếm theo phạm vi bằng một truy vấn (`SourceCounts`).
- Khi một workspace vượt vài triệu chunk: cân nhắc partition `chunks` theo `workspace_id` (hash) và index HNSW theo partition.

## Quan sát (Admin Dashboard)
- **Tri thức**: nguồn (trạng thái theo bước, chunk, thực thể, quan hệ), chunk + 16 giá trị đầu của vector + chuẩn, tìm thử,
  đồ thị (layout lực, màu theo loại).
- **Dòng dữ liệu**: sơ đồ đường đi yêu cầu (trình duyệt → node → `runs.queue` → chuyên gia → model / sandbox / vision / tri thức /
  MAF runner) và đường tri thức (worker → embedding → pgvector/AGE) với số liệu thật theo cửa sổ thời gian (`OpsService.GetFlowStats`).
- **Session → Luồng**: sơ đồ tuần tự trực tiếp của một run (người dùng ↔ Copilot ↔ model ↔ tool/dịch vụ ↔ người duyệt).

## Chưa làm
Tìm kết hợp từ khoá (BM25) + vector; rerank; hạn mức dung lượng tri thức; đồ thị nhiều bước trong tra cứu; trích nguồn có link
mở đúng đoạn trong UI.

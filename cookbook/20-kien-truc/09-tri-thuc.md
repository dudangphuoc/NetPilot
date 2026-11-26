# Tri thức: vector + graph (C-31)

## Luồng nạp
```
file (DevTools "Nạp tài liệu" | 📎 trong chat) ─▶ knowledge.sources (queued)
   KnowledgeWorker (SKIP LOCKED, mọi node) ─▶ trích text (UTF-8 | sandbox extract_text)
   ─▶ TextChunker (~1800 ký tự, chồng 200) ─▶ bge-m3 /v1/embeddings (1024 chiều)
   ─▶ knowledge.chunks (vector(1024), HNSW cosine)
   ─▶ model rút thực thể/quan hệ (3 chunk/lần, tối đa Knowledge:GraphMaxCalls lần) ─▶ Apache AGE graph "kgraph"
```
- Nguồn của workspace: ai trong workspace cũng tra được. File đính kèm trong chat: `thread_id` của hội thoại — chỉ tra được trong
  chính hội thoại đó (kịch bản `knowledge_thread_attachments_stay_in_thread`). Ảnh không nhúng (plugin vision đọc).
- Đồ thị: `(:Entity {ws, key, name, type})-[:REL {type, source}]->(:Entity)`; `key` = tên viết thường; xoá nguồn → xoá cạnh của
  nguồn đó và thực thể mồ côi. AGE tạo một schema theo tên graph (nên graph tên `kgraph`, schema bảng là `knowledge`); toán tử của
  AGE phân giải qua `search_path` → `DataSources.Graph` (search_path `ag_catalog,public`).
- Postgres infra: ảnh `copilot/postgres:age` = `pgvector/pgvector:pg17` + AGE `PG17/v1.6.0-rc0` (build từ mã nguồn),
  `session_preload_libraries=age`.

## Tra cứu
Plugin `knowledge` → `knowledge_search(query, limit)`: nhúng câu hỏi → chunk gần nhất (workspace + hội thoại hiện tại) + quan hệ
1 bước quanh thực thể có trong câu hỏi; kết quả đánh số `[n]` để chuyên gia trích nguồn (prompt `expert` dặn trích).

## Quan sát (DevTools)
- **Tri thức**: nguồn (trạng thái theo bước, chunk, thực thể, quan hệ), chunk + 16 giá trị đầu của vector + chuẩn, tìm thử,
  đồ thị (layout lực, màu theo loại).
- **Dòng dữ liệu**: sơ đồ đường đi yêu cầu (trình duyệt → node → `runs.queue` → chuyên gia → model / sandbox / vision / tri thức /
  MAF runner) và đường tri thức (worker → embedding → pgvector/AGE) với số liệu thật theo cửa sổ thời gian (`OpsService.GetFlowStats`).
- **Session → Luồng**: sơ đồ tuần tự trực tiếp của một run (người dùng ↔ Copilot ↔ model ↔ tool/dịch vụ ↔ người duyệt).

## Chưa làm
Tìm kết hợp từ khoá (BM25) + vector; rerank; hạn mức dung lượng tri thức; đồ thị nhiều bước trong tra cứu; trích nguồn có link
mở đúng đoạn trong UI.

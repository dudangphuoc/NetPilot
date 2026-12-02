# Tri thức mở rộng, đa provider, theo workspace

Trạng thái: **đã duyệt 2026-12-02**; giai đoạn 1 xong ([C-53](../00-tong-quan/03-quyet-dinh.md), [plan 50/06](../50-lo-trinh/06-plan-tri-thuc-gd1.md)); giai đoạn 2 đang triển khai ([C-54](../00-tong-quan/03-quyet-dinh.md), [plan 50/07](../50-lo-trinh/07-plan-tri-thuc-gd2.md), cách dùng ở [20/09](09-tri-thuc.md#store-vector-c-54)); giai đoạn 3 đã có mã ([C-55](../00-tong-quan/03-quyet-dinh.md), [plan 50/08](../50-lo-trinh/08-plan-tri-thuc-gd3.md), cách dùng ở [20/09](09-tri-thuc.md#connector-nguồn-c-55)); giai đoạn 4 đã có mã ([C-56](../00-tong-quan/03-quyet-dinh.md), [plan 50/09](../50-lo-trinh/09-plan-tri-thuc-gd4.md), cách dùng ở [20/09](09-tri-thuc.md#ngữ-cảnh-làm-việc-c-56)). Bối cảnh: dữ liệu tri thức lên hàng GB, nhiều nguồn, đổi liên tục;
cấu trúc hiện tại (C-31, C-41) dồn mọi chunk vào một HNSW và mọi thực thể vào một graph AGE `kgraph`.

## 1. Hiện trạng đo được (2026-12-02)
| Điểm | Hiện tại | Hệ quả khi phình to |
|---|---|---|
| Vector | `knowledge.chunks` một bảng, `vector(1024)` float32, một HNSW cho mọi workspace | 1 triệu chunk ≈ 4 GB vector thô + index; workspace nhỏ phải quét qua index chung (iterative scan) |
| Graph | Một graph AGE, lọc bằng thuộc tính `ws`, không index thuộc tính | `MERGE`/`MATCH {ws, key}` quét toàn bộ nhãn `Entity`; ingest chậm dần tuyến tính |
| Mã | Cypher dựng chuỗi trong `GraphStore.cs` | Trái luật "SQL nằm trong `.sql`" |
| Ingest | Một worker tuần tự, xử lý lại = nhúng lại toàn bộ | Nguồn đổi liên tục → tốn model; một workspace lớn chặn mọi workspace khác |
| Xoá workspace | Không dọn chunk/graph | Dữ liệu mồ côi |

## 2. Nguyên tắc
1. **Nguồn sự thật tách khỏi chỉ mục.** Postgres chính giữ `sources` + manifest chunk (id, ordinal, hash). Text + embedding
   của mỗi nguồn đóng thành một *gói chunk* trong blob store (`Files:Store`: DB hoặc S3/MinIO). Vector store và graph store chỉ
   là **chỉ mục dựng lại được** từ gói → chuyển provider không phải gọi lại model nhúng.
2. **Provider cắm được.** `IVectorIndex` và `IGraphIndex` (mỗi provider một project riêng, đăng ký như module). Mọi hàm nhận
   `workspaceId` bắt buộc; provider tự cô lập theo workspace.
3. **Mỗi workspace gắn một store.** Mặc định dùng store của instance; khách hàng tự khai báo store riêng (Postgres/Qdrant của họ).
4. **Mọi đọc lọc theo workspace**, kể cả nguồn `instance_wide` (truy vấn riêng ở store của instance rồi gộp).

## 3. Vector: pgvector hay Qdrant
| Tiêu chí | pgvector (partition) | Qdrant |
|---|---|---|
| Hạ tầng | Không thêm; dùng Postgres sẵn có hoặc Postgres riêng | Thêm một dịch vụ (container, volume, backup riêng) |
| Dung lượng/RAM | `halfvec(1024)` = 2 KB/vector (giảm 50%); HNSW nên nằm trong RAM | Quantization scalar/binary, vector và index đặt `on_disk` được → RAM thấp hơn nhiều ở cùng quy mô |
| Cô lập workspace | `PARTITION BY HASH(workspace_id)` 32 phần, HNSW mỗi phần; truy vấn chỉ chạm một phần | Payload index `is_tenant` gom điểm theo tenant; v1.16 có *tiered multitenancy*: tenant lớn tách shard riêng trong cùng collection |
| Mở rộng ngang | Dọc (máy lớn hơn) hoặc Postgres riêng cho vector | Cụm phân tán, shard/replica (shard key cần chế độ distributed) |
| Nhất quán | Cùng transaction với metadata nếu chung DB | Hai hệ, đồng bộ qua hàng đợi chỉ mục (outbox) |
| Tìm lai (BM25) | Full-text Postgres (`tsvector`) cạnh vector | Sparse vector + hybrid query sẵn có |
| AOT | Npgsql, đã dùng | `Qdrant.Client` 1.20 (gRPC): audit 2026-12-02 sạch IL khi ghim `Google.Protobuf`/`Grpc.Net.Client` bản trung tâm (C-54) |
| Vận hành | Một kỹ năng (Postgres) | Thêm giám sát, snapshot, nâng cấp |
| Khi nào chọn | Mặc định, đến khoảng chục triệu chunk/instance | Khi HNSW không còn vừa RAM, cần scale ngang, hoặc khách hàng đã có Qdrant |

Khuyến nghị: **pgvector partition + halfvec làm mặc định**, Qdrant là provider thứ hai cắm vào cùng giao diện; chuyển qua lại bằng
cơ chế §6. Không bắt buộc ai chạy Qdrant.

## 4. Graph: nhanh, nhẹ
Đề xuất **bỏ AGE cho tri thức, dùng bảng quan hệ Postgres** (provider `postgres` của `IGraphIndex`):
- `knowledge.entities (workspace_id, id, key, name, type, mentions)` — unique `(workspace_id, key)`, `pg_trgm` trên `key` cho tra
  cứu theo từ trong câu hỏi.
- `knowledge.relations (workspace_id, from_id, to_id, type, source_id)` và `knowledge.entity_sources (workspace_id, entity_id, source_id)`
  — xoá/cập nhật một nguồn chỉ chạm hàng của nguồn đó; thực thể không còn nguồn bị dọn.
- Cả ba `PARTITION BY HASH(workspace_id)` 16 phần. Lân cận 1–2 bước bằng index + CTE có giới hạn; SQL nằm trong `.sql`.
- Vì sao không giữ AGE: không index thuộc tính, cypher trong C#, cần extension tự build. Vì sao không Neo4j: JVM nặng, thêm hạ tầng,
  truy vấn của ta chỉ 1–2 bước. Giao diện vẫn để ngỏ provider graph khác sau này.

## 5. Ingest gia tăng, nhiều nguồn, gần thời gian thực
- **Tài liệu có danh tính ngoài**: `sources.external_id` + `version` (etag/mtime) cho connector (thư mục S3, URL, Git, API đẩy).
  Cùng `external_id` = cập nhật, không tạo nguồn mới.
- **Bỏ qua cái không đổi**: hash nội dung tài liệu (không đổi → dừng); hash từng chunk → chỉ nhúng chunk mới/đổi, chunk cũ giữ
  vector; cache embedding theo hash trong workspace.
- **Hàng đợi chỉ mục** `knowledge.index_ops` (outbox: upsert/delete theo nguồn, đích là store của workspace), worker SKIP LOCKED,
  chạy song song N việc mỗi node, **xoay vòng theo workspace** để workspace lớn không chặn workspace khác.
- **Dọn dẹp**: xoá nguồn → op delete trên mọi store; job định kỳ dọn thực thể mồ côi, gói chunk mồ côi; xoá workspace → `DropWorkspace`
  trên store của nó.
- **Hạn mức** theo workspace (số chunk, dung lượng gói) đặt ở Admin Dashboard; vượt thì từ chối nạp, báo rõ.

GĐ3 làm khác thiết kế này: không có outbox `knowledge.index_ops`; connector lưu tài liệu mới/đổi thành file rồi đưa vào hàng đợi
nguồn sẵn có (`knowledge.sources` + `KnowledgeWorker`), nên nạp từ connector và tải lên đi chung một đường. `version` là ETag (S3),
`sha256:` nội dung (Git), `etag:`/`lm:`/`sha256:` (web) hoặc do client đặt (push); commit Git chỉ là `cursor` của connector, dùng để bỏ qua
cả lần chạy khi nhánh không đổi. Bỏ qua theo hash cả tài liệu (`document_sha256`) trước khi tới hash từng chunk. Xoá nguồn
vẫn đi đường xoá nguồn cũ, chưa có op delete trên mọi store. Cách chạy thật: [20/09](09-tri-thuc.md#connector-nguồn-c-55).

## 6. Chuyển dữ liệu giữa provider
`knowledge.workspace_stores (workspace_id, vector_store_id, graph_store_id, state, target_*)`, `knowledge.stores (id, kind, config niêm phong, phạm vi)`.
Chuyển workspace sang store khác: `state = migrating` → ghi kép op mới vào cả hai store → nạp lại từ gói chunk (không gọi model) →
so số lượng + truy vấn mẫu → đổi `active` → dọn store cũ. Không gián đoạn tra cứu; chuyển ngược cùng cách.

GĐ2 làm khác thiết kế này: không có outbox `index_ops` (ghi kép trực tiếp khi nạp); `workspace_stores` chỉ có `store_id`
(đồ thị ở DB chính, không chuyển); đối chiếu chỉ đếm chunk, không có truy vấn mẫu; chưa `DropWorkspace` khi xoá workspace và chưa có
job dọn gói mồ côi. Cách chạy thật: [20/09](09-tri-thuc.md#store-vector-c-54).

## 7. UI Admin → Tri thức
- Tab **Đồ thị** làm lại: canvas cao `clamp(560px, 70vh, 900px)`, layout tự co vừa khung (không kẹp toạ độ vào mép — lỗi hiện tại),
  zoom/pan, lọc theo loại/nguồn/từ khoá, chỉ hiện nhãn node bậc cao hoặc khi phóng to, bấm node xem lân cận; lấy top-N theo bậc.
- Tab **Hạ tầng** (giai đoạn 2): store đang dùng, dung lượng, hạn mức, nút chuyển store + tiến độ.

## 8. Giai đoạn
| GĐ | Nội dung | Thay đổi |
|---|---|---|
| 1 | Giao diện `IVectorIndex`/`IGraphIndex`; pgvector partition + halfvec; graph bảng quan hệ; migration chép dữ liệu cũ (chunk + `kgraph`); hash chunk; worker song song xoay vòng; UI Đồ thị mới | Thay một phần C-31 |
| 2 | Gói chunk trong blob store; `stores`/`workspace_stores`; provider Qdrant; chuyển store; tab Hạ tầng; hạn mức. Đồ thị vẫn ở DB chính | C-54 |
| 3 | Connector nguồn (S3/URL/Git/API đẩy), `external_id`/`version`, lịch đồng bộ | C-55 |
| 4 | Ngữ cảnh chung/riêng (§9): kho context, MCP server resource/tool, gắn ngữ cảnh cho MCP ngoài, compact theo tầng; nạp repo mẫu `knowledge` | Mở rộng C-08, C-37 |

## 9. Ngữ cảnh dùng chung qua MCP (hai chiều)
Dữ liệu mẫu: repo `knowledge` (vai trò → agent + kỹ năng, hook, tool, output style; Markdown có frontmatter). Đây là loại
**ngữ cảnh làm việc** (luật, kỹ năng, quy ước), khác tri thức tài liệu ở §1–§8.

**Hai lớp ngữ cảnh**
| Lớp | Phạm vi | Ai sửa | Ví dụ |
|---|---|---|---|
| Chung | Mọi workspace (hoặc nhóm workspace được chia sẻ) | Quản trị viên hệ thống | Luật nhà, kỹ năng dùng chung, quy ước commit |
| Riêng | Một workspace, hoặc một người trong workspace | Quản trị workspace / chính người đó | Kiến trúc dự án, luật khách hàng, ghi chú cá nhân |

Lưu: `knowledge.context_packs` (lớp, phạm vi, tên, phiên bản) + `context_items` (đường dẫn, loại, tóm tắt, nội dung, hash). Nạp
bằng đồng bộ thư mục/Git (repo mẫu) hoặc sửa trong Admin. Nhúng vector như tài liệu để tra theo nghĩa.

**Chiều 1 — Copilot là MCP server** (mở rộng C-37): resource `context://shared/...`, `context://workspace/...`; tool
`context_list`, `context_get`, `context_search`; prompt theo kỹ năng. Claude Code/Codex/IDE của thành viên dùng chung một kho
thay vì chép plugin từng máy. Mọi lời gọi lọc theo workspace của token.

**Chiều 2 — Copilot là MCP client** (mở rộng C-08): mỗi MCP server bên ngoài gắn được ngữ cảnh chung + riêng (cách dùng, giới
hạn, ví dụ gọi). Khi chuyên gia nạp tool của server đó, harness ghép ngữ cảnh đã gắn vào lượt chạy.

**Compact để không phình**
- Nạp theo tầng: mặc định chỉ đưa **mục lục + tóm tắt** (mỗi item ≤ ~300 token); chi tiết lấy qua `context_get` khi cần.
- Ngân sách token cho mỗi lớp trong một lượt (chỉnh ở Admin); vượt thì chọn theo độ liên quan với câu hỏi.
- Tóm tắt sinh khi nạp/sửa (theo hash, không tóm lại cái không đổi); ngữ cảnh tích luỹ từ kết quả MCP trong hội thoại đi qua
  compaction sẵn có của run (C-runs `compactions`).
- Dọn: item không dùng quá N ngày được đánh dấu, phiên bản cũ giữ K bản.

**GĐ4 làm khác thiết kế này** (C-56)
- Lớp riêng tách thành hai lớp `workspace` và `personal`; lớp chung áp cho mọi workspace, **chưa có** nhóm workspace được chia sẻ.
- Gắn ngữ cảnh cho MCP server ngoài theo **tên server**, không theo id (module tri thức không đọc bảng server của module tools).
- Vector ngữ cảnh ở **DB chính**, quét chính xác, không đi store theo workspace (C-54).
- Ngân sách token chỉ cấp instance, không ghi đè theo workspace.
- Tóm tắt không dùng model: lấy từ frontmatter hoặc đoạn đầu.
- Repo mẫu nạp bằng connector C-55 với đích `context`, không có đường đồng bộ thư mục riêng.

## Nguồn tham khảo
- Qdrant multitenancy: https://qdrant.tech/documentation/manage-data/multitenancy/
- Qdrant tiered multitenancy (v1.16): https://www.businesswire.com/news/home/20251119343840/en/
- Qdrant .NET SDK: https://github.com/qdrant/qdrant-dotnet
- pgvector 0.8 (iterative scan): https://www.postgresql.org/about/news/pgvector-0.8.0-released-2952/

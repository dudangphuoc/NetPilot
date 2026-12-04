# 50/05 — Danh sách cần sửa (sau thẩm định kiến trúc)

- **Ngày:** 2026-11-26 · đối chiếu trực tiếp với mã tại commit `3545400`.
- **Phạm vi:** `src/`, `web/`, `db/`, `proto/`, `deploy/`, `tools/Copilot.CodeGate`, `cookbook/`.
- **Trạng thái gate lúc đối chiếu:** CodeGate `0 enforced violations` · i18n `488 keys, ok` · nghiệm thu `120/120`.

## 0. Giữ nguyên (không nằm trong danh sách sửa)

| Hạng mục | Lý do giữ |
|---|---|
| **Protobuf + gRPC-Web / Connect (C-10)** | Một hợp đồng kiểu chặt cho backend, hai app web và client sinh tự động. Khó đọc payload khi debug được xử lý bằng công cụ (Admin Dashboard Events, `buf curl`), **không** đổi sang REST/JSON. |
| Native AOT 100%, `TreatWarningsAsErrors`, BannedSymbols, 3 source generator | Là lõi "ít magic"; chỉ làm rõ hơn cho người mới (FIX-08, FIX-09), không nới. |
| 1 PostgreSQL cho OLTP + hàng đợi + vector + graph | Giữ triết lý một DB; xử lý phình bảng bằng FIX-12. |

## 1. Đính chính so với bản thẩm định trước

| Bản trước viết | Thực tế trong mã | Ảnh hưởng |
|---|---|---|
| "Gói OpenTelemetry đã tham chiếu" | Gói chỉ khai phiên bản ở `Directory.Packages.props:24-28`; **không project nào `PackageReference`**, không exporter/listener. `ActivitySource` ở `Copilot.Cqrs/Pipeline.cs:7` phát span không ai nhận. | FIX-04 lớn hơn: phải nối OTel vào host trước. |
| "`CPCODE004` hiện chỉ cảnh báo" | `CPCODE004` nằm trong `Enforced` (`tools/Copilot.CodeGate/RuleSet.cs:6`) → hàm 41 dòng làm gate `FAIL`, exit 1. Comment `MethodLengthRules.cs:6` lại ghi "soft limit, reported". | FIX-07 đổi đề bài: chọn một trong hai. |
| ADJ-05 dùng ảnh `pgvector/pg17` | `db/knowledge/202611261500_knowledge.sql:4` chạy `CREATE EXTENSION age` → migration lỗi trên ảnh không có AGE. Bản local còn cần một LLM. | FIX-10 viết lại điều kiện hoàn thành. |
| "SDK Anthropic … Microsoft.AgentGovernance → C-13, C-21" | Governance là **C-13**, Anthropic là **C-21**. | Sửa tham chiếu. |
| "12.447 dòng mã", "15 prototype" | 12.447 là tổng dòng (≈ 9.990 dòng mã); có 17 thư mục spike (gồm 2b, 15b, 15c). | Số liệu. |

## 2. Danh sách cần sửa

Thứ tự ưu tiên: **P0** sửa ngay (rẻ, lệch spec/bảo mật) · **P1** trước khi mời người mới · **P2** trước khi chạy nhiều node / production.

### P0 — Vá nhanh

| Mã | Vấn đề | Bằng chứng | Cách sửa | Xong khi |
|---|---|---|---|---|
| **FIX-01** ✅ | `SecretBox.Open` để plaintext key trong mảng byte | `src/Framework/Copilot.Security/SecretBox.cs:44-51` (Seal có `ZeroMemory`, Open không) | `try { … } finally { CryptographicOperations.ZeroMemory(plain); }`. Ghi chú: `string` trả về không xoá được — giới hạn đã biết. | Có `finally`; scenario providers đạt. |
| **FIX-02** ✅ (giữ bảng, ghi rõ không dùng — CPMIG001 cấm DROP) | Bảng `platform.outbox` không ai dùng | `db/platform/202611251000_platform.sql:2`; không code nào trong `src/` | Ghi rõ trong `cookbook/20-kien-truc/02-backend-aot.md` rằng P1 dùng hàng đợi theo miền (`runs.queue`, `knowledge.sources`, `runs.compactions`); migration mới drop bảng (hoặc giữ, đánh dấu "dành cho P2"). | Tài liệu khớp mã; không còn bảng "ma". |
| **FIX-03** ✅ | Tool trong một bước chạy tuần tự, spec ghi song song tối đa 4 | `src/Harness/Copilot.Harness/AgentLoop.Tools.cs:10` (`foreach`) · spec `cookbook/20-kien-truc/04-agent-runtime.md:25` | Chỉ tool server, không cần duyệt, không phải client tool: chạy qua `SemaphoreSlim(4)`; gom event của từng call rồi phát theo thứ tự call để `seq` ổn định. Không phải "quick win": cần scenario thứ tự + huỷ giữa chừng. | Scenario 2 tool đọc cùng bước nhanh hơn tuần tự; thứ tự `ToolCallStarted/Completed` không đổi. |
| **FIX-07** ✅ (giữ ép, sửa comment + 20/07) | Lệch giữa comment và gate cho `CPCODE004` | `RuleSet.cs:6` vs `MethodLengthRules.cs:6` | Chọn: (a) bỏ `CPCODE004` khỏi `Enforced` (chỉ `report`), hoặc (b) giữ ép và sửa comment + `cookbook/20-kien-truc/07-quy-uoc.md`. Output gate đã tách `FAIL` / `report … (not enforced yet)`, không cần làm lại. | Comment, tài liệu và `RuleSet` nói cùng một điều. |

### P1 — Quan sát được và dễ vào cho người mới

| Mã | Vấn đề | Bằng chứng | Cách sửa | Xong khi |
|---|---|---|---|---|
| **FIX-04** ✅ (span agent.run / model_call / tool_call / governance.decide / provider.attempt; OTLP khi có `OTEL_EXPORTER_OTLP_ENDPOINT`) | OTel chưa nối; runtime không có span | Mục 1, dòng 1 | (1) `PackageReference` OTel vào `Copilot.Server`, bật khi có `OTEL_EXPORTER_OTLP_ENDPOINT`, kiểm sạch AOT. (2) `ActivitySource` cho `Run`, `ModelCall`, `ToolCall`, `Decision` trong `AgentLoop` / `ByokChatClient`. | Có collector → thấy cây span một run; không collector → không tốn gì. Build AOT sạch. |
| **FIX-08** ✅ | Không thấy code sinh ở `obj/` | Không có `EmitCompilerGeneratedFiles` trong `Directory.Build.props` | Bật cho Debug; thêm mục "đọc code sinh" vào `02-backend-aot.md` (vị trí `Cqrs.g.cs`, `*.Sql.g.cs`, `CopilotModules.g.cs`). | Build Debug ra file `.g.cs` trong `obj/`; có hướng dẫn. |
| **FIX-09** ✅ → [00/04](../00-tong-quan/04-them-tinh-nang.md) | Thiếu bài "thêm tính năng đầu tiên" | — | `cookbook/00-tong-quan/04-them-tinh-nang.md`: `.proto` → `buf` → `npm run gen` → GrpcService → Command/Handler → `.sql` → `JsonSerializerContext` → React + `t()` → lệnh kiểm (build, gate, i18n, scenarios). | Một người mới làm theo được mà không vấp lỗi AOT/gate. |
| **FIX-10** ✅ (`compose.local.yaml`, đã chạy thử: migrations + admin + `/chat/` 200) | **Local Standalone Dev** — chưa có cách chạy 1 lệnh trên laptop | Node bắt buộc WireGuard (`cap_add: [NET_ADMIN]`, `WG_HUB_PUB:?`), Postgres/Ollama chỉ qua overlay (`deploy/node/compose.yaml`) | Xem mục 3. | Xem mục 3. |
| **FIX-11** | ~~Chưa có CI~~ → đã có `.github/workflows/ci.yml` (C-35, runner ARC trên prod); chưa chạy nhóm kịch bản gRPC (cần server đang chạy + API key) | Không có `.github/` | `.github/workflows/ci.yml`: build, CodeGate, `buf lint`, i18n-check, scenarios với service Postgres **ảnh `copilot/postgres:age`** (dựng từ `deploy/infra/postgres/Dockerfile`, cache), publish AOT. Dùng lại compose của FIX-10. | PR chạy đủ các bước, 120/120 đạt. |

### P2 — Nhiều node và vận hành lâu dài

| Mã | Vấn đề | Bằng chứng | Cách sửa | Xong khi |
|---|---|---|---|---|
| **FIX-12** ✅ gộp `runs.events` (`EventCompactionWorker`, 5 phút/lần, run kết thúc > 10 phút); file sang S3 khi `Files:Store=s3` (`IFileBlobStore`, `S3BlobStore` ký SigV4 tự viết, CI chạy với versitygw) | `runs.events` phình (mỗi `TextDelta` một dòng), file `bytea` ≤ 25 MB trong DB | Không có job dọn/gộp event; `FileStore.MaxBytes = 25 MB` | Job nền gộp `TextDelta`/`ReasoningDelta` liên tiếp sau khi run kết thúc; giữ driver file Postgres mặc định, thêm `IFileBlobStore` với driver S3/MinIO tuỳ chọn. | Run xong còn ít dòng event, replay vẫn đúng; đổi driver file bằng cấu hình. |
| **FIX-13** ✅ huỷ xuyên node + đẩy sự kiện + WatchRuns qua `LISTEN/NOTIFY` (`RunNotifications`); `CircuitBreaker`/`RateGate` vẫn theo từng node | Trạng thái trong RAM cản chạy ≥ 2 node | `CancelRun.cs:23` chỉ huỷ `executor` cục bộ; `RunFollower.Poll` 300 ms; `RunsGrpcService.cs:51` poll 2 s; `CircuitBreaker`, `RateGate` theo node | Postgres `LISTEN/NOTIFY` cho event mới và lệnh huỷ (không thêm Redis). | Huỷ ở node B dừng run ở node A; `WatchRuns` nhận đẩy ngay. |
| **FIX-14** ✅ (bảng theo dõi ở §5) | Phụ thuộc nội bộ MAF + AGE bản RC | `Copilot.Modules.Maf/MafSessionState.cs:34` (`_pendingApprovalRequests`) · `deploy/infra/postgres/Dockerfile:4` (`PG17/v1.6.0-rc0`) | Theo dõi bản MAF có `ChatHistoryProvider` sạch AOT; nâng AGE lên bản GA khi có. Giữ scenario `maf_*` làm lưới an toàn. | Có mục theo dõi phiên bản trong nhật ký P2. |

## 3. FIX-10 — Local Standalone Dev (chi tiết)

**Mục tiêu:** `git clone` → một lệnh → Chatbox + Admin Dashboard chạy trên laptop, không cần máy infra, WireGuard hay `NET_ADMIN`.

**Thành phần** (`deploy/local/compose.yaml` + `compose.local.yaml` ở gốc):

| Dịch vụ | Ảnh | Ghi chú |
|---|---|---|
| `postgres` | `copilot/postgres:age` dựng từ `deploy/infra/postgres/Dockerfile` | Bắt buộc vì migration knowledge cần `age`. Dựng AGE tốn CPU một lần → build với `nice`, giới hạn 2 CPU; sau đó cache. |
| `copilot` | `copilot/node:latest` | `node-entry.sh` bỏ qua WireGuard khi không có `WG_HUB_PUB`; không `cap_add`. Trỏ `ConnectionStrings__Copilot` vào `postgres` trong mạng compose. |
| `maf-runner` | `copilot/maf-runner:latest` | Giữ như node (chung network namespace). |
| `ollama` *(profile `llm`, tuỳ chọn)* | `ollama/ollama` | Mặc định **không** bật: laptop thường không có GPU. Không bật thì người dùng thêm key BYOK hoặc connector (mục 4) sau khi đăng nhập. |
| `sandbox` *(profile `files`, tuỳ chọn)* | như infra | Mạng `internal`, không ra Internet. |

**Phải sửa trong mã/script:**
1. `deploy/node/node-entry.sh`: WireGuard thành tuỳ chọn.
2. `deploy/local/init.sh`: sinh `.env` local (pepper, `SecretKeys`, admin, mật khẩu DB) — không đụng `deploy/node/.env`.
3. Kiểm và bảo đảm server khởi động được khi không có `Providers:Default` (UI báo "chưa có model" thay vì lỗi).
4. `CLAUDE.md` + `cookbook/60-van-hanh/`: mục "Chạy local".

**Xong khi:** `docker compose -f compose.local.yaml up -d` (sau lần build đầu) mở được `http://127.0.0.1:8088/chat/` và `/admin-dashboard/`, đăng nhập admin seed, chat được với một model (Ollama profile hoặc BYOK); scenario chạy được với Postgres local.

## 5. Phụ thuộc cần theo dõi (FIX-14)

| Phụ thuộc | Đang ghim | Vì sao theo dõi | Khi có bản mới |
|---|---|---|---|
| `Microsoft.Agents.AI` (MAF) | 1.28.0 | `MafSessionState` dựng JSON session với khoá nội bộ `_pendingApprovalRequests` (C-25); `SerializeSessionAsync` hỏng AOT sau duyệt (C-30) | chạy nhóm kịch bản `maf_*` / `maf_runner_*`; nếu `ChatHistoryProvider` sạch AOT thì bỏ khoá nội bộ |
| Apache AGE | `PG17/v1.6.0-rc0` (build từ nguồn, `deploy/infra/postgres`) | bản RC | lên GA: đổi tag trong Dockerfile + `PGTAG` của `deploy/ci/pipeline.sh` + `postgres.version` của gitops `apps/copilot`; kịch bản `knowledge_*` |
| `Microsoft.Extensions.AI` | 10.11.0 | `AgentLoop` tự điều khiển vòng lặp trên kiểu MEAI | đọc changelog phần `FunctionCallContent`, streaming usage |
| `ModelContextProtocol.Core` | 2.2.0 | adapter MCP | kịch bản `mcp_*` |
| Ollama | 0.9.6 | API `/v1` + `OLLAMA_CONTEXT_LENGTH` | khớp `Chat:ContextWindows` (C-32) |
| `Microsoft.Copilot.SDK` | 2.0.3 | sidecar connector (C-36): `PermissionDecision` còn đánh dấu thử nghiệm (`MCPSDK001`, bỏ cảnh báo trong `Copilot.Connector.csproj`); runtime native ~360 MB | kịch bản `connector_*`; thử tay một lượt có tool với tài khoản thật; nếu API quyền ổn định thì bỏ `NoWarn` |

## 4. Tính năng mới đi kèm

Connector tài khoản (dùng gói GitHub Copilot thay API key): [20/10](../20-kien-truc/10-connector-tai-khoan.md).

## 6. Bổ sung 2026-11-27 (người dùng yêu cầu)

| Mã | Vấn đề | Hiện trạng (đã kiểm) | Hướng sửa | Xong khi |
|---|---|---|---|---|
| **FIX-15** 🟡 | Model nhỏ (local) không gọi tool | Lịch sử DB dev: 10 run `auto` chạy model local (qwen3, 2026-11-26 05:08) **có** gọi `get_utc_now`, nhưng phần suy nghĩ (`Okay, the user is asking…`) lọt vào câu trả lời và log sự kiện của các run đó trống; các run deepseek-flash gọi tool bình thường. Prod chưa có run nào dùng tool. Nghi vấn chính: chuyên gia động (C-28) bắt model gọi meta-tool nạp plugin trước, model nhỏ hay bỏ qua bước này hoặc trả lời luôn. | Bộ eval "tool use" chạy trên `qwen3:1.7b/4b/8b` + deepseek (đo: có gọi tool không, đúng tool không, đúng tham số). Thử: nạp sẵn plugin theo câu hỏi (router ngữ nghĩa, không cần meta-tool), `tool_choice` bắt buộc ở bước đầu khi có tool khớp, prompt hệ thống ngắn cho model nhỏ, lọc suy nghĩ khỏi câu trả lời. | Model 8b gọi đúng tool ≥ 90% trên bộ eval; 4b ghi rõ mức đạt; không còn suy nghĩ lọt vào câu trả lời. |
| **FIX-16** ✅ | Admin Dashboard `/sessions` một dòng mỗi run → quá nhiều dòng rời rạc | `pages/Sessions.tsx` liệt kê `runs` | Nhóm theo phiên chat (thread): mỗi dòng một thread — tiêu đề, người dùng, agent/model, số lượt, run lỗi/chờ duyệt, lần cuối; run không thuộc thread (API, Playground, eval) gom thành nhóm riêng. Lọc theo user/agent/trạng thái. | Một hội thoại 20 lượt hiện 1 dòng; vẫn mở được từng run. |
| **FIX-17** ✅ | `/sessions/{id}` chỉ xem một run | `SessionView` nhận `runId` | Trang theo **phiên**: toàn bộ lịch sử chat của thread (mọi lượt, nhánh sửa câu hỏi), người dùng là ai, mỗi lượt mở được trace/tool/duyệt/chi phí của run tương ứng; link cũ `/sessions/{runId}` chuyển về phiên chứa run đó. Cần query mới (thread + runs + user) có kiểm quyền đọc của admin. | Từ một run bất kỳ mở ra thấy cả cuộc hội thoại và người hỏi. |
| **FIX-18** 🟡 | 4 rpc có trong proto nhưng chưa cài | `ChatService.OpenSession` (embed widget); `PluginService.ListTools`, `InvokeTool`, `CancelAgent` trên MAF runner — gọi vào nhận `UNIMPLEMENTED` (đã ghi trong proto, 2026-11-29) | Cài khi làm embed widget và tool từ plugin MAF; không xoá khỏi `v1` (C-10) | Có kịch bản gọi từng rpc thành công |

**Tiến độ 2026-11-27:** FIX-16/17 xong (xem 20/10 §5b). FIX-15: thử thật `qwen3:1.7b` trên stack local **có** gọi
đúng 2 tool; run "lọt suy nghĩ" ngày 26 là trước khi có `ThinkTagChatClient`, log trống do nén sự kiện sau run. Thêm: model
mở thẻ ngầm (QwQ, DeepSeek-R1: chỉ có `</think>`) được tách đúng, không đóng thẻ → coi là câu trả lời. **Còn:** đo bộ eval
mặc định trên `qwen3:4b/8b` (GPU infra) để chốt mức ≥ 90%.

Tính năng mới cùng đợt — **hướng ngược** (app chính chủ gọi vào harness qua MCP, C-37): [20/10 §5](../20-kien-truc/10-connector-tai-khoan.md), MCP-01…07.

## 7. Quản lý task (C-57)

Việc còn lại sau review các wave của [plan 50/10](10-plan-quan-ly-task.md). Kiến trúc: [20/13](../20-kien-truc/13-quan-ly-task.md).
Mục đã sửa trong các vòng fix không ghi ở đây.

| Mã | Phần | Vấn đề | Vị trí | Hướng sửa |
|---|---|---|---|---|
| **TASK-07** | Web | Widget Chat không nối lại run đang chạy khi tải lại trang ✅ đã sửa (1ef4295) | `web/apps/tasks/src/ChatWidget.tsx` | Dùng `ListRuns` như app Chat |
| **TASK-08** | Web, gác | `strip-comments.mjs --assert` không thấy comment trong khối rỗng (`catch { /* … */ }`) ✅ đã sửa (1ef4295) | `apps/chat/src/useLiveRun.ts`, `packages/ui/src/session.tsx`, `packages/ui/src/index.tsx` | Sửa script và xoá các comment đó |
| **TASK-09** | Web, bảo mật | App Chat render `<img>` từ URL ngoài (lộ dữ liệu qua URL ảnh); app Task đã chặn ✅ đã sửa (1ef4295) | `web/apps/chat/src/Markdown.tsx:22` | Làm như `web/apps/tasks/src/Markdown.tsx`: chỉ ảnh file nội bộ |
| **TASK-01** | Lõi | `ItemWriter` không tự kiểm đang ở trong transaction ✅ đã sửa (473b570) | `Items/ItemWriter.cs:11,24` | Kiểm transaction đang mở, ném lỗi lập trình nếu không |
| **TASK-02** | Lõi | Key trùng lúc nhập có thể lộ lỗi 23505 thô ✅ đã sửa (473b570) | `Items/ItemWriter.cs:16` | Đổi mọi đường ra `TASKS_ITEM_KEY_TAKEN` |
| **TASK-03** | Lõi | `ItemRules.Normalize` kiểm cả các trường cũ không đổi ✅ đã sửa (473b570) | `Items/ItemWriter.cs:29` | Chỉ kiểm trường trong patch |
| **TASK-04** | Lõi | `LinkTaskPerson` không kiểm user có là thành viên workspace ✅ đã sửa (473b570) | `People/LinkTaskPerson.cs:26-28` | Kiểm membership trước khi nối |
| **TASK-05** | Lõi | Sự kiện `task.created` thiếu reporter ✅ đã sửa (473b570) | `Items/ItemDiff.cs:11-23` | Thêm trường vào sự kiện tạo |
| **TASK-06** | Lõi, Reports | Không có truy vấn task theo danh sách id; báo cáo đọc từng task (≤ 100) ✅ đã sửa (473b570) | `ReportComposer` | Thêm `GetItemsByIds` vào lõi rồi thay vòng lặp |
| **TASK-11** | Web | Khoá xem trước template thiếu version (xem bản cũ sau khi lưu) ✅ đã sửa (1ef4295) | `web/apps/tasks/src/TemplatesPage.tsx:153` | Thêm version vào key |
| **TASK-13** | Web | Hậu tố loại mục dòng thời gian không qua `t()` ✅ đã sửa (1ef4295) | `web/apps/tasks/src/HistoryPage.tsx:17` | Bọc `t()` + bản EN |
| **TASK-15** | History | `HistorySink` ném lỗi với kind lạ hoặc `refJson` hỏng ⇒ rollback giao dịch của bên gọi ✅ đã sửa (ed65843) | `HistorySink.cs:15-17` | Kiểm ở bên gửi; sink ghi log và bỏ qua thay vì rollback |
| **TASK-16** | History | `ListTouchedTasks` tính cả `task.pdf_exported` là task được động tới ✅ đã sửa (ed65843) | `ListTouchedTasks.sql:9` | Loại kind này |
| **TASK-17** | History | Nghĩa `project_id` null lệch nhau ✅ đã sửa (ed65843) | `ListReleases.sql:7`, `LastPublishedRelease.sql:6` | Thống nhất: null = cả workspace |
| **TASK-18** | History | `release_draft` gọi `IChatClient` thẳng thay vì chuyên gia `auto` (chưa ghi DEVIATION) ✅ đã sửa (ed65843) | `ReleaseComposer` | Gọi qua chuyên gia `auto` hoặc ghi quyết định |
| **TASK-19** | History | `release_draft` trả nội dung do LLM viết vào ngữ cảnh agent (rủi ro injection; đã cần duyệt) ✅ đã sửa (ed65843) | `HistoryTools` | Bọc nhãn nội dung không tin cậy |
| **TASK-20** | Reports | File PDF mồ côi nếu bước sau khi lưu file lỗi ✅ đã sửa (473b570) | `PdfTaskExporter.cs:28` | Lưu file và dòng `exports` cùng transaction hoặc dọn khi lỗi |
| **TASK-21** | Reports | Tên template/file không escape trong Markdown của mục dòng thời gian ✅ đã sửa (473b570) | `PdfTaskExporter.cs:46` | Escape Markdown |
| **TASK-22** | Reports | `RequireEnabledAsync` gọi hai lần ✅ đã sửa (473b570) | `ExportTaskPdf.cs:13` | Bỏ một lần |
| **TASK-23** | Reports | `status_category` không HTML-escape ✅ đã sửa (473b570) | `ReportData.cs:22` | Escape như các trường khác |
| **TASK-10** | Web | Nhiều thẻ PR cùng hiện nút nối GitHub ⇒ có thể mở nhiều device flow song song ✅ đã sửa (e1967dc) | `web/apps/tasks/src/PrCard.tsx:137` | Một nút nối chung cho trang |
| **TASK-12** | Web, Admin | Private key PEM hiện rõ khi nhập ✅ đã sửa (e1967dc) | `web/apps/admin-dashboard/src/pages/Tasks.tsx:104` | Ô nhập kiểu ẩn hoặc tải file |
| **TASK-14** | GitHub, Admin | Installation id nhập tay ✅ đã sửa (e1967dc) | `SaveTaskGitHubRepo` | Thêm RPC liệt kê installation của người dùng |
| **TASK-24** | GitHub | Webhook đọc cả body vào RAM trước khi kiểm chữ ký (giới hạn Kestrel 30 MB) ✅ đã sửa (e1967dc) | `GitHubWebhookEndpoints.cs:12` | Giới hạn kích thước body trước khi đọc |
| **TASK-25** | GitHub | Delivery id không nằm trong phần ký; `SetChecksByHead` không kiểm thứ tự (phát lại `check_suite` cũ ghi đè) ✅ đã sửa (e1967dc) | `ReceiveGitHubWebhook.cs:29`, `SetChecksByHead.sql` | Chống phát lại theo thời điểm sự kiện |
| **TASK-26** | GitHub | Merge giữ khoá dòng PR khi gọi GitHub; merge thành công mà commit DB lỗi thì webhook ghi `via=github` ✅ đã sửa (e1967dc) | `MergeTaskPr.cs:26-36` | Ghi ý định merge trước, gọi GitHub ngoài khoá |
| **TASK-27** | GitHub | `pr_get` trả mô tả/diff thô, chưa bọc nhãn nội dung không tin cậy ✅ đã sửa (e1967dc) | `PrTools.cs:51-55` | Bọc nhãn như nội dung ngoài khác |
| **TASK-28** | GitHub | `FilesAsync` chỉ lấy 100 file đầu, không báo bị cắt ✅ đã sửa (e1967dc) | `GitHubClient.cs:39` | Phân trang hoặc báo `truncated` |
| **TASK-29** | GitHub | `SetUserLoginPoll.sql` thiếu `AND user_id` (phòng thủ) ✅ đã sửa (e1967dc) | `SetUserLoginPoll.sql:2` | Thêm điều kiện |
| **TASK-30** | GitHub | Gắn được repo public nằm ngoài installation ✅ đã sửa (e1967dc) | `SaveTaskGitHubRepo.cs:31` | Kiểm repo thuộc installation |
| **TASK-36** | Gác | CodeGate chưa kiểm mọi csproj có trong `Copilot.slnx` (D14) ✅ đã sửa (1ef4295) | `tools/Copilot.CodeGate` | Thêm luật slnx |
| **TASK-34** | Quality | `LIMIT 5000` cắt dữ liệu không báo ✅ đã sửa (ed65843) | `ListTaskQuality.cs:424` | Phân trang hoặc báo cắt |
| **TASK-35** | Quality | Tính tay song song với worker có thể vi phạm khoá chính (chạy lại được) ✅ đã sửa (ed65843) | `ComputeTaskQuality.cs:360-362` | Khoá theo workspace + tháng |
| **TASK-37** | History | Dòng thời gian chưa nạp vào Knowledge ✅ đã sửa (`feat(tasks): ✨ push task timeline into knowledge`) | `KnowledgeFeed/*`, `HistoryModule` | Đã chốt C-59: worker nạp mỗi dự án × tháng một Markdown vào connector `push` tên `tasks-history` qua `ListConnectorsQuery` + `UpsertDocumentCommand`; không có connector thì bỏ qua + cảnh báo; helper `UntrustedContent` chung ở lõi |
| **TASK-31** | Jira | Webhook áp dụng với `force: true`, không bỏ qua webhook có `updated` ≤ mốc (GET dư; chưa ghi DEVIATION) ✅ đã sửa (9bd5fb5) | `JiraInbox.cs:50` | So mốc trước khi đọc lại issue |
| **TASK-32** | Jira | Body chunked chép hết vào RAM trước khi so giới hạn 1 MB ✅ đã sửa (9bd5fb5) | `JiraWebhookEndpoints.cs:13` | Đọc có giới hạn |
| **TASK-33** | Jira | Ước lượng dưới 60 giây thành `0m` ✅ đã sửa (9bd5fb5) | `JiraRemoteFields.cs:21` | Làm tròn lên 1 phút |
| **TASK-38** | Jira | Trạng thái cũ không có trong `/status` bị gán `todo` khi phát lại changelog, có thể sinh done→todo giả ✅ đã sửa (9bd5fb5) | `JiraHistoryFetch.cs` | Giữ nguyên trạng thái trước khi không ánh xạ được |
| **TASK-39** | Jira | Đổi key sau khi tạo issue, lỗi khác `KEY_TAKEN` thì không thử lại ✅ đã sửa (9bd5fb5) | `JiraPusher.cs` | Cho nhánh cập nhật thử lại đổi key |
| **TASK-40** | Jira | Baseline sau khi tạo lấy giá trị local, không lấy giá trị Jira trả về (nhãn có dấu cách, ước lượng lẻ giây) ✅ đã sửa (9bd5fb5) | `JiraLinker.cs` | Đọc lại issue sau khi tạo |
| **TASK-41** | Jira | Đẩy trường Y xong nâng `jira_updated` = `after.Updated` dù trường X khác baseline (người dùng sửa trên Jira lúc đang đẩy) ⇒ webhook bị coi cũ, poller cũng bỏ, X không bao giờ về ✅ đã sửa (5412a3e) | `JiraLinker.PushedAsync` | Trường ngoài `pushed` khác baseline (hoặc khác `remote` của xung đột đang chờ) thì giữ mốc cũ |
| **TASK-42** | GitHub | Người khác merge trên GitHub cùng head với ý định của A ⇒ ghi `via=site`, người merge là A ✅ đã sửa (5412a3e) | `InsertMerge.sql` | Chỉ đóng ý định thành `site` khi `merged_by_login` khớp login người giữ ý định (không phân biệt hoa thường) |
| **TASK-43** | GitHub | Mọi lỗi gọi merge đều xoá ý định, kể cả timeout/5xx khi GitHub có thể đã merge ✅ đã sửa (5412a3e) | `MergeTaskPr.cs` | Chỉ 4xx xoá ý định; 5xx/mạng/timeout giữ ý định tới hết hạn (5 phút), trả `TASKS_GITHUB_MERGE_UNCONFIRMED` |
| **TASK-44** | GitHub | Sync ghi `checks_at` = lúc ghi, `check_suite` xong trong lúc sync đang đọc bị coi cũ ✅ đã sửa (5412a3e) | `RepoSync.cs`, `UpdatePrDetail.sql` | Chụp giờ trước `ChecksAsync`; không đè checks của webhook mới hơn |
| **TASK-45** | GitHub | Kiểm repo thuộc installation dừng ở 1000 repo ✅ đã sửa (5412a3e) | `GitHubClient.cs`, `SaveTaskGitHubRepo.cs` | `GET /repos/{o}/{r}/installation` bằng JWT của App, so id installation (không dùng `RepoAsync` bằng installation token vì repo public luôn đọc được) |
| **TASK-46** | GitHub | Webhook đóng ý định trước phản hồi merge ⇒ `merge_sha` mãi NULL ✅ đã sửa (5412a3e) | `CompleteMerge.sql` | `FillMergeSha` ghi sha cho bản ghi `site` của chính ý định khi còn NULL |
| **TASK-47** | Reports | File PDF mồ côi khi commit UoW lỗi sau khi exporter trả về ✅ đã sửa (5412a3e) | `PdfTaskExporter.cs` | `IAfterRollback` mới (chạy sau rollback trong `UnitOfWorkBehavior`) xoá file |
| **TASK-48** | Tasks UI | Presence (ai đang xem project/task) chưa có (plan 12 D10) | `useProjectLive.ts`, `WatchProject` | Thêm sự kiện join/leave theo stream, không lưu DB |
| **TASK-49** | Tasks | Bảng/cột/route cũ còn nguyên nhưng không đọc: `tasks_jira.connections.base_url/auth_email/secret`, `tasks_github.workspace_apps`, `workspace_settings`, `workspace_user_tokens`, `app_settings` (plan 13 D15–D16) | `db/tasks/*` | Migration gỡ sau một bản phát hành đã chạy migrator |
| **TASK-50** | Tasks | Thông báo cá nhân (T28) chưa có | — | Thiết kế kênh in-app + mail |
| **TASK-51** | Tasks UI | Nút Jira ở hàng header view, không trong menu "…" như plan 12 D5 (đổi có chủ đích ở 2825905) | `JiraImport.tsx`, `TaskList.tsx` | Giữ; cập nhật plan 12 nếu chốt |
| **TASK-52** | Tasks UI | Role `read` thấy thuộc tính dạng control bị khoá (`disabled`) thay vì ẩn (plan 12 D12); không ghi được | `task/TaskProperties.tsx` | Đổi sang hiển thị chữ thuần nếu muốn đúng D12 |
| **TASK-53** | Identity | Xoá user tay vướng FK `tasks.item_comments.author_user_id` (không `ON DELETE SET NULL`) | `db/tasks/202612110500_task_detail.sql` | Migration thêm `ON DELETE SET NULL` |

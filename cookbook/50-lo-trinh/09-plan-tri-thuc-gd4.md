# PLAN-tri-thuc-gd4 — Ngữ cảnh làm việc chung/riêng: kho context, MCP server, gắn cho MCP ngoài, nạp theo tầng

## Mục tiêu
Giai đoạn 4 của [20/12](../20-kien-truc/12-tri-thuc-mo-rong.md) §8 hàng 4 và §9 (người dùng chốt 2026-12-02). Làm đủ bốn mảng:
(a) kho context `knowledge.context_packs` + `context_items` ba lớp (chung do quản trị hệ thống sửa; riêng cấp workspace; riêng cấp cá nhân), UI Admin xem/sửa, nhúng vector để tra theo nghĩa;
(b) MCP server `/mcp` có resource `context://…`, tool `context_list`/`context_get`/`context_search`, prompt theo kỹ năng, mọi lời gọi lọc theo workspace/người của token;
(c) gắn ngữ cảnh chung + riêng cho MCP server bên ngoài, harness ghép vào lượt chạy khi chuyên gia nạp tool của server đó;
(d) nạp theo tầng (mục lục + tóm tắt), ngân sách token mỗi lớp chỉnh ở Admin, chọn theo độ liên quan khi vượt, đánh dấu item lâu không dùng, giữ K phiên bản.
Repo mẫu `knowledge` nạp bằng **connector GĐ3 dùng lại** với đích mới là context pack. Tóm tắt **không dùng LLM**. Ghi quyết định **C-56**.

## Khảo sát (số liệu có nguồn)
Đường dẫn tắt: `K/` = `src/Modules/Copilot.Modules.Knowledge/`, `S/` = `tools/Copilot.Scenarios/`, `C/` = `src/Channels/Copilot.Channels.Connect/`, `H/` = `src/Harness/`.

- **Nhánh/PR:** `git log --oneline -1 main` → `0ada79e Merge pull request #25 from dudangphuoc/feat/knowledge-phase1`; `gh pr view 25 --json state,mergedAt` →
  `{"mergedAt":"2026-12-02T08:31:34Z","state":"MERGED"}`; `git log main..origin/feat/knowledge-phase1` rỗng. ⇒ PR 25 không nhận thêm commit (xem D1).
- **Cây gốc kiểm được:** `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`, 7 s; CodeGate → `gate: 0 enforced violations`; `(cd proto && buf lint)` → exit 0 (đo 2026-12-02).
- **MCP server hiện có (C-37):** tự viết, không dùng SDK server. `C/Mcp/McpEndpoint.cs:18-24` (`POST/GET/DELETE /mcp`, hook), `:26-45` (`PostAsync`: xác thực, workspace, `McpRpc.DispatchAsync`), `:108-109` (header `X-Copilot-Workspace`).
  `C/Mcp/McpRpc.cs:16` (`DispatchAsync(JsonObject, McpSessions, string?, Guid?, CancellationToken)`), `:25-32` chỉ có `initialize`, `ping`, `tools/list`, `tools/call`; `:47` capabilities chỉ `tools`; `:49` câu `instructions`.
  Không có `resources/*`, `prompts/*`. Kịch bản gọi thẳng `McpRpc.DispatchAsync` trong tiến trình (`S/RunScenarios.Mcp.cs:52`, `:143`).
- **Workspace của token:** `src/Modules/Copilot.Modules.Runs/Mcp/McpSessions.cs:21-28` (key gắn workspace ⇒ dùng workspace đó, header khác ⇒ `MCP_WORKSPACE_KEY`; key không gắn + header ⇒ cần `workspace.read`; không header ⇒ `null`).
  `:34-36` `tools/list` = `ToolCatalog.AvailableAsync` trừ meta-tool, lọc `Mcp:Tools` (mặc định `*`, `McpOptions.cs:8`) ⇒ AITool mới đăng ký trong module tự xuất hiện ở `/mcp`.
  `:80-101` mọi `tools/call` qua tool middleware (governance), scope `ProviderScope(workspace, user, run)`.
- **API key, quyền:** `src/Modules/Copilot.Modules.Identity/Access/RequestAuthenticator.cs:12-27` (`Bearer cpk_…` → `SignIn(userId, isInstanceAdmin, KeyWorkspaceId)`);
  `WorkspaceAuthorizer.cs:15-23` (key gắn workspace khác ⇒ false kể cả quản trị hệ thống); `Permissions.cs:9-10` có `workspace.read`, `knowledge.manage`; `src/Framework/Copilot.Cqrs/AccessKind.cs:5-11` (`InstanceAdmin`, `Authenticated`…).
  Key của `admin bootstrap` **không gắn workspace** (`src/Modules/Copilot.Modules.Identity/Workspaces/BootstrapInstance.cs:27`, tham số workspace `null`).
- **MCP client (C-08):** `src/Modules/Copilot.Modules.Tools/Mcp/McpConnections.cs:23` tên tool `{server.Name}__{t.Name}`; tên server `^[a-z0-9][a-z0-9-]{0,23}$` (`Catalog/ToolRules.cs:9`),
  duy nhất theo workspace (`db/tools/202611251710_tools.sql:18`); `McpToolSource.cs:13` không workspace ⇒ không tool MCP.
- **Ranh giới module:** `modules.json` — `knowledge` dùng `identity`, `files`; `runs` dùng cả `knowledge`. CodeGate `CPARCH001` cấm phụ thuộc chưa khai, `CPSQL020` cấm SQL thư mục `Knowledge` chạm schema khác
  (`tools/Copilot.CodeGate/Rules/SqlRules.cs:46`) ⇒ module tri thức **không đọc được** `tools.mcp_servers`.
- **Harness:** `H/Copilot.Harness/AgentLoop.cs:37-38` (Route rồi thêm **một** system message từ `RenderInstructions`), `:54-67` (`RenderInstructions`); `AgentLoop.Expert.cs:29-45` (`RunMetaAsync`: `tool_load` thêm pattern vào `run.LoadedTools`, trả JSON `{loaded, active}`);
  `ExpertTools.cs:11` (`MaxLoaded = 32`); `AgentLoop.Steps.cs:95` (mỗi bước model resolve tool theo `PatternsOf`); `ContextSize.cs:13-17` (system message đầu = `System`, các system sau = `Summary`).
  `H/Copilot.Harness.Abstractions/RunCheckpoint.cs` có `LoadedTools`, `RoutedPlugins`, chưa có trường ngữ cảnh; `H/Copilot.Harness/CheckpointJson.cs:9` source-gen `RunCheckpoint`.
  `AgentLoop` đăng ký `src/Hosts/Copilot.Server/Program.cs:24`; `ToolCatalog` gom mọi `AITool`/`IToolSource`/`ToolPlugin` từ DI (`src/Modules/Copilot.Modules.Tools/ToolsModule.cs:25`).
  Tool nhận scope qua `AIFunctionArguments.Context[ProviderScope.Key]` (`H/Copilot.Harness/ToolInvoker.cs:13`; mẫu `K/Plugin/KnowledgeTools.cs:20`).
- **Compaction của run:** theo thread — `src/Modules/Copilot.Modules.Runs/Threads/ContextWindows.cs:12,21` (`Chat:AutoCompactPercent` mặc định 80), `Threads/StartChat.cs:39` (`ThreadTree.History` gộp `ListCompactions`), bảng `db/runs/202611262000_compactions.sql`.
  Kết quả tool (kể cả khối ngữ cảnh trả trong kết quả `tool_load`) nằm trong lịch sử hội thoại ⇒ đi qua compaction sẵn có, không cần sửa.
- **Tri thức:** `K/KnowledgeModule.cs:25-27` (`EmbeddingClient`, endpoint `Knowledge:EmbeddingEndpoint`), `K/Ingestion/EmbeddingClient.cs:21` (POST `{endpoint}/embeddings`, lô 16), `:10` 1024 chiều;
  `K/Ingestion/TextChunker.cs:7-8` (1800 ký tự, chồng 200); `K/KnowledgeModule.cs:48-59` (đăng ký connector, plugin `knowledge`). Tên "pack" đã dùng cho **gói chunk** (`K/Sql/Knowledge/GetPack.sql`, `DeletePack.sql`, `K/Persistence/PackRow.cs`)
  ⇒ mọi type/SQL mới của GĐ4 mang tiền tố `Context`.
- **Connector GĐ3 (điểm nối):** `K/Connectors/ConnectorRunner.cs:64-70` (`ContextAsync` nạp nguồn hiện có qua `ConnectorSourcesAsync`), `:101-116` (`DocumentAsync` → `ConnectorDocuments.SyncAsync`), `:118-131` (mirror → `ConnectorDocuments.DeleteAsync`);
  `K/Connectors/ConnectorPurger.cs:12-37` (dọn theo lô 200); `K/Commands/UpsertDocument.cs:24-35`, `K/Commands/PushConnector.cs`; `K/Connectors/ConnectorAccess.cs:10-28` (quyền theo scope `workspace|private|instance`).
  `K/Persistence/ConnectorSourceRow.cs` = `(Id, ExternalId, Version, DocumentSha256, Status, FileId, CreatedBy)`; `K/Connectors/DocumentSync.cs`, `DocumentOutcome.cs` (`Added, Updated, Unchanged, Busy, Unsupported`).
  Bảng `knowledge.connectors` `db/knowledge/202612040900_knowledge_connectors.sql:5-35` (chưa có cột đích).
- **Mẫu cấu hình singleton:** `knowledge.quota_default` (`db/knowledge/202612030900_knowledge_stores.sql:58-63`), lệnh `[Access(AccessKind.InstanceAdmin)]` (`K/Commands/SetQuota.cs:7`).
- **Proto:** `proto/copilot/v1/knowledge.proto` 454 dòng; `KnowledgeConnector` dùng tới trường 20, `SaveConnectorRequest` tới 12; chưa có message tên `Context*` (`grep -hn '^message .*Context' proto/copilot/v1/*.proto` → rỗng).
  `src/Framework/Copilot.Contracts/Copilot.Contracts.csproj` gom `proto/copilot/**/*.proto` ⇒ file proto mới tự build. Web: `web/packages/client/src/index.ts:15,32,65` (import, `api.knowledge`, export).
  `C/ConnectModule.cs:39` `MapGrpcService<KnowledgeGrpcService>()`.
- **Migration:** `find db -name '*.sql' | wc -l` → `38`; mới nhất `db/knowledge/202612040900_knowledge_connectors.sql`; kịch bản kỳ vọng `38` (`S/IdentityScenarios.cs:18`).
- **Scenarios:** `S/RunsFixture.cs:29-30` (cấu hình in-memory + biến môi trường), `:41` `new ToolCatalog(SampleTools.All())` (tool của module **không** vào catalog của fixture), `:43` `AgentLoop`;
  fixture không chạy hosted service ⇒ kịch bản gọi worker trực tiếp. `H/Copilot.Harness.Testing/ScriptedChatClient.cs:10` ghi lại `Requests` (messages + options).
  Danh sách: `S/HarnessScenarios.cs:9-34`, `S/RunScenarios.cs:38-68`, `S/KnowledgeScenarios.cs:27-42`, `S/GrpcScenarios.cs:11-30` (chế độ server, `--knowledge-dir`).
- **Dữ liệu mẫu `<thư mục tài liệu>`** (repo `knowledge`): không phải repo git (`git rev-parse` → `fatal: not a git repository`); `find . -name '*.md' | wc -l` → `54`;
  41 file có frontmatter, cả 41 có `description` (vòng `awk` đếm khối `---`); phân loại theo luật D9: skill 30, agent 10, hook 7, tool 3, style 2, rule 1 (`CLAUDE.md`), doc 1 (`README.md`);
  `find . -name SKILL.md | wc -l` → `30`; file lớn nhất 16 603 byte (`wc -c … | sort -n | tail`), tổng 107 837 byte, `find . -name '*.md' -size +256k | wc -l` → `0`.
- **Embedding giả bag-of-words** (đã có ở thư mục tạm của phiên chính, nội dung chép nguyên vào Lệnh chung): mỗi từ `\w+` băm sha256 vào 1 trong 1024 chiều, chuẩn hoá L2; nhận POST mọi đường dẫn ⇒ endpoint **không** có `/v1`.
- **Không có tokenizer** trong repo (`grep -rnE 'Tokenizer|EstimateTokens' src --include='*.cs'` → rỗng) ⇒ ước lượng token theo D12.
- Quyết định cuối trong sổ: C-55 (`cookbook/00-tong-quan/03-quyet-dinh.md:61`); `grep -c C-56` → `0` ⇒ GĐ4 là **C-56**.

## QUYẾT ĐỊNH ĐÃ CHỐT
Người dùng chốt (2026-12-02): làm đủ 4 mảng; nạp repo mẫu bằng connector GĐ3 dùng lại; tóm tắt không LLM; lớp riêng có cả workspace và cá nhân; cùng nhánh. Các D dưới đây là chi tiết thực thi.

- D1 **Nhánh và PR.** PR 25 đã merge (Khảo sát) nên không nhận commit được. Làm trên nhánh mới `feat/knowledge-phase4` tạo từ `main` (đã tạo: `git switch -c feat/knowledge-phase4` sau `git pull --ff-only origin main`).
  Mọi wave làm **trực tiếp trên cây làm việc** của nhánh này (không worktree); wave **không commit, không push, không stash/reset/đổi nhánh**. Phiên chính commit **một lần cuối** khi người dùng duyệt, rồi push và mở **PR mới** từ nhánh này
  (tiêu đề `feat(knowledge): ✨ working context packs, MCP context, run injection (C-56)`, thân trỏ plan này và PR 25). Ghi một dòng `DEVIATION` vào RUN-LOG khi làm.
- D2 **Migration** `db/knowledge/202612050900_knowledge_context.sql` (chỉ thêm, không DROP, không sửa file cũ). Nội dung nguyên văn ở prompt W1a bước 1. Tóm tắt:
  `knowledge.context_packs` (lớp, workspace, chủ, tên slug, auto_inject, mcp_server, version), `knowledge.context_items` (pack, path, kind, title, summary, content, hash, version, trạng thái nhúng, last_used_at, stale, connector_id),
  `knowledge.context_item_versions`, `knowledge.context_chunks` (`halfvec(1024)`, không HNSW), `knowledge.context_settings` (một hàng `id = 1`),
  `ALTER TABLE knowledge.connectors ADD COLUMN target …, ADD COLUMN context_pack_id …`. `S/IdentityScenarios.cs:18` đổi `38` → `39`.
- D3 **Lớp và phạm vi.** `shared` (`workspace_id` NULL, `owner_user_id` NULL), `workspace` (`workspace_id` có, `owner_user_id` NULL), `personal` (cả hai có). Tên pack duy nhất trong cùng (lớp, workspace, chủ) khi chưa xoá.
  Lớp chung áp cho **mọi workspace của instance**; không có "nhóm workspace được chia sẻ" ở GĐ4.
- D4 **Quyền** (một lớp `ContextAccess` dùng cho mọi lệnh/truy vấn gRPC):
  đọc `shared` = mọi người dùng đã đăng nhập; đọc `workspace` = `workspace.read` trên workspace đó; đọc `personal` = chính chủ + `workspace.read`.
  Sửa `shared` = `user.IsInstanceAdmin` **và** `user.KeyWorkspaceId` rỗng (hoặc `user.IsSystem`); sửa `workspace` = `knowledge.manage`; sửa `personal` = chính chủ + `workspace.read`.
  Không đọc được ⇒ `NotFoundException("KNOWLEDGE_CONTEXT_NOT_FOUND")`; đọc được mà không sửa được ⇒ `ForbiddenException("IAM_PERMISSION_DENIED")`. Quản trị hệ thống **không** đọc lớp cá nhân của người khác.
  `GetContextSettings` = `Authenticated`; `SetContextSettings` = `InstanceAdmin`.
  Đường đọc không qua gRPC (`IContextReader`, `IRunContextSource`, tool `context_*`) tin `ContextScope`/`ProviderScope` do bên gọi đã kiểm (MCP: `McpSessions.WorkspaceAsync`; chat: `StartChatCommand`); vẫn luôn lọc personal theo `UserId`.
- D5 **Điều kiện hiển thị** (dán nguyên vào mọi SQL đọc item/pack theo scope; tham số `@workspace_id` có thể NULL):
  `p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id) OR (p.layer = 'personal' AND p.workspace_id = @workspace_id AND p.owner_user_id = @user_id))`.
  `context_items`, `context_item_versions`, `context_chunks` **không** có cột `workspace_id`; truy vấn chỉ theo id/pack (đã qua `ContextAccess`) ghi `-- copilot:no-workspace items are reached through a pack checked by ContextAccess`.
  SQL lấy **pack theo id** (`ContextGetPack`) chọn cả cột `workspace_id`, `layer`, `owner_user_id` rồi C# kiểm `ContextAccess` ngay sau khi đọc; không lọc workspace trong SQL (bên gọi chưa biết workspace của pack), cột `workspace_id` có mặt nên gate CPSQL010 qua.
- D6 **URI** `context://{layer}/{pack}/{path}` (ví dụ `context://shared/knowledge/planning/skills/plan-authoring/SKILL.md`). Tách: bỏ tiền tố `context://`, đoạn 1 = lớp, đoạn 2 = tên pack, phần còn lại = path.
  Thứ tự liệt kê/phân trang = so sánh chuỗi URI (`COLLATE "C"`).
- D7 **Ràng buộc dữ liệu.** Tên pack `^[a-z0-9][a-z0-9-]{0,63}$`; `title` ≤ 200; `description` ≤ 2000; `mcp_server` rỗng hoặc `^[a-z0-9][a-z0-9-]{0,23}$` (cùng luật tên server C-08; viết lại trong module tri thức vì không được phụ thuộc module tools).
  Path 1–512 ký tự, không ký tự điều khiển, không `\`, không bắt đầu bằng `/`, không đoạn `.` hoặc `..`. Nội dung UTF-8 hợp lệ ≤ 262 144 byte. Tóm tắt nhập tay ≤ 2000 ký tự.
  ≤ 5000 item/pack, ≤ 100 pack mỗi (lớp, workspace, chủ). Vượt ⇒ `InvalidArgumentException("KNOWLEDGE_CONTEXT_LIMIT", …)`; sai định dạng ⇒ `VALIDATION_FAILED` (`ValidationException` với tên trường).
  Trùng tên pack ⇒ `ConflictException("KNOWLEDGE_CONTEXT_NAME_TAKEN")`; trùng path ⇒ `ConflictException("KNOWLEDGE_CONTEXT_PATH_TAKEN")`. `layer`, `workspace_id` của pack và `pack_id` của item không đổi sau khi tạo.
- D8 **Tóm tắt không LLM, theo hash** (`ContextSummary.Build(path, content, summaryTokens)` trả `(Title, Kind, Summary)`):
  frontmatter = khối giữa dòng đầu `---` và dòng `---` kế tiếp; mỗi dòng `key: value` (bỏ nháy đơn/kép bao ngoài); giá trị `>` hoặc `|` lấy các dòng thụt lề kế tiếp nối bằng dấu cách. Không dùng thư viện YAML.
  Summary = `description` của frontmatter; không có thì đoạn đầu của phần thân (khối không rỗng đầu tiên tách bởi dòng trống, bỏ khối bắt đầu bằng `#` hoặc ```` ``` ````); không có thì dòng tiêu đề đầu tiên bỏ `#`.
  Cắt theo `summaryTokens × 3` ký tự tại ranh giới từ, thêm `…` khi cắt. Title = frontmatter `name` → dòng `# ` đầu tiên → tên thư mục cha nếu file là `SKILL.md` → tên file bỏ đuôi.
  Tóm tắt chỉ sinh lại khi `content_sha256` khác `summary_source_sha256` và `summary_manual = false`; người dùng nhập tóm tắt ⇒ `summary_manual = true`, gửi tóm tắt rỗng ⇒ quay về tự động.
- D9 **Loại item** (`skill|agent|hook|style|tool|rule|doc`): frontmatter `kind` hợp lệ → dùng; ngược lại theo path viết thường, tách `/`, xét theo thứ tự:
  file `skill.md` và có đoạn `skills` → `skill`; đoạn thư mục `agents` → `agent`; đoạn thư mục `hooks` → `hook`; đoạn thư mục `styles` hoặc `output-styles` → `style`; đoạn đầu `tools` → `tool`;
  file `claude.md`/`agents.md` hoặc đoạn thư mục `rules` → `rule`; còn lại `doc`. Admin đổi được loại (khi đó lưu kind nhập tay, đồng bộ sau không ghi đè kind nhập tay — cột `kind_manual`).
- D10 **Phiên bản.** Mỗi lần lưu làm đổi `content_sha256` (hoặc title/kind/summary nhập tay) ⇒ `version + 1` cho item, chèn hàng `context_item_versions` (bản mới) rồi xoá bản cũ vượt `keep_versions` (giữ K mới nhất, mặc định 5).
  `context_packs.version + 1` mỗi khi item trong pack thêm/sửa/xoá. Lưu y nguyên ⇒ không tăng gì. `GetContextItem(version)` đọc từ bảng phiên bản; bản đã bị dọn ⇒ `KNOWLEDGE_CONTEXT_NOT_FOUND`.
- D11 **Nhúng và tìm theo nghĩa.** Văn bản nhúng = `title + "\n" + summary + "\n\n" + content`, cắt bằng `TextChunker.Split`; mọi lần lưu làm đổi title, summary hoặc content ⇒ `embed_status = 'queued'`, `embed_attempts = 0` (chỉ đổi kind thì không nhúng lại); dùng lại vector của chunk cùng `text_hash` (sha256 hex của text chunk) trong cùng item.
  Worker `ContextEmbedWorker` (hosted, `Knowledge:ContextWorkers` vòng, mặc định 1, tick 3 s): claim một item `embed_status = 'queued'`, hoặc `failed` với `embed_attempts < 3` và `updated_at` cũ hơn 5 phút,
  hoặc `processing` có `locked_at` cũ hơn 10 phút — `FOR UPDATE SKIP LOCKED LIMIT 1`; ghi chunk trong một transaction **chỉ khi** `version` của item chưa đổi từ lúc claim (đổi ⇒ bỏ kết quả, item đã về `queued`).
  Lỗi ⇒ `failed`, `embed_error` ≤ 500 ký tự, `embed_attempts + 1`. Vector ở DB chính (`knowledge.context_chunks`), không đi store theo workspace (C-54). Tìm: nhúng câu hỏi, quét chính xác `embedding <=> @query::halfvec`
  trên chunk của các pack hiển thị (D5), lấy `limit × 4` chunk gần nhất, gộp theo item lấy điểm cao nhất, trả `limit` item (mặc định 6, tối đa 20); snippet = text chunk cắt 400 ký tự. Điểm = `1 - khoảng cách cosine`.
- D12 **Token** = `ContextTokens.Estimate(text) = (text.Length + 2) / 3` (ước lượng thận trọng theo ký tự, không có tokenizer).
- D13 **Cấu hình ngữ cảnh** (`knowledge.context_settings`, chỉ cấp instance, chỉnh ở Admin): `shared_tokens` 1200, `workspace_tokens` 1200, `personal_tokens` 600, `mcp_tokens` 1500 (mỗi MCP server được gắn), `summary_tokens` 300,
  `stale_days` 90, `keep_versions` 5 (giá trị mặc định khi chèn hàng). Miền hợp lệ: token lớp 0–20 000 (0 = tắt lớp đó), `summary_tokens` 50–1000, `stale_days` 0–3650 (0 = không đánh dấu), `keep_versions` 1–50. Sai miền ⇒ `VALIDATION_FAILED`.
- D14 **Ghép vào lượt chạy (harness).** Hợp đồng ở `H/Copilot.Harness.Abstractions` (nguyên văn prompt W0). `AgentLoop` nhận thêm tham số tuỳ chọn cuối `IRunContextSource? contexts = null`.
  Pattern → tên tool: `(await tools.ResolveAsync(patterns, ScopeOf(run), ct)).Select(t => t.Name)` (`ToolCatalog.cs:26-27`, `ScopeOf` ở `AgentLoop.Steps.cs:173-175`; cùng scope bước model dùng). Khi `agent.Dynamic` và `run.LoadedTools.Count < ExpertTools.MaxLoaded`, thêm tên `ExpertTools.Load` (`tool_load`) vào `ToolNames` làm dấu "model còn nạp được tool". Thêm `ToolPatterns` vào `LoadedTools` chỉ khi còn chỗ (`Count < MaxLoaded`); hết chỗ ⇒ bỏ qua, không báo lỗi.
  (1) `RunAsync`: sau `Route`, resolve tên tool theo `PatternsOf(agent, run)` rồi gọi nguồn với câu hỏi = text tin nhắn user cuối, `Attached = run.AttachedContexts`; nối `Text` (nếu khác rỗng) vào **cuối** system message đầu tiên, cách bằng một dòng trống;
  thêm `Attached` vào `run.AttachedContexts`; nếu `agent.Dynamic` thì thêm từng `ToolPatterns` chưa có vào `run.LoadedTools` (tôn trọng `ExpertTools.MaxLoaded`).
  (2) `tool_load`: sau khi nạp, resolve tên tool của các pattern **vừa nạp**, gọi nguồn với `Attached` hiện tại; `Text` khác rỗng ⇒ thêm trường `"context"` vào JSON kết quả `tool_load`; cập nhật `AttachedContexts` như (1).
  Nguồn ném lỗi (trừ huỷ) ⇒ bỏ qua, chạy như không có ngữ cảnh. Không có nguồn ⇒ hành vi cũ, không đổi một byte system message.
  Resume (`AgentLoop.Resume.cs:8-40`) không dựng lại system message và không gọi nguồn; `AttachedContexts` lưu trong checkpoint (source-gen `CheckpointJson.cs:9`) nên `tool_load` sau resume không gắn lại khối đã gắn. Checkpoint cũ thiếu trường ⇒ danh sách rỗng.
  Nối DI: host đăng ký `AgentLoop` bằng `AddSingleton<AgentLoop>()` (`src/Hosts/Copilot.Server/Program.cs:24`), module tri thức đăng ký `IRunContextSource` qua `AddCopilotModules` (`Program.cs:26`). W2 đổi `Program.cs:24` thành factory tường minh truyền `sp.GetService<IRunContextSource>()` (không dựa vào tham số mặc định của DI). Fixture (`S/RunsFixture.cs:43` `AddSingleton<AgentLoop>()`, có `KnowledgeModule.Register` ở `:49`) giữ nguyên: DI của .NET điền tham số tuỳ chọn khi kiểu đã đăng ký; kịch bản `knowledge_context_chat_receives_context` (W1c) kiểm điều đó qua đường chat thật.
- D15 **Nguồn ngữ cảnh cho lượt chạy** (`ContextRunSource : IRunContextSource`, module tri thức): `Scope.UserId` rỗng ⇒ `RunContext.Empty`.
  Khoá `general` chưa có trong `Attached` ⇒ dựng khối chung từ pack `auto_inject = true` hiển thị theo D5, bỏ item `stale` và item đã xoá, mỗi lớp một ngân sách D13; luôn trả `general` trong `Attached` (kể cả khi khối rỗng).
  Server MCP = phần trước `__` đầu tiên của mỗi tên tool (chỉ khi vị trí `__` > 0); mỗi server chưa có khoá `mcp:<server>` trong `Attached` và có pack hiển thị với `mcp_server = <server>` ⇒ một khối MCP với ngân sách `mcp_tokens`.
  `ToolPatterns = ["context_*"]` khi có ít nhất một khối khác rỗng, ngược lại rỗng. Cấu hình đọc qua `ContextSettingsCache` (W1a tạo ở bước 0, chữ ký cố định trong prompt W1a): `ValueTask<ContextSettingsValues> GetAsync(CancellationToken ct)` giữ bản đọc tối đa 60 s, `void Invalidate()` bỏ bản đang giữ; `SetContextSettingsCommand` gọi `Invalidate()` sau khi ghi ⇒ cùng node thấy ngay, node khác chậm tối đa 60 s; kịch bản đổi cấu hình rồi gọi nguồn ngay dựa vào điều này. Item được đưa vào ⇒ cập nhật `last_used_at = now, stale = false` (chỉ khi `last_used_at` rỗng hoặc cũ hơn 1 giờ).
- D16 **Chọn theo tầng và độ liên quan.**
  Khối chung, mỗi lớp có ngân sách B > 0: dòng item = `- {uri} [{kind}] {title} — {summary}`; tổng `Estimate` các dòng ≤ B ⇒ lấy hết theo thứ tự path; vượt ⇒ nhúng câu hỏi **một lần trong một lần gọi `GetAsync`** (dùng chung cho khối chung và mọi khối MCP của lần gọi đó; không giữ qua lần gọi khác, không cache theo run; hạn 10 s),
  xếp item theo khoảng cách nhỏ nhất giữa câu hỏi và chunk của item (item chưa nhúng xếp cuối, hoà thì theo path), trừ trước khỏi B phần `Estimate` của dòng `(+{n} more; use context_search)` (tính với n là số item của lớp, để luôn chừa chỗ), lấy tham lam các dòng còn vừa phần còn lại, rồi **in theo thứ tự path** các dòng đã chọn, cuối cùng dòng `(+{n} more; use context_search)` với n = số item bị bỏ. Dòng này **tính vào** ngân sách: tổng `Estimate` mọi dòng in ra của lớp ≤ B.
  Nhúng lỗi hoặc quá hạn ⇒ xếp theo path, ghi log cảnh báo. Khối MCP: gộp item các lớp (shared → workspace → personal); tổng `Estimate(content)` ≤ `mcp_tokens` ⇒ đưa **toàn văn**; vượt ⇒ dạng dòng mục lục như khối chung (chọn theo độ liên quan, chừa chỗ cho dòng `(+{n} more…)`, in theo path), cùng ngân sách. Item stale vẫn vào khối MCP.
  Định dạng (chuỗi trong mã, tiếng Anh):
  ```
  ## Working context
  Index of shared, workspace and personal context (summaries only). Read an item with context_get {"uri": "<uri>"}; search with context_search.
  ### Shared
  - context://shared/… [skill] plan-authoring — …
  (+3 more; use context_search)
  ### Workspace
  ### Personal
  ```
  ```
  ## Context for MCP server "docs"
  ### <title> (<uri>)
  <content>
  ```
  Lớp/khối không có dòng nào thì bỏ cả tiêu đề của nó; khối chung không có lớp nào ⇒ `Text` rỗng.
  Câu `Read an item with context_get {"uri": "<uri>"}; search with context_search.` chỉ in khi `ToolNames` chứa `context_get` hoặc `tool_load` (D14); ngược lại dòng thứ hai chỉ còn `Index of shared, workspace and personal context (summaries only).` Dòng `(+{n} more; use context_search)` giữ nguyên chữ trong mọi trường hợp (ngân sách tính như D16).
  Khối MCP dạng mục lục: không có tiêu đề `###` theo lớp; ngay dưới `## Context for MCP server "<server>"` là các dòng `- {uri} [{kind}] {title} — {summary}` rồi dòng `(+{n} more; use context_search)` nếu có bỏ.
  `Text` = khối chung (nếu có) rồi các khối MCP xếp theo tên server (thứ tự chuỗi), nối bằng một dòng trống (`"\n\n"`); không có khối nào ⇒ `""`.
- D17 **Tool cho model và MCP** (AIFunction, đăng ký trong module tri thức, plugin `context` — tên "Ngữ cảnh làm việc", tools `["context_*"]`, từ khoá `ngữ cảnh`, `kỹ năng`, `quy ước`, `luật nhà`, `context`, `skill`, `skills`, `convention`, `conventions`, `house rules`):
  `context_list(layer = "", kind = "", limit = 100)` → `{"items":[{uri,kind,title,summary,stale}],"more":bool}` (limit 1–200);
  `context_get(uri, offset = 0, length = 20000)` → `{uri,title,kind,version,content,truncated}` (length 1–100 000; cắt theo ký tự);
  `context_search(query, limit = 6)` → `{"results":[{n,uri,title,kind,score,snippet}]}`. Scope từ `ProviderScope`; `UserId` rỗng ⇒ JSON `{"error":"context needs a signed-in user"}`. Ba tool chỉ đọc (không cờ side effect).
  Cập nhật `last_used_at` (luật 1 giờ của D15) nằm **trong `ContextReader`**: `GetAsync` chạm item trả về, `SearchAsync` chạm các item trong kết quả; `ListAsync`, `PromptsAsync` không chạm. Tool, MCP `resources/read`, `prompts/get` (đi qua `GetAsync`) vì vậy tự cập nhật, không tự gọi SQL chạm riêng.
- D18 **MCP server mở rộng** (`C/Mcp/`, ngoại lệ C-10 giữ nguyên): `McpRpc.DispatchAsync` thêm tham số tuỳ chọn cuối `McpContextAccess? context = null` (`record McpContextAccess(IContextReader Reader, ContextScope Scope)`);
  `McpEndpoint.PostAsync` truyền `new McpContextAccess(reader, new ContextScope(workspace, user.RequireUser()))`. Capabilities thêm `"resources": {"listChanged": false, "subscribe": false}`, `"prompts": {"listChanged": false}`;
  `instructions` thêm câu về ngữ cảnh. Phương thức mới (không cần `Mcp-Session-Id`, không qua governance, chỉ đọc):
  `resources/list` (`params.cursor` = URI cuối trang trước; trang 100; trả `nextCursor` khi còn) → `{resources:[{uri,name: title,description: summary,mimeType:"text/markdown"}]}`;
  `resources/read` (`params.uri`) → `{contents:[{uri,mimeType:"text/markdown",text}]}`, không thấy ⇒ lỗi JSON-RPC `-32002` thông điệp `KNOWLEDGE_CONTEXT_NOT_FOUND: …`;
  `resources/templates/list` → ba mẫu `context://shared/{pack}/{path}`, `context://workspace/{pack}/{path}`, `context://personal/{pack}/{path}`;
  `prompts/list` → item loại `skill` hiển thị (tối đa 500), tên `{layer}.{pack}.{slug}` (slug từ title: chữ thường, ký tự ngoài `a-z0-9` thành `-`, gộp `-`, ≤ 64; trùng trong cùng pack thêm `-2`, `-3` theo thứ tự path), `arguments: [{name:"task", required:false}]`;
  `prompts/get` (`params.name`, `params.arguments.task`) → `{description: summary, messages:[{role:"user",content:{type:"text",text: content (+ "\n\nTask: " + task khi có)}}]}`, không thấy ⇒ `-32602`.
  `context == null` ⇒ list rỗng, read/get báo không thấy. Workspace rỗng (key không gắn, không header) ⇒ chỉ lớp shared.
- D19 **Gắn ngữ cảnh cho MCP server ngoài**: theo **tên server** trong `context_packs.mcp_server` (không theo id, vì module tri thức không đọc được `tools.mcp_servers`). Pack chung gắn `github` áp cho server tên `github` ở mọi workspace;
  pack workspace/cá nhân chỉ áp trong workspace đó. Một server có thể được nhiều pack gắn.
- D20 **Connector GĐ3 với đích context pack** (dùng lại kind `s3|git|web|push`, lịch, lease, mirror, bỏ qua không đổi):
  `knowledge.connectors.target` `sources` (mặc định, hành vi GĐ3) hoặc `context`; `context` ⇒ `context_pack_id` bắt buộc. Phạm vi connector phải khớp lớp pack: `instance` ↔ `shared`; `workspace` ↔ `workspace` (pack cùng workspace);
  `private` ↔ `personal` (pack cùng workspace, chủ pack = chủ connector). Sai ⇒ `InvalidArgumentException("KNOWLEDGE_CONTEXT_TARGET", …)`; pack không thấy ⇒ `KNOWLEDGE_CONTEXT_NOT_FOUND`. `target`, `context_pack_id` không đổi sau khi tạo (`VALIDATION_FAILED`).
  Mọi chỗ GĐ3 gọi `ConnectorDocuments` (run, mirror, purge, `UpsertDocument`, `DeleteDocument`, xoá `keep_sources`) rẽ sang `IContextWriter` khi `target = 'context'`.
- D21 **`IContextWriter.SyncAsync`** (bỏ qua theo thứ tự GĐ3, `ConnectorDocuments.cs:17-19`): path = `external_id`. (a0) `document.MediaType` không phải `text/markdown`/`text/plain` ⇒ `Unsupported`, không đọc — lọc theo **media type** mà runner/push đã chuẩn hoá từ đuôi bằng `MediaTypes.Normalize` (`ConnectorRunner.cs:105`, `UpsertDocument.cs:26`; `.png` → `image/png`); (a) có item của connector cùng `external_version` ⇒ `Unchanged`, không đọc;
  (b) đọc (`document.ReadAsync`); giải mã UTF-8 chặt (lỗi ⇒ `InvalidArgumentException("KNOWLEDGE_CONTEXT_ENCODING")`); vượt D7 ⇒ `KNOWLEDGE_CONTEXT_LIMIT`;
  (c) sha256 bằng `content_sha256` ⇒ chỉ cập nhật `external_version`, `Unchanged`; (d) path đã có item không thuộc connector này ⇒ `ConflictException("KNOWLEDGE_CONTEXT_PATH_TAKEN")` (run đếm `failed`, push trả lỗi);
  (e) chưa có ⇒ chèn (`Added`), có ⇒ cập nhật nội dung theo D8/D10 (`Updated`), `embed_status = 'queued'`. Không có trạng thái `Busy` (worker nhúng tự bỏ kết quả cũ theo D11).
  `ConnectorSourceRow` cho item context: `Id` = id item, `ExternalId` = path, `Version` = `external_version`, `DocumentSha256` = `content_sha256`, `Status` = `"ready"`, `FileId` = `Guid.Empty`, `CreatedBy` = `Guid.Empty`.
  Người ghi phiên bản (`created_by`) = `connector.created_by`. Xoá connector `keep_sources = true` ⇒ `DetachAsync` (item còn, `connector_id = NULL`); `false` ⇒ purge xoá item của connector theo lô 200.
  `UpsertDocumentResponse.source_id` mang id item khi đích là context. Số `documents` của connector đích context = số item sống có `connector_id` này.
- D22 **Xoá.** Xoá item = xoá mềm item + xoá cứng chunk + `pack.version + 1`. Xoá pack = xoá mềm pack và item, xoá cứng chunk; pack đang là đích của connector chưa xoá ⇒ `ConflictException("KNOWLEDGE_CONTEXT_PACK_IN_USE")`.
- D23 **Đánh dấu lâu không dùng.** `ContextEmbedWorker` mỗi 1 giờ (và hàm công khai `MarkStaleAsync` để kịch bản gọi): `stale = true` cho item sống có `coalesce(last_used_at, created_at) < now - stale_days` (bỏ qua khi `stale_days = 0`).
  Chỉ đánh dấu, không xoá. Dùng lại (D15, D17, MCP `resources/read`, `prompts/get`) ⇒ `stale = false`.
- D24 **Proto**: file mới `proto/copilot/v1/context.proto` (`ContextService`, 12 RPC, nguyên văn prompt W0) + `knowledge.proto` thêm `KnowledgeConnector.target = 21`, `context_pack_id = 22`, `SaveConnectorRequest.target = 13`, `context_pack_id = 14`.
  `PreviewContext` gọi `IRunContextSource` với tên tool giả `{server}__preview` cho mỗi `mcp_servers`, trả `text`, `tokens = Estimate(text)`, `attached` (xem trước có cập nhật `last_used_at`).
- D25 **Hợp đồng C# viết ở W0** (nguyên văn prompt W0): `IRunContextSource`, `RunContextRequest`, `RunContext` (Harness); `ContextLayers`, `ContextKinds`, `ContextScope`, `ContextUri`, `ContextTokens`, `ContextEntry`,
  `ContextDocument`, `ContextHit`, `ContextPrompt`, `IContextReader`, `IContextWriter` (module tri thức, thư mục `K/Context/`); stub `ContextReader`, `ContextWriter`, `ContextRunSource` + 3 dòng đăng ký (trong `KnowledgeModule.RegisterContext`, DEVIATION W0);
  stub `C/ContextGrpcService.cs` + dòng `MapGrpcService`; stub 6 file kịch bản + dòng gọi. Wave sau được sửa hợp đồng chỉ khi thật cần, ghi `DEVIATION`.
- D26 **UI Admin**: trang Tri thức thêm tab "Ngữ cảnh" (sau "Connector"): danh sách pack theo lớp (Chung / Workspace / Cá nhân) với số item, item stale, auto_inject, MCP server; form pack (lớp chọn theo quyền D4);
  bảng item (path, loại, tiêu đề, tóm tắt, token ước lượng, trạng thái nhúng, stale, cập nhật) có lọc loại/tìm; trình sửa item (nội dung, loại, tiêu đề, tóm tắt — để trống = tự động), lịch sử phiên bản (xem, "Khôi phục" = lưu lại nội dung cũ);
  thẻ "Ngân sách ngữ cảnh" (7 số D13; chỉ quản trị hệ thống sửa); thẻ "Xem trước" (câu hỏi + tên MCP server → khối văn bản + số token). Form connector thêm "Đích" (Nguồn tri thức / Context pack + chọn pack khớp phạm vi D20; khoá khi sửa); danh sách connector hiện đích.
  Màn 390 px không cuộn ngang. Chuỗi `t()` tiếng Việt + bản EN.
- D27 **Kiểm**: in-process với embedding giả bag-of-words (Lệnh chung), Postgres tạm `copilot/postgres:age`, `FakeHttpServer`/`FakeArchive` của GĐ3 cho connector Git. Lượt stack thật do phiên chính:
  server AOT, embedding **bge-m3 qua tunnel SSH** tới Ollama infra, `Knowledge__GraphMaxCalls=0`, không gọi LLM chat, không dùng GPU máy local, không dùng GPU cụm prod.
  Dữ liệu thật: kịch bản chế độ server `knowledge_context_folder_real_stack` (`--knowledge-dir <thư mục tài liệu>`) đẩy mọi `.md` vào pack workspace qua connector push đích context rồi gọi `/mcp` bằng API key.
- D28 Ghi **C-56** và cập nhật tài liệu (W5).

## Luật xử lý mơ hồ
Chọn theo *an toàn hơn > tiện hơn*, *đo được > suy diễn*, *ít bề mặt công khai > nhiều*; làm tiếp; ghi một dòng `DEVIATION` vào RUN-LOG. Không bao giờ dừng để hỏi.

## Đã biết, cố ý, KHÔNG phải bug
- Lớp chung áp cho cả instance; chưa có chia sẻ theo nhóm workspace. Ngân sách chỉ cấp instance, không ghi đè theo workspace.
- Token là ước lượng `(ký tự + 2) / 3`, không khớp tokenizer của model.
- Đổi `summary_tokens` không tóm lại item cũ cho tới khi nội dung đổi.
- Vector ngữ cảnh ở DB chính, quét chính xác (không HNSW), không chuyển store theo C-54; item ngữ cảnh không tính vào hạn mức tri thức (C-54).
- MCP `resources/*`, `prompts/*` chỉ đọc, không qua governance và không ghi vào phiên MCP; `tools/call context_*` vẫn qua governance và được ghi.
- Lượt chạy của MAF runner (C-30, `MafLoop`) không được ghép ngữ cảnh; chỉ `AgentLoop`.
- Gắn MCP theo tên: đổi tên server ở workspace thì phải sửa `mcp_server` của pack.
- Item do connector đồng bộ: sửa tay trong Admin sẽ bị ghi đè khi nguồn đổi; xoá tay thì lần đồng bộ sau thêm lại. Path đã có item nhập tay ⇒ connector đếm `failed`, không ghi đè.
- Item stale chỉ bị đánh dấu, không bị xoá; stale bị loại khỏi khối chung nhưng vẫn đọc/tìm/gắn MCP được.
- Xem trước ngữ cảnh tính là một lần dùng (cập nhật `last_used_at`).
- Xoá workspace không dọn pack của nó (như "Chưa làm" của C-55).
- Item nhúng lỗi 3 lần nằm `failed`: vẫn list/get được, không ra trong tìm theo nghĩa; lưu lại nội dung để thử lại.
- Khối ngữ cảnh nằm trong system message đầu nên `ContextSize` tính vào `System`; khối gắn MCP nằm trong kết quả `tool_load` nên tính vào `Messages` và đi qua compaction của thread.

## Ownership (file độc quyền theo wave)
| Wave | File |
|---|---|
| W0 (phiên chính) | `proto/copilot/v1/context.proto` (mới), `proto/copilot/v1/knowledge.proto`, `web/packages/client/src/gen/**`, `web/packages/client/src/index.ts`, `H/Copilot.Harness.Abstractions/{IRunContextSource,RunContextRequest,RunContext}.cs` (mới), `K/Context/{ContextLayers,ContextKinds,ContextScope,ContextUri,ContextTokens,ContextEntry,ContextDocument,ContextHit,ContextPrompt,IContextReader,IContextWriter}.cs` (mới), stub `K/Context/ContextReader.cs`, `K/Context/ContextWriter.cs`, `K/Context/Run/ContextRunSource.cs`, `K/KnowledgeModule.cs` (hàm `RegisterContext`, 3 dòng), `web/apps/admin-dashboard/src/pages/knowledge/{ConnectorFormat.ts,ConnectorForm.tsx}` (chỉ thêm `target`, `contextPackId` vào bản nháp — DEVIATION W0), stub `C/ContextGrpcService.cs`, `C/ConnectModule.cs` (1 dòng), stub `S/KnowledgeScenarios.Context.cs`, `S/KnowledgeScenarios.ContextConnector.cs`, `S/KnowledgeScenarios.ContextRun.cs`, `S/HarnessScenarios.Context.cs`, `S/RunScenarios.McpContext.cs`, `S/GrpcScenarios.Context.cs`, `S/KnowledgeScenarios.cs`, `S/HarnessScenarios.cs`, `S/RunScenarios.cs`, `S/GrpcScenarios.cs` (mỗi file 1 dòng gọi) |
| W1a kho context | `db/knowledge/202612050900_knowledge_context.sql`, `K/Context/**` trừ 11 file hợp đồng W0 và trừ `K/Context/Run/**` (gồm thân thật của `ContextReader.cs`, `ContextWriter.cs`; file mới `ContextSettingsValues.cs`, `ContextSettingsCache.cs`), `K/Sql/Knowledge/Context/**`, `K/Persistence/Context*.cs` trừ `K/Persistence/ContextRun*.cs`, `K/Plugin/ContextTools.cs`, `K/KnowledgeModule.cs` (chỉ hàm `RegisterContext`), `C/ContextGrpcService.cs`, `S/KnowledgeScenarios.Context.cs`, `S/IdentityScenarios.cs`, `S/RunsFixture.cs` |
| W1b connector đích context | `K/Connectors/**`, `K/Commands/*Connector*.cs`, `K/Commands/{UpsertDocument,DeleteDocument,DocumentUpsert}.cs`, `K/Persistence/{ConnectorRow,ConnectorSql,ClaimedConnector,ConnectorRunRow}.cs`, `K/Sql/Knowledge/*Connector*.sql`, `C/KnowledgeGrpcService.cs`, `S/KnowledgeScenarios.ContextConnector.cs` |
| W1c ghép ngữ cảnh (nguồn) | `K/Context/Run/**`, `K/Sql/Knowledge/ContextRun/**` (mới), `K/Persistence/ContextRun*.cs` (mới), `S/KnowledgeScenarios.ContextRun.cs` |
| W2 harness | `src/Hosts/Copilot.Server/Program.cs` (dòng đăng ký `AgentLoop`), `H/Copilot.Harness/AgentLoop.cs`, `H/Copilot.Harness/AgentLoop.Expert.cs`, `H/Copilot.Harness/AgentLoop.Context.cs` (mới), `H/Copilot.Harness.Abstractions/RunCheckpoint.cs`, `S/HarnessScenarios.Context.cs` |
| W3 MCP server | `C/Mcp/**`, `S/RunScenarios.McpContext.cs`, `S/GrpcScenarios.Context.cs` |
| W4 UI | `web/apps/admin-dashboard/src/pages/Knowledge.tsx`, `web/apps/admin-dashboard/src/pages/knowledge/Context*.tsx` (mới), `web/apps/admin-dashboard/src/pages/knowledge/ConnectorForm.tsx`, `web/apps/admin-dashboard/src/pages/knowledge/ConnectorList.tsx`, `web/apps/admin-dashboard/src/pages/knowledge/ConnectorFormat.ts`, `web/packages/ui/src/locales/en.ts` |
| W5 tài liệu | `cookbook/00-tong-quan/03-quyet-dinh.md`, `cookbook/20-kien-truc/09-tri-thuc.md`, `cookbook/20-kien-truc/12-tri-thuc-mo-rong.md`, `cookbook/20-kien-truc/10-connector-tai-khoan.md`, `cookbook/20-kien-truc/05-giao-thuc.md`, `cookbook/30-ui/01-admin-dashboard.md`, `cookbook/30-ui/03-huong-dan-chat.md`, `cookbook/30-ui/03-huong-dan-chat.en.md`, `cookbook/60-van-hanh/01-infra-va-node.md`, `cookbook/README.md` |

**Phụ thuộc và song song**

| Wave | Cần | Chạy song song với |
|---|---|---|
| W0 | — | (một mình, phiên chính) — **đã xong** (RUN-LOG) |
| W1a, W1b, W1c, W2, W3, W4, W5 | W0 có trên cây làm việc | Tất cả với nhau, **cùng cây làm việc** (Ownership không chung file, như GĐ3); W1c chờ file `ContextSettingsCache.cs` của W1a bước 0 trước khi build |
| Lượt stack (phiên chính) | W1a + W1b + W1c + W2 + W3 + W4 đã gộp | — |

Kịch bản chỉ PASS sau khi gộp: `knowledge_context_connector_*` (W1b) cần migration + writer của W1a; `knowledge_context_run_*` (W1c) cần migration W1a, riêng `knowledge_context_run_agent_loop_injection` cần thêm W2;
`mcp_context_*` (W3) cần W1a (đọc + tool trong fixture); `knowledge_context_folder_real_stack` (W3) cần W1a + W1b. Agent của wave **không** phải chờ kịch bản của wave khác: build + gates PASS là xong phần mã. Vì chung cây, lỗi build do file của wave khác đang dở thì chờ 1–2 phút rồi build lại, không sửa file ngoài Ownership.
Không wave nào tạo/xoá project ⇒ không sửa `*.slnx` (dòng kiểm ở lượt stack). Mọi dòng `(stack)` do phiên chính gom chạy **một lượt** sau khi gộp; agent muốn tự chạy sớm thì dùng cổng riêng của wave ở Lệnh chung.

## Luật chung (mọi wave)
Đọc `CLAUDE.md`; chỗ nào CLAUDE.md khác plan này thì **plan thắng** — riêng build: CLAUDE.md ghi `nice -n 19 … -m:1`, plan dùng lệnh build **không** `nice`, **không** `-m:1` (luật máy của người dùng 2026-11-30). AOT 100%: không reflection, không EF Core, không MVC; JSON jsonb qua `KnowledgeJson` source-gen. Proto là hợp đồng (C-10); `/mcp` là JSON-RPC theo chuẩn MCP (ngoại lệ C-37).
SQL chỉ trong `.sql` có header `-- copilot:query <Name> :<one|many|exec|scalar|copy>`, gọi qua `[SqlQuery("…")]`; bảng có `workspace_id` phải lọc, hoặc `-- copilot:no-workspace <lý do>`. Migration chỉ thêm, không DROP, không sửa file cũ.
Mã tiếng Anh, **không comment** trong `.cs/.ts/.tsx` (CodeGate CPCODE001, `strip-comments.mjs --assert`); mỗi type một file (CPCODE002); hàm ≤ 40 dòng (CPCODE004); `IClock` thay `DateTime.UtcNow`.
Command/Query phải có `[Access(…)]` hoặc `[RequiresPermission(…)]` (CPCQRS001). Tài liệu tiếng Việt; không tên công ty, IP, domain, tên cụm thật, bí mật trong mã/tài liệu/log. Chuỗi UI mới viết tiếng Việt trong `t()` và có bản EN.
Build đa luồng (luật máy 2026-11-30: không `-m:1`, không `nice`). Mọi wave làm trên cây làm việc chung (nhánh `feat/knowledge-phase4`); **không commit, không push, không stash, không reset, không đổi nhánh** — phiên chính commit một lần cuối khi người dùng duyệt. Chỉ sửa file của wave; cần file ngoài Ownership thì ghi `DEVIATION`.
Container/tiến trình tạm do mình tạo phải dọn khi xong (`docker rm -f`, `kill`). Trích quyết định theo số `D…` của plan này. Ghi RUN-LOG: một dòng kết quả + mỗi `DEVIATION` một dòng.

**Lệnh chung** (`SCR` là thư mục tạm ngoài repo; `PGPORT`/`EMBPORT` theo wave: lượt stack 55432/18091, W1a 55461/18161, W1b 55462/18162, W1c 55463/18163, W2 55464/18164, W3 55465/18165, W4 không cần; ảnh `copilot/postgres:age` đã có sẵn trên máy, không build):
```bash
cd "$(git rev-parse --show-toplevel)"
export PGPORT=<cổng PG của wave> EMBPORT=<cổng embed của wave>
export PROMPTS=../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts
export SCR=/private/tmp/copilot-gd4-$PGPORT && mkdir -p "$SCR/fake"
docker run -d --name cp-gd4-pg-$PGPORT -e POSTGRES_USER=copilot -e POSTGRES_PASSWORD=copilot-dev -e POSTGRES_DB=copilot -p $PGPORT:5432 copilot/postgres:age postgres -c session_preload_libraries=age
until docker exec cp-gd4-pg-$PGPORT pg_isready -U copilot -d copilot >/dev/null 2>&1; do sleep 1; done
cat > "$SCR/fake/embed.py" <<'PY'
import json, hashlib, math, re, sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
def vec(text):
    v = [0.0] * 1024
    for t in re.findall(r"\w+", text.lower()):
        v[int(hashlib.sha256(t.encode()).hexdigest(), 16) % 1024] += 1.0
    n = math.sqrt(sum(x * x for x in v)) or 1.0
    return [x / n for x in v]
class H(BaseHTTPRequestHandler):
    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        inputs = body["input"] if isinstance(body["input"], list) else [body["input"]]
        out = json.dumps({"data": [{"index": i, "embedding": vec(s)} for i, s in enumerate(inputs)]}).encode()
        self.send_response(200); self.send_header("Content-Type", "application/json"); self.send_header("Content-Length", str(len(out))); self.end_headers(); self.wfile.write(out)
    def log_message(self, *a): pass
ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), H).serve_forever()
PY
python3 -I "$SCR/fake/embed.py" $EMBPORT > "$SCR/embed.log" 2>&1 & echo $! > "$SCR/embed.pid"
export Knowledge__EmbeddingEndpoint=http://127.0.0.1:$EMBPORT
export PG="Host=127.0.0.1;Port=$PGPORT;Username=copilot;Password=copilot-dev;Database=postgres"
# Dọn
docker rm -f cp-gd4-pg-$PGPORT; kill "$(cat "$SCR/embed.pid")"
```
Scenarios với DB (mỗi lần chạy tự tạo một database tạm `CREATE DATABASE …` trên `$PG` rồi áp mọi migration, `S/ScratchDatabase.cs:23-26`): `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll "$PROMPTS" --pg "$PG" | grep -E '^FAIL|passed'`.

**Mốc trước wave** (bắt buộc khi checklist so "FAIL mới"; chạy **trước** khi sửa file nào, ngay sau khi dựng DB + embedding):
`dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly && dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll "$PROMPTS" --pg "$PG" | grep -E '^FAIL' | sed 's/ — .*//' | sort > "$SCR/baseline-fail.txt"`;
so sau khi làm: `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll "$PROMPTS" --pg "$PG" | grep -E '^FAIL' | sed 's/ — .*//' | sort | comm -13 "$SCR/baseline-fail.txt" -` → rỗng (FAIL mới) — trừ các kịch bản của chính wave đã ghi "PASS sau khi gộp".
Kịch bản cần key gắn workspace: `await using var sc = f.Get<IServiceScopeFactory>().CreateAsyncScope(); sc.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(user, isInstanceAdmin, keyWorkspaceId);` (`src/Modules/Copilot.Modules.Identity/Access/CurrentUser.cs:17`); quản trị hệ thống không key: `f.As(user, body, instanceAdmin: true)` (`S/RunsFixture.cs:88`).

## Wave 0 — hợp đồng, làm cho repo kiểm được (phiên chính)
### Prompt (phiên chính tự làm)
1. Nhánh (D1): kiểm `git branch --show-current` → `feat/knowledge-phase4` (tạo từ `main`); ghi `DEVIATION` "PR 25 đã merge ⇒ nhánh và PR mới" vào RUN-LOG.
2. Tạo `proto/copilot/v1/context.proto` nguyên văn:
```proto
syntax = "proto3";

package copilot.v1;

import "google/protobuf/timestamp.proto";

option csharp_namespace = "Copilot.Contracts.V1";

// Working context (C-56): shared, workspace and personal context packs of Markdown items (skills, agents, hooks, rules),
// summarized without an LLM, embedded for semantic search, served over MCP and injected into agent runs within token budgets.
service ContextService {
  // Packs the caller can read: shared ones, and with workspace_id the workspace's and the caller's personal packs there.
  rpc ListContextPacks(ListContextPacksRequest) returns (ListContextPacksResponse);
  rpc SaveContextPack(SaveContextPackRequest) returns (SaveContextPackResponse);
  rpc DeleteContextPack(DeleteContextPackRequest) returns (DeleteContextPackResponse);
  rpc ListContextItems(ListContextItemsRequest) returns (ListContextItemsResponse);
  // version 0: current content; otherwise one of the kept versions.
  rpc GetContextItem(GetContextItemRequest) returns (GetContextItemResponse);
  rpc SaveContextItem(SaveContextItemRequest) returns (SaveContextItemResponse);
  rpc DeleteContextItem(DeleteContextItemRequest) returns (DeleteContextItemResponse);
  rpc ListContextItemVersions(ListContextItemVersionsRequest) returns (ListContextItemVersionsResponse);
  rpc SearchContext(SearchContextRequest) returns (SearchContextResponse);
  rpc GetContextSettings(GetContextSettingsRequest) returns (GetContextSettingsResponse);
  // Instance admin: token budgets per layer, summary length, stale days, kept versions.
  rpc SetContextSettings(SetContextSettingsRequest) returns (SetContextSettingsResponse);
  // The context block a run would receive for a question and the MCP servers whose tools it loads.
  rpc PreviewContext(PreviewContextRequest) returns (PreviewContextResponse);
}

message ContextPack {
  string id = 1;
  // shared | workspace | personal
  string layer = 2;
  string workspace_id = 3;
  string owner_user_id = 4;
  // Slug used in context:// URIs.
  string name = 5;
  string title = 6;
  string description = 7;
  // Inject the pack's index into every run that can read it.
  bool auto_inject = 8;
  // MCP server name (its tools are <server>__<tool>); empty: not attached.
  string mcp_server = 9;
  int32 version = 10;
  int32 items = 11;
  int32 stale_items = 12;
  bool editable = 13;
  // Connectors writing into this pack.
  int32 connectors = 14;
  google.protobuf.Timestamp created_at = 15;
  google.protobuf.Timestamp updated_at = 16;
}
message ContextItem {
  string id = 1;
  string pack_id = 2;
  string uri = 3;
  string path = 4;
  // skill | agent | hook | style | tool | rule | doc
  string kind = 5;
  string title = 6;
  string summary = 7;
  bool summary_manual = 8;
  // Estimated tokens of the index line.
  int32 summary_tokens = 9;
  // Only in GetContextItem.
  string content = 10;
  string content_sha256 = 11;
  int32 version = 12;
  // queued | processing | ready | failed
  string embed_status = 13;
  string embed_error = 14;
  bool stale = 15;
  google.protobuf.Timestamp last_used_at = 16;
  // Set when a connector owns the item.
  string connector_id = 17;
  google.protobuf.Timestamp created_at = 18;
  google.protobuf.Timestamp updated_at = 19;
}
message ContextItemVersion {
  int32 version = 1;
  string content_sha256 = 2;
  string created_by = 3;
  google.protobuf.Timestamp created_at = 4;
}
message ContextSettings {
  int32 shared_tokens = 1;
  int32 workspace_tokens = 2;
  int32 personal_tokens = 3;
  int32 mcp_tokens = 4;
  int32 summary_tokens = 5;
  int32 stale_days = 6;
  int32 keep_versions = 7;
}
message ListContextPacksRequest {
  string workspace_id = 1;
}
message ListContextPacksResponse {
  repeated ContextPack packs = 1;
}
message SaveContextPackRequest {
  // Empty: create.
  string id = 1;
  string layer = 2;
  string workspace_id = 3;
  string name = 4;
  string title = 5;
  string description = 6;
  bool auto_inject = 7;
  string mcp_server = 8;
}
message SaveContextPackResponse {
  ContextPack pack = 1;
}
message DeleteContextPackRequest {
  string id = 1;
}
message DeleteContextPackResponse {}
message ListContextItemsRequest {
  string pack_id = 1;
  string kind = 2;
  // Matches path or title.
  string query = 3;
  // Path of the last item of the previous page.
  string after = 4;
  // Default 100, at most 200.
  int32 limit = 5;
}
message ListContextItemsResponse {
  repeated ContextItem items = 1;
  string next = 2;
}
message GetContextItemRequest {
  string id = 1;
  int32 version = 2;
}
message GetContextItemResponse {
  ContextItem item = 1;
}
message SaveContextItemRequest {
  // Empty: create.
  string id = 1;
  string pack_id = 2;
  string path = 3;
  // Empty: derived from the path and front matter.
  string kind = 4;
  string title = 5;
  // Empty: generated from the front matter description or the first paragraph.
  string summary = 6;
  string content = 7;
}
message SaveContextItemResponse {
  ContextItem item = 1;
}
message DeleteContextItemRequest {
  string id = 1;
}
message DeleteContextItemResponse {}
message ListContextItemVersionsRequest {
  string id = 1;
}
message ListContextItemVersionsResponse {
  repeated ContextItemVersion versions = 1;
}
message SearchContextRequest {
  string workspace_id = 1;
  string query = 2;
  // Default 6, at most 20.
  int32 limit = 3;
}
message ContextHit {
  ContextItem item = 1;
  double score = 2;
  string snippet = 3;
}
message SearchContextResponse {
  repeated ContextHit hits = 1;
}
message GetContextSettingsRequest {}
message GetContextSettingsResponse {
  ContextSettings settings = 1;
}
message SetContextSettingsRequest {
  ContextSettings settings = 1;
}
message SetContextSettingsResponse {
  ContextSettings settings = 1;
}
message PreviewContextRequest {
  string workspace_id = 1;
  string question = 2;
  repeated string mcp_servers = 3;
}
message PreviewContextResponse {
  string text = 1;
  int32 tokens = 2;
  repeated string attached = 3;
}
```
3. `proto/copilot/v1/knowledge.proto`: cuối `message KnowledgeConnector` thêm `// sources | context` + `string target = 21;` và `// Context pack written when target is context.` + `string context_pack_id = 22;`;
   cuối `message SaveConnectorRequest` thêm `string target = 13;` và `string context_pack_id = 14;`; comment của `UpsertDocumentResponse.source_id` thêm `(context item id when the connector targets a context pack)`.
4. `(cd proto && buf lint)`; `(cd web && npm run gen)`; `web/packages/client/src/index.ts`: `import { ContextService } from "./gen/copilot/v1/context_pb";`, `context: createClient(ContextService, transport),` trong `api`, `export * from "./gen/copilot/v1/context_pb";`.
5. Harness (`namespace Copilot.Harness`), mỗi type một file trong `H/Copilot.Harness.Abstractions/`:
```csharp
public interface IRunContextSource
{
    ValueTask<RunContext> GetAsync(RunContextRequest request, CancellationToken cancellationToken);
}

public sealed record RunContextRequest(ProviderScope Scope, string Question, IReadOnlyList<string> ToolNames, IReadOnlyCollection<string> Attached);

public sealed record RunContext(string Text, IReadOnlyList<string> Attached, IReadOnlyList<string> ToolPatterns)
{
    public const string General = "general";

    public static readonly RunContext Empty = new("", [], []);

    public static string Mcp(string server) => "mcp:" + server;
}
```
6. Module tri thức (`namespace Copilot.Modules.Knowledge.Context`), mỗi type một file trong `K/Context/`:
```csharp
public static class ContextLayers
{
    public const string Shared = "shared", Workspace = "workspace", Personal = "personal";
    public static readonly string[] All = [Shared, Workspace, Personal];
}

public static class ContextKinds
{
    public const string Skill = "skill", Agent = "agent", Hook = "hook", Style = "style", Tool = "tool", Rule = "rule", Doc = "doc";
    public static readonly string[] All = [Skill, Agent, Hook, Style, Tool, Rule, Doc];
}

public sealed record ContextScope(Guid? WorkspaceId, Guid UserId);

public static partial class ContextUri
{
    public const string Scheme = "context://";
    public static string Format(string layer, string pack, string path) => $"{Scheme}{layer}/{pack}/{path}";
    public static bool TryParse(string uri, out string layer, out string pack, out string path) { /* D6: layer ∈ ContextLayers.All, IsPackName(pack), IsPath(path) */ }
    public static bool IsPackName(string name) => PackName().IsMatch(name);
    public static bool IsPath(string path) { /* D7 */ }
    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}$")] private static partial Regex PackName();
}

public static class ContextTokens
{
    public static int Estimate(string text) => (text.Length + 2) / 3;
}

public sealed record ContextEntry(Guid Id, string Uri, string Layer, string Pack, string Path, string Kind, string Title, string Summary, int Version, bool Stale);
public sealed record ContextDocument(ContextEntry Entry, string Content);
public sealed record ContextHit(ContextEntry Entry, double Score, string Snippet);
public sealed record ContextPrompt(string Name, string Title, string Description, string Uri);

public interface IContextReader
{
    Task<IReadOnlyList<ContextEntry>> ListAsync(ContextScope scope, string? layer, string? kind, string? after, int limit, CancellationToken ct);
    Task<ContextDocument?> GetAsync(ContextScope scope, string uri, CancellationToken ct);
    Task<IReadOnlyList<ContextHit>> SearchAsync(ContextScope scope, string query, int limit, CancellationToken ct);
    Task<IReadOnlyList<ContextPrompt>> PromptsAsync(ContextScope scope, CancellationToken ct);
}

public interface IContextWriter
{
    Task RequireTargetAsync(Guid packId, Guid workspaceId, string connectorScope, Guid? ownerUserId, CancellationToken ct);
    Task<IReadOnlyList<ConnectorSourceRow>> ConnectorItemsAsync(Guid packId, Guid connectorId, int limit, CancellationToken ct);
    Task<DocumentSync> SyncAsync(Guid packId, Guid connectorId, Guid actorId, ConnectorDocument document, ConnectorSourceRow? existing, CancellationToken ct);
    Task<bool> DeleteAsync(Guid packId, Guid connectorId, Guid itemId, CancellationToken ct);
    Task<int> DetachAsync(Guid packId, Guid connectorId, CancellationToken ct);
}
```
   Viết thân thật cho `ContextUri.TryParse`/`IsPath` theo D6, D7 (không comment trong mã; khối `/* */` trên chỉ là chú thích của plan). Stub `ContextReader : IContextReader`, `ContextWriter : IContextWriter` (mọi hàm `throw new NotSupportedException("C-56 W1a")`),
   `K/Context/Run/ContextRunSource : IRunContextSource` (trả `ValueTask.FromResult(RunContext.Empty)`). `K/KnowledgeModule.cs` thêm sau dòng đăng ký `WebConnectorSource`:
   `services.AddSingleton<IContextReader, ContextReader>();`, `services.AddSingleton<IContextWriter, ContextWriter>();`, `services.AddSingleton<IRunContextSource, ContextRunSource>();`.
7. `C/ContextGrpcService.cs`: `public sealed class ContextGrpcService(IMediator mediator) : V1.ContextService.ContextServiceBase` (chưa override; nếu analyzer báo tham số không dùng thì bỏ tham số); `C/ConnectModule.cs` thêm `app.MapGrpcService<ContextGrpcService>();` sau dòng Knowledge.
8. Kịch bản stub (mỗi file `public static partial class …`):
   `S/KnowledgeScenarios.Context.cs` → `private static IEnumerable<Scenario> ContextScenarios(RunsFixture f) { yield break; }`; `S/KnowledgeScenarios.ContextConnector.cs` → `ContextConnectorScenarios(RunsFixture f)`; `S/KnowledgeScenarios.ContextRun.cs` → `ContextRunScenarios(RunsFixture f)`;
   ba dòng `foreach (var s in …(f)) yield return s;` cuối `KnowledgeScenarios.All`. `S/HarnessScenarios.Context.cs` → `private static IEnumerable<Scenario> ContextScenarios() { yield break; }` + `foreach (var s in ContextScenarios()) yield return s;` trước dòng `template_subset` của `HarnessScenarios.All`.
   `S/RunScenarios.McpContext.cs` → `private static IEnumerable<Scenario> McpContextScenarios(RunsFixture f) { yield break; }` + dòng `foreach` sau `mcp_hooks_store_app_conversation` trong `RunScenarios.All`.
   `S/GrpcScenarios.Context.cs` → `private static Task<string?> KnowledgeContextFolder(GrpcChannel channel, IdentityService.IdentityServiceClient identity, Metadata auth, string folder, string url, string apiKey) => Task.FromResult<string?>("not implemented (C-56 W3)");`
   + dòng `if (knowledgeDir is not null) yield return new("knowledge_context_folder_real_stack", () => KnowledgeContextFolder(channel, client, auth, knowledgeDir, url, apiKey));` cuối `GrpcScenarios.All`.
9. (Đã xong, không commit riêng — phiên chính commit một lần cuối.)
### Checklist
- `git rev-parse --abbrev-ref HEAD` → `feat/knowledge-phase4`; `git merge-base --is-ancestor origin/main HEAD && echo PASS` → `PASS`
- `(cd proto && buf lint)` → exit 0
- `(cd web && npm run gen && ls packages/client/src/gen/copilot/v1/context_pb.ts)` → in đường dẫn file
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `ls src/Modules/Copilot.Modules.Knowledge/Context/*.cs | wc -l` → `13`; `ls src/Harness/Copilot.Harness.Abstractions/{IRunContextSource,RunContextRequest,RunContext}.cs | wc -l` → `3`
- `(cd web && node scripts/strip-comments.mjs --assert && npx tsc --noEmit -p apps/admin-dashboard)` → exit 0

## Wave 1a — kho context: migration, CRUD, tóm tắt, nhúng, đọc, tool, gRPC
### Prompt sub-agent (dev:dev)
Thực hiện D2–D13, D17, D21–D23 (phần writer), D24 (gRPC trừ connector). Không sửa 11 file hợp đồng W0, `K/Context/Run/**`, `K/Connectors/**` (W1b, W1c làm song song trên cùng cây). W0 đã xong với DEVIATION (RUN-LOG): đăng ký DI chỉ thêm vào `KnowledgeModule.RegisterContext` (không vào `Register`, đã đúng 40 dòng); `C/ContextGrpcService.cs` chưa có tham số — thêm lại `IMediator mediator` khi override RPC; proto `V1.ContextHit` trùng tên C# `Copilot.Modules.Knowledge.Context.ContextHit` ⇒ trong `ContextGrpcService` luôn viết `V1.` cho kiểu proto. Bước:
0. **Làm đầu tiên** (W1c chờ hai file này): `K/Context/ContextSettingsValues.cs` = `public sealed record ContextSettingsValues(int SharedTokens, int WorkspaceTokens, int PersonalTokens, int McpTokens, int SummaryTokens, int StaleDays, int KeepVersions) { public static readonly ContextSettingsValues Default = new(1200, 1200, 600, 1500, 300, 90, 5); }`;
   `K/Context/ContextSettingsCache.cs` = `public sealed class ContextSettingsCache(IServiceScopeFactory scopes, IClock clock)` với đúng hai thành viên công khai `public ValueTask<ContextSettingsValues> GetAsync(CancellationToken ct)` (đọc `ContextGetSettings`, giữ 60 s theo `clock`) và `public void Invalidate()`; đăng ký `services.AddSingleton<ContextSettingsCache>();` trong `RegisterContext`. Build cho tới khi qua rồi mới sang bước 1.
1. Migration `db/knowledge/202612050900_knowledge_context.sql` (dòng đầu là comment `--` tiếng Anh mô tả C-56):
```sql
CREATE TABLE knowledge.context_packs (
    id            uuid        PRIMARY KEY,
    layer         text        NOT NULL CHECK (layer IN ('shared', 'workspace', 'personal')),
    workspace_id  uuid        REFERENCES iam.workspaces (id),
    owner_user_id uuid        REFERENCES iam.users (id),
    name          text        NOT NULL,
    title         text        NOT NULL DEFAULT '',
    description   text        NOT NULL DEFAULT '',
    auto_inject   boolean     NOT NULL DEFAULT false,
    mcp_server    text        NOT NULL DEFAULT '',
    version       integer     NOT NULL DEFAULT 1,
    created_by    uuid        NOT NULL REFERENCES iam.users (id),
    created_at    timestamptz NOT NULL,
    updated_at    timestamptz NOT NULL,
    deleted_at    timestamptz,
    CHECK ((layer = 'shared') = (workspace_id IS NULL)),
    CHECK ((layer = 'personal') = (owner_user_id IS NOT NULL))
);
CREATE UNIQUE INDEX context_packs_name ON knowledge.context_packs (layer, coalesce(workspace_id, '00000000-0000-0000-0000-000000000000'::uuid),
    coalesce(owner_user_id, '00000000-0000-0000-0000-000000000000'::uuid), name) WHERE deleted_at IS NULL;
CREATE INDEX context_packs_workspace ON knowledge.context_packs (workspace_id) WHERE deleted_at IS NULL;
CREATE INDEX context_packs_mcp ON knowledge.context_packs (mcp_server) WHERE deleted_at IS NULL AND mcp_server <> '';

ALTER TABLE knowledge.connectors ADD COLUMN target text NOT NULL DEFAULT 'sources' CHECK (target IN ('sources', 'context')),
    ADD COLUMN context_pack_id uuid REFERENCES knowledge.context_packs (id);
ALTER TABLE knowledge.connectors ADD CONSTRAINT connectors_target_pack CHECK ((target = 'context') = (context_pack_id IS NOT NULL));

CREATE TABLE knowledge.context_items (
    id                    uuid        PRIMARY KEY,
    pack_id               uuid        NOT NULL REFERENCES knowledge.context_packs (id),
    path                  text        NOT NULL,
    kind                  text        NOT NULL CHECK (kind IN ('skill', 'agent', 'hook', 'style', 'tool', 'rule', 'doc')),
    kind_manual           boolean     NOT NULL DEFAULT false,
    title                 text        NOT NULL,
    summary               text        NOT NULL,
    summary_manual        boolean     NOT NULL DEFAULT false,
    summary_source_sha256 text        NOT NULL DEFAULT '',
    content               text        NOT NULL,
    content_sha256        text        NOT NULL,
    version               integer     NOT NULL DEFAULT 1,
    external_version      text        NOT NULL DEFAULT '',
    connector_id          uuid        REFERENCES knowledge.connectors (id),
    embed_status          text        NOT NULL DEFAULT 'queued' CHECK (embed_status IN ('queued', 'processing', 'ready', 'failed')),
    embed_error           text        NOT NULL DEFAULT '',
    embed_attempts        integer     NOT NULL DEFAULT 0,
    locked_at             timestamptz,
    last_used_at          timestamptz,
    stale                 boolean     NOT NULL DEFAULT false,
    created_at            timestamptz NOT NULL,
    updated_at            timestamptz NOT NULL,
    deleted_at            timestamptz
);
CREATE UNIQUE INDEX context_items_path ON knowledge.context_items (pack_id, path) WHERE deleted_at IS NULL;
CREATE INDEX context_items_connector ON knowledge.context_items (connector_id) WHERE deleted_at IS NULL AND connector_id IS NOT NULL;
CREATE INDEX context_items_embed ON knowledge.context_items (updated_at) WHERE deleted_at IS NULL AND embed_status <> 'ready';

CREATE TABLE knowledge.context_item_versions (
    item_id        uuid        NOT NULL REFERENCES knowledge.context_items (id),
    version        integer     NOT NULL,
    kind           text        NOT NULL,
    title          text        NOT NULL,
    summary        text        NOT NULL,
    content        text        NOT NULL,
    content_sha256 text        NOT NULL,
    created_by     uuid        NOT NULL REFERENCES iam.users (id),
    created_at     timestamptz NOT NULL,
    PRIMARY KEY (item_id, version)
);

CREATE TABLE knowledge.context_chunks (
    item_id   uuid           NOT NULL REFERENCES knowledge.context_items (id),
    ordinal   integer        NOT NULL,
    text      text           NOT NULL,
    text_hash text           NOT NULL,
    embedding halfvec(1024)  NOT NULL,
    PRIMARY KEY (item_id, ordinal)
);

CREATE TABLE knowledge.context_settings (
    id               integer PRIMARY KEY CHECK (id = 1),
    shared_tokens    integer NOT NULL,
    workspace_tokens integer NOT NULL,
    personal_tokens  integer NOT NULL,
    mcp_tokens       integer NOT NULL,
    summary_tokens   integer NOT NULL,
    stale_days       integer NOT NULL,
    keep_versions    integer NOT NULL
);
INSERT INTO knowledge.context_settings VALUES (1, 1200, 1200, 600, 1500, 300, 90, 5);
```
   `S/IdentityScenarios.cs:18` đổi `38` → `39`.
2. SQL trong `K/Sql/Knowledge/Context/` (`[SqlQuery("Knowledge/Context/<Name>.sql")]`, lớp `K/Persistence/ContextSql.cs` + row record `K/Persistence/Context*Row.cs`), tên đều bắt đầu `Context`:
   pack: `ContextInsertPack`, `ContextUpdatePack`, `ContextGetPack`, `ContextListPacks` (D5, kèm đếm item/stale/connector), `ContextPackNameTaken`, `ContextCountPacks`, `ContextDeletePack` (+ xoá mềm item, xoá chunk), `ContextPackInUse` (connector sống có `context_pack_id`), `ContextBumpPack`;
   item: `ContextInsertItem`, `ContextUpdateItem`, `ContextGetItem`, `ContextItemByPath`, `ContextListItems` (lọc kind/query, keyset `path > @after`), `ContextCountItems`, `ContextDeleteItem`, `ContextSetExternalVersion`;
   phiên bản: `ContextInsertVersion`, `ContextTrimVersions` (giữ `@keep` mới nhất), `ContextListVersions`, `ContextGetVersion`;
   đọc theo scope (D5): `ContextVisibleEntries` (keyset URI, lọc layer/kind), `ContextEntryByUri`, `ContextSearchChunks` (D11), `ContextSkillEntries`;
   nhúng: `ContextClaimEmbed`, `ContextExistingChunks`, `ContextDeleteChunks`, `ContextInsertChunks` (unnest mảng như `InsertChunks.sql`), `ContextFinishEmbed` (`WHERE id = @id AND version = @version`), `ContextFailEmbed` (đặt `embed_status = 'failed'`, `embed_error`, `embed_attempts + 1`, **`updated_at = @now`** để vòng thử lại sau 5 phút của D11 tính từ lần lỗi, `locked_at = NULL`);
   dọn/dùng: `ContextMarkStale`, `ContextTouchItems` (D15, `id = ANY(@ids)` + điều kiện 1 giờ); cấu hình: `ContextGetSettings`, `ContextSetSettings`;
   connector (cho writer): `ContextConnectorItems`, `ContextDetachConnector`, `ContextDeleteConnectorItem`. SQL chạm bảng có `workspace_id` (packs) phải chứa `workspace_id`, SQL chỉ theo id/pack ghi dòng no-workspace của D5.
3. `K/Context/`: `ContextAccess` (D4: `RequireReadAsync`, `RequireWriteAsync` theo pack row), `ContextSummary` + `ContextFrontMatter` (D8, D9), `ContextRules` (D7), `ContextItems` (lưu item: tính hash, tóm tắt, phiên bản, bump pack, `embed_status = 'queued'` khi đổi nội dung — dùng chung cho lệnh gRPC và writer),
   `ContextReader` (thân thật của stub W0, D5/D6/D11/D18 prompts slug), `ContextWriter` (thân thật, D20/D21), `ContextEmbedder` (`public Task<bool> EmbedNextAsync(CancellationToken ct)` nhúng một item, trả `false` khi hết việc; `public Task<int> MarkStaleAsync(CancellationToken ct)`),
   `ContextEmbedWorker` (hosted, D11, D23); cấu hình đọc qua `ContextSettingsCache` (bước 0), `SetContextSettingsCommand` ghi rồi gọi `cache.Invalidate()`. Đăng ký trong `KnowledgeModule.RegisterContext`: `ContextItems`, `ContextEmbedder`, `AddHostedService<ContextEmbedWorker>`,
   `services.AddSingleton(ContextTools.Plugin)`, ba `services.AddSingleton<AITool>(sp => ContextTools.List/Get/Search(sp.GetRequiredService<IContextReader>()))`.
4. Command/query (thư mục `K/Context/Commands/`, mỗi type một file, kiểm D4 trong handler): `ListContextPacksQuery`, `SaveContextPackCommand`, `DeleteContextPackCommand`, `ListContextItemsQuery`, `GetContextItemQuery`, `SaveContextItemCommand`, `DeleteContextItemCommand`,
   `ListContextItemVersionsQuery`, `SearchContextQuery`, `GetContextSettingsQuery`, `SetContextSettingsCommand` (ghi xong gọi `ContextSettingsCache.Invalidate()`), `PreviewContextQuery` (gọi `IRunContextSource` theo D24). `C/ContextGrpcService.cs` map 12 RPC (`ProtoIds.Parse/ParseOptional`, kiểu `V1.*`).
5. `K/Plugin/ContextTools.cs` theo D17 (mẫu `K/Plugin/KnowledgeTools.cs`).
6. `S/RunsFixture.cs`: catalog của fixture gồm thêm ba tool `context_*` từ DI — thay `services.AddSingleton(new ToolCatalog(SampleTools.All()));` bằng
   `services.AddSingleton(sp => new ToolCatalog([.. SampleTools.All(), .. sp.GetServices<AITool>().Where(t => t.Name.StartsWith("context_", StringComparison.Ordinal))]));` (sửa cho đúng kiểu nếu `SampleTools.All()` khác `IEnumerable<AITool>`).
7. `S/KnowledgeScenarios.Context.cs` (thay stub; embedding giả qua biến môi trường; gọi `ContextEmbedder.EmbedNextAsync` tới `false` thay cho worker):
   `knowledge_context_pack_permissions` (thành viên không `knowledge.manage` tạo pack workspace ⇒ `IAM_PERMISSION_DENIED`; người thường tạo pack shared ⇒ `IAM_PERMISSION_DENIED`; quản trị hệ thống dùng key gắn workspace tạo shared ⇒ `IAM_PERMISSION_DENIED`;
   pack cá nhân của người khác không có trong `ListContextPacks` và `GetContextItem` ⇒ `KNOWLEDGE_CONTEXT_NOT_FOUND`),
   `knowledge_context_summary_from_frontmatter` (frontmatter `description` ⇒ summary đúng nguyên văn; không frontmatter ⇒ đoạn đầu, độ dài ≤ `summary_tokens × 3 + 1`; title từ `name`/`# `/thư mục `SKILL.md`; kind: `a/skills/x/SKILL.md` skill, `a/agents/y.md` agent, `hooks/z/README.md` hook, `CLAUDE.md` rule, `README.md` doc;
   lưu lại y nguyên ⇒ `version` giữ nguyên; đổi nội dung ⇒ `version + 1`, `embed_status = queued`),
   `knowledge_context_versions_keep_k` (`keep_versions = 3`, lưu 5 bản ⇒ `ListContextItemVersions` trả đúng 3 bản, theo thứ tự version giảm dần: 5, 4, 3; `GetContextItem(version 1)` ⇒ `KNOWLEDGE_CONTEXT_NOT_FOUND`; `version 4` ⇒ nội dung bản 4),
   `knowledge_context_embed_and_search` (3 item ở pack workspace W1 + 1 item cá nhân của X + 1 item shared; tìm bằng từ của item B ⇒ hạng 1 là B; Y không thấy item cá nhân của X; scope W2 không thấy item của W1; shared thấy ở mọi scope; chunk dùng lại khi lưu lại cùng nội dung + đổi tiêu đề nhập tay),
   `knowledge_context_reader_uri_and_prompts` (`ListAsync` trả URI `context://workspace/<pack>/<path>` theo thứ tự chuỗi, phân trang bằng `after`; `GetAsync` trả nội dung; URI của workspace khác ⇒ `null`; `PromptsAsync` chỉ item `skill`, tên `{layer}.{pack}.{slug}`, slug trùng ⇒ `-2`),
   `knowledge_context_tools` (gọi `context_list/get/search` qua `ToolInvoker.InvokeAsync` với `ProviderScope(ws, user)` ⇒ JSON đúng D17; `UserId` rỗng ⇒ `context needs a signed-in user`; `context_get` `length = 10` ⇒ `truncated = true`),
   `knowledge_context_stale_and_touch` (`stale_days = 1`; đặt `last_used_at` lùi 2 ngày bằng SQL trong kịch bản; `MarkStaleAsync` ⇒ `stale = true`; `context_get` ⇒ `stale = false`),
   `knowledge_context_limits` (nội dung 262 145 byte ⇒ `KNOWLEDGE_CONTEXT_LIMIT`; path `../x`, `/x`, `a\\b` ⇒ `VALIDATION_FAILED`; tên pack `Bad Name`; `mcp_server` `Bad_Server` ⇒ `VALIDATION_FAILED`; trùng tên ⇒ `KNOWLEDGE_CONTEXT_NAME_TAKEN`; trùng path ⇒ `KNOWLEDGE_CONTEXT_PATH_TAKEN`),
   `knowledge_context_settings_admin_only` (người thường `SetContextSettings` bị từ chối; quản trị hệ thống đặt được; ngoài miền ⇒ `VALIDATION_FAILED`),
   `knowledge_context_writer_sync` (gọi thẳng `IContextWriter`; `ConnectorDocument.ReadAsync` là lambda tăng một biến đếm rồi trả nội dung — "không đọc" = biến đếm không tăng: thêm ⇒ `Added`; cùng version ⇒ `Unchanged`, đếm không tăng; version mới cùng nội dung ⇒ `Unchanged`, `external_version` đổi; nội dung mới ⇒ `Updated`; path của item nhập tay ⇒ `KNOWLEDGE_CONTEXT_PATH_TAKEN`;
   media type `image/png` (tên `logo.png`) ⇒ `Unsupported`, đếm không tăng; `DeleteAsync` ⇒ true rồi false; `DetachAsync` ⇒ item còn, `connector_id` rỗng). Tạo connector cho kịch bản bằng SQL chèn thẳng (`target = 'context'`) để không phụ thuộc W1b.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `find db -name '*.sql' | wc -l` → `39`; `grep -c '39' tools/Copilot.Scenarios/IdentityScenarios.cs` → ≥ `1`
- `grep -rn -E 'DROP (TABLE|COLUMN)' db/knowledge/202612050900_knowledge_context.sql | wc -l` → `0`
- `grep -rln 'NotSupportedException' src/Modules/Copilot.Modules.Knowledge/Context/ContextReader.cs src/Modules/Copilot.Modules.Knowledge/Context/ContextWriter.cs | wc -l` → `0`
- (stack) Lệnh chung với `PGPORT=55461 EMBPORT=18161`, scenarios `--pg "$PG"`: mọi `knowledge_context_*` của W1a PASS, `db_migrations_applied` PASS, không FAIL mới so với mốc trước wave (lệnh so ở Lệnh chung); dọn container/tiến trình
- Gợi ý message cho commit cuối của phiên chính (wave không commit): `feat(knowledge): ✨ context packs, items, summaries, embeddings, context tools (C-56)`

## Wave 1b — connector GĐ3 với đích context pack
### Prompt sub-agent (dev:dev)
Thực hiện D20, D21 (phía connector), D22 (pack đang dùng). Chỉ gọi kho context qua `IContextWriter` (W0); không sửa `K/Context/**`. FK `context_items.connector_id` (D2) không cần `ON DELETE`: connector chỉ bị **xoá mềm** (`K/Sql/Knowledge/DeleteConnector.sql` là `UPDATE … SET deleted_at`; `grep -rn 'DELETE FROM knowledge.connectors' src --include='*.sql'` → rỗng); không thêm SQL xoá cứng connector. Lọc loại tài liệu theo media type đã chuẩn hoá (D21 a0), không theo đuôi trong writer. Cột `target`, `context_pack_id` có trong migration của W1a (D2) — viết SQL theo đó. Bước:
1. `K/Persistence/ConnectorRow.cs` thêm cuối `string Target, Guid? ContextPackId`; sửa `K/Sql/Knowledge/GetConnector.sql`, `ListConnectors.sql`, `InsertConnector.sql`, `UpdateConnector.sql` (đọc/ghi hai cột; `documents` = đếm `knowledge.context_items` sống có `connector_id` khi `target = 'context'`, ngược lại như cũ).
2. `K/Commands/SaveConnector.cs` (+ `ConnectorDraft.cs`, `ConnectorView.cs`, `ConnectorViews.cs`): nhận `target` (`sources` mặc định | `context`), `context_pack_id`; `context` ⇒ `IContextWriter.RequireTargetAsync(pack, ws, scope, owner)`; đổi `target` hoặc pack khi sửa ⇒ `VALIDATION_FAILED`.
3. `K/Connectors/ConnectorRunner.cs`: `ContextAsync` lấy `existing` từ `IContextWriter.ConnectorItemsAsync(pack, connector, int.MaxValue)` khi đích context; `DocumentAsync` gọi `IContextWriter.SyncAsync(pack, connector.Id, connector.CreatedBy, document, existing)`;
   `MirrorAsync` gọi `IContextWriter.DeleteAsync`. Tách hàm để mọi hàm ≤ 40 dòng (gợi ý: lớp `ConnectorTargets` trong `K/Connectors/` gom ba nhánh). `ConnectorPurger`: đích context ⇒ lô 200 qua `ConnectorItemsAsync` + `DeleteAsync`.
4. `K/Commands/UpsertDocument.cs`, `DeleteDocument.cs`: rẽ nhánh theo đích; `DeleteConnector.cs` với `keep_sources = true` và đích context ⇒ `DetachAsync`.
5. `C/KnowledgeGrpcService.cs`: map `target`, `context_pack_id` hai chiều cho `KnowledgeConnector`/`SaveConnectorRequest`.
6. `S/KnowledgeScenarios.ContextConnector.cs` (thay stub; tạo pack bằng `SaveContextPackCommand` của W1a — kịch bản PASS sau khi gộp W1a):
   `knowledge_context_connector_push_folder` (connector push đích pack workspace: đẩy 3 `.md` ⇒ `added`; đẩy lại ⇒ `unchanged`; đổi một ⇒ `updated`; `DeleteDocument` ⇒ `deleted = true`; `ListConnectors` có `target = context`, `documents = 2`; item mang `connector_id`),
   `knowledge_context_connector_target_rules` (scope `workspace` + pack shared ⇒ `KNOWLEDGE_CONTEXT_TARGET`; scope `private` + pack cá nhân của người khác ⇒ `KNOWLEDGE_CONTEXT_NOT_FOUND`; sửa đổi `target` ⇒ `VALIDATION_FAILED`; `DeleteContextPack` khi còn connector ⇒ `KNOWLEDGE_CONTEXT_PACK_IN_USE`),
   `knowledge_context_connector_git_mirror` (gitea giả trên `FakeHttpServer` + `FakeArchive`: lần 1 có `a.md`, `b.md`, `logo.png` ⇒ added 2, skipped 1; lần 2 commit mới bỏ `b.md` ⇒ deleted 1; item nhập tay cùng pack không bị xoá),
   `knowledge_context_connector_delete_purge_or_detach` (xoá `keep_sources = false` + `PurgeOnceAsync` tới 0 ⇒ item của connector bị xoá mềm, item nhập tay còn; connector khác `keep_sources = true` ⇒ item còn, `connector_id` rỗng).
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `grep -rn 'IContextWriter' src/Modules/Copilot.Modules.Knowledge/Connectors src/Modules/Copilot.Modules.Knowledge/Commands | wc -l` → ≥ `3`
- (stack) scenarios `--pg "$PG"` sau khi gộp W1a: `knowledge_context_connector_*` PASS và mọi `knowledge_connector_*` của GĐ3 vẫn PASS
- Gợi ý message cho commit cuối của phiên chính (wave không commit): `feat(knowledge): ✨ connectors can sync into context packs (C-56)`

## Wave 1c — nguồn ngữ cảnh cho lượt chạy: tầng, ngân sách, độ liên quan
### Prompt sub-agent (dev:dev)
Thực hiện D12, D13 (đọc), D15, D16, D19. Chỉ sửa `K/Context/Run/**`, `K/Sql/Knowledge/ContextRun/**`, `K/Persistence/ContextRun*.cs`, `S/KnowledgeScenarios.ContextRun.cs`. Bảng theo D2 (migration của W1a). Bước:
1. SQL (`[SqlQuery("Knowledge/ContextRun/<Name>.sql")]`, lớp `K/Persistence/ContextRunSql.cs`, tên bắt đầu `Run`; cấu hình **không** đọc bằng SQL riêng mà qua `ContextSettingsCache.GetAsync` của W1a — trước khi build chờ `test -f src/Modules/Copilot.Modules.Knowledge/Context/ContextSettingsCache.cs`): `RunGeneralItems` (pack `auto_inject` hiển thị theo D5, item sống không stale: id, uri dựng bằng `'context://' || p.layer || '/' || p.name || '/' || i.path`, layer, kind, title, summary),
   `RunMcpItems` (pack hiển thị D5 có `mcp_server = ANY(@servers)`: thêm `mcp_server`, `content`), `RunItemDistances` (`SELECT item_id, min(embedding <=> @query::halfvec) … WHERE item_id = ANY(@ids) GROUP BY item_id`, no-workspace theo D5), `RunTouchItems` (D15).
2. `K/Context/Run/ContextRunSource.cs` (thân thật thay stub) + lớp phụ trong `K/Context/Run/` (`ContextBudget` chọn dòng theo ngân sách, `ContextBlocks` dựng văn bản đúng định dạng D16, `ContextRelevance` nhúng câu hỏi tối đa một lần **trong một lần gọi `GetAsync`** — tạo mới mỗi lần gọi, dùng chung cho khối chung và các khối MCP của lần đó, hạn 10 s). Nối khối, câu `context_get` có điều kiện, khối MCP mục lục không có `###` theo lớp: đúng D16. Ngân sách và dòng `(+{n} more…)` đúng D16: chừa chỗ trước, dòng này tính vào ngân sách, in theo path sau khi chọn.
   Dùng `ContextTokens.Estimate`, `ContextUri`, `RunContext.General`, `RunContext.Mcp(server)`. Mọi lỗi trong nguồn: log cảnh báo, trả phần đã dựng được hoặc `RunContext.Empty`.
3. `S/KnowledgeScenarios.ContextRun.cs` (thay stub; tạo pack/item bằng lệnh W1a, nhúng bằng `ContextEmbedder` — PASS sau khi gộp W1a):
   `knowledge_context_run_general_budget` (3 lớp có pack `auto_inject` + 1 pack không auto + 1 item stale: ngân sách lớn ⇒ đủ ba tiêu đề lớp, không có item stale/không auto; `shared_tokens` nhỏ vừa 1 dòng ⇒ chỉ item gần câu hỏi nhất + dòng `(+N more; use context_search)`;
   tổng `Estimate` các dòng mỗi lớp ≤ ngân sách; `ToolPatterns` = `["context_*"]`; `Attached` chứa `general`),
   `knowledge_context_run_mcp_binding` (pack workspace `mcp_server = docs` + pack shared `mcp_server = docs`: `ToolNames = ["docs__lookup"]` ⇒ có `## Context for MCP server "docs"` với toàn văn khi vừa ngân sách, `Attached` chứa `mcp:docs`; `mcp_tokens` nhỏ ⇒ dạng mục lục;
   `Attached` đã có `mcp:docs` ⇒ không có khối MCP; `ToolNames = ["other__x", "plain_tool"]` ⇒ không khối MCP; `UserId` rỗng ⇒ `RunContext.Empty`),
   `knowledge_context_run_tool_hint` (`ToolNames` không có `context_get` lẫn `tool_load` ⇒ văn bản không chứa `context_get`; có `tool_load` ⇒ chứa), `knowledge_context_run_joins_blocks` (pack auto + pack `mcp_server = b-docs` + pack `mcp_server = a-docs`, `ToolNames = ["b-docs__x", "a-docs__y"]` ⇒ thứ tự khối: `## Working context`, `a-docs`, `b-docs`, cách nhau đúng `"\n\n"`; khối MCP mục lục không có dòng `### Shared`),
   `knowledge_context_run_touches_items` (item được đưa vào có `last_used_at` mới, `stale = false`),
   `knowledge_context_run_agent_loop_injection` (tool giả trong file kịch bản: `var docs = AIFunctionFactory.Create((string q) => "ok", "docs__lookup", "Look up docs");`; dựng `new AgentLoop(scripted, new InMemoryAgentCatalog([new AgentDefinition("ctx", 1, "ctx", "Bạn là {{agent}}.", new JsonObject(), [], false, new AgentLimits(MaxSteps: 6), Dynamic: true)]), new ToolCatalog([docs, .. f.Get<IEnumerable<AITool>>().Where(t => t.Name.StartsWith("context_", StringComparison.Ordinal))]), [], [], new InMemoryRunStore(), new TemplateRenderer(), f.Get<IClock>(), null, f.Get<IRunContextSource>())` (chữ ký constructor hiện có: `H/Copilot.Harness/AgentLoop.cs:8-9`, W2 thêm tham số cuối; mẫu dựng tay `S/HarnessScenarios.Expert.cs:12-15`); system message đầu chứa `## Working context`;
   lượt script gọi `tool_load {"names":["docs__lookup"]}` ⇒ kết quả tool có trường `context` chứa nội dung pack `docs`; gọi lại `tool_load` cùng tên ⇒ không có `context`; `run.LoadedTools` chứa `context_*`. PASS sau khi W2 xong),
   `knowledge_context_chat_receives_context` (đường chat thật của fixture: pack workspace `auto_inject` + 1 item; `f.ChatAsync(user, new StartChatCommand(f.Workspace, "ops", null, null, "quy ước commit", []), ScriptedTurn.Say("ok"))` (`S/RunsFixture.cs:119`); `f.Model.Current` là `ScriptedChatClient` ⇒ `Requests[0].Messages[0].Text` chứa `## Working context` — chứng minh `AgentLoop` của DI nhận `IRunContextSource`; PASS sau khi W2 xong),
   `knowledge_context_run_settings_invalidate` (đổi `shared_tokens` bằng `SetContextSettingsCommand` rồi gọi nguồn ngay ⇒ ngân sách mới có hiệu lực, không chờ 60 s).
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `grep -rn 'RunContext.Empty' src/Modules/Copilot.Modules.Knowledge/Context/Run | wc -l` → ≥ `1`
- (stack) scenarios `--pg "$PG"` sau khi gộp W1a + W2: `knowledge_context_run_*` PASS
- Gợi ý message cho commit cuối của phiên chính (wave không commit): `feat(knowledge): ✨ layered context for runs with token budgets and relevance (C-56)`

## Wave 2 — harness ghép ngữ cảnh vào lượt chạy
### Prompt sub-agent (dev:dev)
Thực hiện D14. Chỉ sửa `src/Hosts/Copilot.Server/Program.cs` (dòng 24), `H/Copilot.Harness/AgentLoop.cs`, `AgentLoop.Expert.cs`, `AgentLoop.Context.cs` (mới), `H/Copilot.Harness.Abstractions/RunCheckpoint.cs`, `S/HarnessScenarios.Context.cs`. Harness không biết gì về module tri thức. Bước:
1. `RunCheckpoint`: thêm `public List<string> AttachedContexts { get; init; } = [];` (source-gen sẵn có tự nhận).
2. `AgentLoop`: tham số tuỳ chọn cuối của primary constructor `IRunContextSource? contexts = null`. File mới `AgentLoop.Context.cs` (`partial`): `ContextAsync(AgentDefinition agent, RunCheckpoint run, string question, IReadOnlyList<string> toolNames, CancellationToken ct)`
   trả `string` (gọi nguồn, bắt mọi lỗi trừ `OperationCanceledException` khi `ct` đã huỷ, cập nhật `AttachedContexts` và `LoadedTools` theo D14), `ToolNamesAsync(AgentDefinition agent, IEnumerable<string> patterns, RunCheckpoint run, CancellationToken ct)` = `(await tools.ResolveAsync([.. patterns], ScopeOf(run), ct)).Select(t => t.Name)` + `ExpertTools.Load` khi `agent.Dynamic && run.LoadedTools.Count < ExpertTools.MaxLoaded` (D14); thêm `ToolPatterns` vào `LoadedTools` chỉ khi còn chỗ, hết chỗ thì bỏ qua.
3. `RunAsync`: sau `Route`, `var extra = await ContextAsync(…)`; system message = `RenderInstructions(…)` + (`extra.Length > 0` ⇒ `"\n\n" + extra`). Giữ `RunAsync` ≤ 40 dòng (tách hàm nếu cần).
4. `RunMetaAsync` nhánh `tool_load`: sau vòng nạp, nếu `loaded` khác rỗng thì gọi `ContextAsync` với tên tool của các pattern vừa nạp; `Text` khác rỗng ⇒ thêm `["context"] = text` vào `JsonObject` kết quả.
5. `src/Hosts/Copilot.Server/Program.cs:24`: thay `builder.Services.AddSingleton<AgentLoop>();` bằng factory tường minh `builder.Services.AddSingleton(sp => new AgentLoop(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<IAgentCatalog>(), sp.GetRequiredService<ToolCatalog>(), sp.GetServices<IToolMiddleware>(), sp.GetServices<IRunMiddleware>(), sp.GetRequiredService<IRunStore>(), sp.GetRequiredService<ITemplateRenderer>(), sp.GetRequiredService<IClock>(), sp.GetService<IRunEnvironments>(), sp.GetService<IRunContextSource>()));` (thêm `using` cần thiết; dòng `IAgentEngine` ở `:25` giữ nguyên). Không sửa `S/RunsFixture.cs` (W1a giữ; DI tự điền tham số tuỳ chọn, W1c kiểm bằng `knowledge_context_chat_receives_context`).
6. `S/HarnessScenarios.Context.cs` (thay stub; nguồn giả viết trong file: ghi lại các `RunContextRequest`, trả theo kịch bản; dựng `AgentLoop` như các kịch bản harness khác, thêm tham số nguồn):
   `harness_context_appended_to_instructions` (system message đầu = bản không nguồn + `"\n\n"` + văn bản giả; `AttachedContexts` chứa `general`; agent `Dynamic` ⇒ `LoadedTools` có pattern nguồn trả),
   `harness_context_on_tool_load` (script gọi `tool_load` tên `docs__lookup` ⇒ JSON kết quả có `context`; yêu cầu thứ hai tới nguồn có `ToolNames` chứa `docs__lookup` và `Attached` chứa `general`),
   `harness_context_tool_names_and_max_loaded` (agent không Dynamic ⇒ `ToolNames` không có `tool_load`; Dynamic ⇒ có; Dynamic với `LoadedTools` đã đủ `ExpertTools.MaxLoaded` ⇒ không có `tool_load` và `LoadedTools` không thêm pattern của nguồn, run vẫn `completed`),
   `harness_context_source_failure_ignored` (nguồn ném `InvalidOperationException` ⇒ run `completed`, system message không đổi),
   `harness_context_absent_source_unchanged` (không nguồn ⇒ system message giống hệt kết quả `RenderInstructions`; `AttachedContexts` rỗng).
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll "$PROMPTS" | grep -E '^FAIL|passed'` → không dòng `FAIL`, 5 kịch bản `harness_context_*` có trong danh sách PASS. Không `--pg` là đúng: `S/Program.cs:4` luôn chạy `HarnessScenarios.All`, còn kịch bản cần DB chỉ được thêm khi có `--pg` (`S/Program.cs:5-6`), nên chúng không chạy chứ không FAIL
- `grep -rn -E 'Copilot\.Modules' src/Harness | grep -v '/obj/' | wc -l` → `0`
- `grep -c 'GetService<IRunContextSource>' src/Hosts/Copilot.Server/Program.cs` → `1`
- `grep -c 'AttachedContexts' src/Harness/Copilot.Harness.Abstractions/RunCheckpoint.cs` → `1`
- Gợi ý message cho commit cuối của phiên chính (wave không commit): `feat(harness): ✨ attach working context to runs and tool_load results (C-56)`

## Wave 3 — MCP server: resources, prompts, kịch bản dữ liệu thật
### Prompt sub-agent (dev:dev)
Thực hiện D18 (và kịch bản D27). Chỉ sửa `C/Mcp/**`, `S/RunScenarios.McpContext.cs`, `S/GrpcScenarios.Context.cs`. Đọc qua `IContextReader` (W0); tool `context_*` tự có trong `tools/list` (W1a đăng ký). Bước:
1. `C/Mcp/McpContextAccess.cs` (record D18); `McpRpc.DispatchAsync` thêm tham số tuỳ chọn cuối; tách xử lý mới sang `C/Mcp/McpResources.cs`, `C/Mcp/McpPrompts.cs` (mỗi hàm ≤ 40 dòng); capabilities + `instructions` theo D18.
2. `McpEndpoint.PostAsync`: dựng `McpContextAccess` từ `http.RequestServices` (`IContextReader`, `ICurrentUser.RequireUser()`, workspace đã kiểm).
3. `S/RunScenarios.McpContext.cs` (thay stub; dữ liệu tạo bằng lệnh W1a, gọi `McpRpc.DispatchAsync` trong tiến trình như `S/RunScenarios.Mcp.cs:143` — PASS sau khi gộp W1a):
   `mcp_context_initialize_capabilities` (có `resources`, `prompts`),
   `mcp_context_resources_list_read` (có workspace ⇒ thấy item workspace + shared; workspace rỗng ⇒ chỉ shared; trang 100 + `nextCursor` khi 101 item; `resources/read` trả `contents[0].text` đúng nội dung; URI workspace khác ⇒ lỗi `-32002`; key gắn workspace khác + header ⇒ `MCP_WORKSPACE_KEY`),
   `mcp_context_prompts` (`prompts/list` chỉ skill; `prompts/get` với `task` ⇒ text kết thúc bằng `Task: <task>`; tên lạ ⇒ `-32602`),
   `mcp_context_tools_call` (`tools/list` có `context_list`, `context_get`, `context_search`; `tools/call context_search` trả URI đúng; lời gọi được ghi `ToolCallStarted` trong phiên).
4. `S/GrpcScenarios.Context.cs` `KnowledgeContextFolder` (chế độ server): workspace = `GetMe().Workspaces[0]`; `SaveContextPack` (layer `workspace`, tên `scenario-ctx-<8 hex>`); `SaveConnector` push `target = context`; đẩy mọi `.md` của thư mục
   (external_id = đường dẫn tương đối, version = sha256 hex, name = tên file) ⇒ toàn bộ `added`; đẩy lại ⇒ toàn bộ `unchanged`; chờ mọi item `embed_status = ready` (tối đa 20 phút, thăm dò 3 s);
   HTTP `POST {url}/mcp` với `Authorization: Bearer <key>` và `X-Copilot-Workspace`: `initialize` (lấy `Mcp-Session-Id`), `tools/call context_list {"limit":200}` ⇒ số item của pack đúng số file,
   `tools/call context_get` một URI ⇒ nội dung bằng file, `tools/call context_search` với `description` frontmatter của một `SKILL.md` ⇒ URI của file đó trong 5 kết quả đầu,
   `resources/list` có URI của pack, `prompts/list` số prompt của pack = số file `*/skills/*/SKILL.md`; `finally`: `DeleteConnector(keep_sources = false)`, chờ item của pack hết (tối đa 2 phút), `DeleteContextPack`.
### Checklist
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `grep -c -E '"resources/(list|read|templates/list)"|"prompts/(list|get)"' src/Channels/Copilot.Channels.Connect/Mcp/*.cs | awk -F: '{s+=$2} END {print s}'` → ≥ `5`
- (stack) scenarios `--pg "$PG"` sau khi gộp W1a: `mcp_context_*` PASS và 5 kịch bản `mcp_*` cũ vẫn PASS
- Gợi ý message cho commit cuối của phiên chính (wave không commit): `feat(mcp): ✨ context resources, skill prompts and context tools over /mcp (C-56)`

## Wave 4 — UI Admin: tab Ngữ cảnh, đích connector
### Prompt sub-agent (dev:dev)
Thực hiện D26 theo TS đã sinh (`web/packages/client/src/gen/copilot/v1/context_pb.ts`; `api.context.*`; connector: `target`, `contextPackId` trong `knowledge_pb.ts`). Quyền hiển thị: `useSession().me.isInstanceAdmin`, `useCan()("knowledge.manage")`.
Mẫu code: `pages/knowledge/ConnectorTab.tsx`, `ConnectorForm.tsx`, `StoreTab.tsx`. File mới trong `pages/knowledge/`: `ContextTab.tsx`, `ContextPackList.tsx`, `ContextPackForm.tsx`, `ContextItems.tsx`, `ContextItemEditor.tsx`, `ContextVersions.tsx`, `ContextSettingsCard.tsx`, `ContextPreview.tsx` (+ `ContextFormat.ts` nếu cần).
`Knowledge.tsx`: thêm `{ key: "context", label: t("Ngữ cảnh") }` sau `connectors`. `ConnectorForm.tsx`: ô "Đích" + chọn pack có lớp khớp phạm vi (D20), khoá khi sửa; `ConnectorList.tsx`: hiện "→ <tên pack>" khi đích context.
Lớp "Chung" chỉ hiện nút tạo/sửa với quản trị hệ thống; "Cá nhân" luôn tạo được; trình sửa nội dung là `textarea` font mono, hiện số token ước lượng (`Math.floor((len + 2) / 3)`). Chuỗi UI tiếng Việt trong `t()` + bản EN vào `web/packages/ui/src/locales/en.ts`.
### Checklist
- `cd web && npx tsc --noEmit -p apps/admin-dashboard && npx tsc --noEmit -p apps/chat && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error` → exit 0
- (stack) Admin → Tri thức → Ngữ cảnh ở 1440 px và 390 px: `document.documentElement.scrollWidth <= innerWidth` → `true`; tạo pack cá nhân, thêm item có frontmatter ⇒ tóm tắt hiện đúng `description`; xem trước với câu hỏi ⇒ có `## Working context`; form connector chọn đích context
- Gợi ý message cho commit cuối của phiên chính (wave không commit): `feat(admin): ✨ working context tab and connector targets`

## Wave 5 — tài liệu
### Prompt sub-agent (docs:docs-writer)
Đọc mục QUYẾT ĐỊNH ĐÃ CHỐT và "Đã biết, cố ý" của plan này. Viết:
1. `03-quyet-dinh.md`: dòng **C-56** (2026-12-02), dạng các dòng C-53…C-55: ba lớp ngữ cảnh, tóm tắt không LLM theo hash, nhúng ở DB chính, MCP resource/prompt/tool, gắn MCP theo tên server, nạp theo tầng + ngân sách + độ liên quan, stale, K phiên bản, connector đích context; ghi "mở rộng C-08, C-37"; trỏ plan 50/09.
2. `09-tri-thuc.md`: mục mới "Ngữ cảnh làm việc (C-56)": bảng lớp + quyền (D3, D4), URI (D6), ràng buộc (D7), tóm tắt và loại (D8, D9), phiên bản (D10), nhúng/tìm (D11), cấu hình (D13), ghép vào lượt chạy (D14–D16, định dạng khối),
   gắn MCP ngoài (D19), connector đích context (D20, D21), xoá/stale (D22, D23), mã lỗi `KNOWLEDGE_CONTEXT_*`; mục "Chưa làm" thêm các mục "Đã biết" là hạn chế. Tiêu đề file thêm C-56.
3. `12-tri-thuc-mo-rong.md`: dòng trạng thái đầu file thêm GĐ4 (C-56, plan 50/09); cuối §9 đoạn "GĐ4 làm khác thiết kế này": gắn theo tên server; vector ở DB chính; nhóm workspace chưa có; ngân sách chỉ cấp instance.
4. `10-connector-tai-khoan.md` (mục MCP server 5a/5b): thêm `resources/*`, `prompts/*`, tool `context_*`, lọc theo workspace của key; `05-giao-thuc.md` dòng MCP server nhắc resource/prompt.
5. `30-ui/01-admin-dashboard.md` §9: sáu tab, tab Ngữ cảnh (D26). `30-ui/03-huong-dan-chat.md` và bản `.en.md`: đoạn dùng ngữ cảnh chung qua MCP (resource, prompt kỹ năng, `context_search`).
6. `60-van-hanh/01-infra-va-node.md`: `Knowledge:ContextWorkers`, cấu hình ngữ cảnh nằm trong DB (D13), embedding dùng chung `Knowledge:EmbeddingEndpoint`.
7. `cookbook/README.md`: giữ dòng 09 đã có.
### Checklist
- `grep -c 'C-56' cookbook/00-tong-quan/03-quyet-dinh.md` → ≥ `1`
- `grep -c 'context://' cookbook/20-kien-truc/09-tri-thuc.md cookbook/20-kien-truc/10-connector-tai-khoan.md | grep -c ':0'` → `0`
- `grep -c '09-plan-tri-thuc-gd4' cookbook/README.md` → `1`
- `grep -rn -E '([0-9]{1,3}\.){3}[0-9]{1,3}' cookbook/20-kien-truc/09-tri-thuc.md | grep -v -E '127\.0\.0\.1|0\.0\.0\.0' | wc -l` → `0`

## Lượt stack (phiên chính, sau khi gộp W1a + W1b + W1c + W2 + W3 + W4)
- `dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly` → `0 Error(s)`
- `dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .` → `0 enforced violations`
- `(cd proto && buf lint)` → exit 0
- `(cd web && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && npx tsc --noEmit -p apps/admin-dashboard && npx tsc --noEmit -p apps/chat && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error)` → exit 0
- `git diff --name-only origin/main -- '*.slnx' | wc -l` → `0`
- `dotnet publish src/Hosts/Copilot.Server -c Release -r osx-arm64 -o artifacts/publish/server 2>&1 | grep -cE 'IL[0-9]{4}'` → `0`; sau đó `git status --short -- '*packages.lock.json'` → rỗng (có thì `git checkout --` lock đó)
- (stack) Lệnh chung `PGPORT=55432 EMBPORT=18091`, scenarios `--pg "$PG"` → `N/N passed`, mọi `knowledge_context_*`, `harness_context_*`, `mcp_context_*` PASS (ghi rõ embedding giả bag-of-words); dừng embedding giả: `kill "$(cat "$SCR/embed.pid")"`
- (stack) Dữ liệu thật, embedding bge-m3 qua tunnel SSH (lấy máy, cổng, key, địa chỉ Ollama từ `deploy/ops.env`; không ghi giá trị vào repo):
  `ssh -f -N -o ExitOnForwardFailure=yes -L 18434:<địa chỉ Ollama>:11434 -p <cổng ssh> -i <key> <user>@<máy infra>` rồi `curl -s http://127.0.0.1:18434/v1/embeddings -d '{"model":"bge-m3","input":["ping"]}' | head -c 80` → có `"embedding"`;
  `dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll db apply --conn "Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=copilot"` → exit 0;
  `dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll admin bootstrap --email admin@example.test --name Admin --workspace demo --pepper dev-only-pepper-change-me-in-production-0123456789 --conn "Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=copilot"` (lấy `cpk_…` ở dòng `api key` vào `KEY`);
  `(cd artifacts/publish/server && ASPNETCORE_ENVIRONMENT=Development Knowledge__EmbeddingEndpoint=http://127.0.0.1:18434/v1 Knowledge__GraphMaxCalls=0 Providers__Default__Endpoint=http://127.0.0.1:9/v1 ./copilot-server > "$SCR/server.log" 2>&1 & echo $! > "$SCR/server.pid")`;
  `dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll --server http://127.0.0.1:5199 --api-key "$KEY" --knowledge-dir <thư mục tài liệu> | grep -E 'knowledge_context_folder_real_stack|knowledge_push_folder_real_stack|passed'` → cả hai PASS;
  (`Providers__Default__Endpoint` trỏ cổng 9 không ai nghe ⇒ mọi lời gọi LLM chat đều hỏng thay vì chạy trên GPU; `grep -c 'connection refused' "$SCR/server.log"` → in số, chỉ để ghi RUN-LOG)
- (stack) UI với server thật (W4): Admin → Tri thức → Ngữ cảnh ở 1440 px và 390 px theo checklist W4
- Dọn: `kill "$(cat "$SCR/server.pid")"; pkill -f 'L 18434:'; docker rm -f cp-gd4-pg-55432`; `docker ps --filter name=cp-gd4 --format '{{.Names}}' | wc -l` → `0`
- Commit một lần (sau khi người dùng duyệt) rồi push: `git add -A && git commit -m "feat(knowledge): ✨ working context packs, MCP context, run injection (C-56)" && git push -u origin feat/knowledge-phase4` → exit 0
- Mở PR mới (D1): `gh pr create --base main --head feat/knowledge-phase4 --title "feat(knowledge): ✨ working context packs, MCP context, run injection (C-56)" --body-file <file thân PR ngoài repo>` → in URL PR

## Review chéo (reviewer ↔ wave)
Reviewer khác người làm, chạy song song với wave sau, đọc `git diff` của các file trong Ownership của wave (không có commit theo wave); chỉ trả lỗi chặn (sai nghiệp vụ, lỗ bảo mật, mất/rò dữ liệu, checklist FAIL), nit vào BACKLOG. Một vòng sửa do chính agent làm wave; vòng 2 tự làm khi bản sửa gây lỗi mới hoặc còn rò/mất dữ liệu.

| Wave | Reviewer | Trọng tâm |
|---|---|---|
| W0 | review:reviewer | Proto khớp D24, hợp đồng khớp D25, stub không làm xanh giả (stub kịch bản server trả lỗi) |
| W1a | review:reviewer | Quyền D4 (rò lớp cá nhân, shared sửa bằng key gắn workspace), điều kiện D5 có mặt ở mọi SQL đọc, giới hạn D7, race version khi nhúng (D11), giữ K phiên bản, tóm tắt không gọi LLM |
| W1b | review:reviewer | Khớp lớp pack ↔ phạm vi connector (D20), mirror/purge chỉ xoá item của connector, push không ghi vào pack người khác, GĐ3 đích `sources` không đổi hành vi |
| W1c | review:reviewer | Ngân sách không vượt, stale bị loại, chỉ pack hiển thị, chọn theo độ liên quan đúng, lỗi nhúng không làm hỏng lượt chạy |
| W2 | review:reviewer | Không nguồn ⇒ system message không đổi, lỗi nguồn bị nuốt đúng chỗ, `MaxLoaded`, resume/checkpoint tương thích |
| W3 | review:reviewer | Lọc workspace của token cho resource/prompt, key gắn workspace, lỗi JSON-RPC đúng mã, kịch bản server dọn sạch trong `finally` |
| W4 | review:reviewer | Quyền hiển thị theo lớp, 390 px, i18n, khoá đích connector khi sửa |
| W5 | review:plan-reader | Khớp D1–D28, không hứa thứ chưa làm, không IP/domain thật |

## RUN-LOG
- 2026-12-02 Plan viết xong (khảo sát + quyết định); chưa chạy wave nào. Cây gốc: build 0 lỗi, CodeGate 0, buf lint 0.
- 2026-12-02 W0 PASS: hợp đồng + stub (proto `context.proto`, `knowledge.proto` 21/22/13/14, TS gen + `api.context`, 3 file Harness, 13 file `K/Context/`, `ContextRunSource`, `ContextGrpcService`, 6 kịch bản stub). Build 0 lỗi, CodeGate 0, buf lint 0, i18n/strip-comments/tsc admin+chat 0; scenarios không DB 24/24.
- DEVIATION W0: PR 25 đã merge ⇒ nhánh `feat/knowledge-phase4` và PR mới (D1).
- DEVIATION W0: `ContextGrpcService` không nhận `IMediator` (CS9113 tham số không dùng là lỗi); W1a thêm lại tham số khi override RPC.
- DEVIATION W0: 3 dòng đăng ký DI nằm trong hàm mới `KnowledgeModule.RegisterContext(services)` (gọi sau dòng `WebConnectorSource`) vì `Register` vượt 40 dòng (CPCODE004); `Register` giờ đúng 40 dòng ⇒ W1a thêm đăng ký vào `RegisterContext`, không thêm vào `Register`.
- DEVIATION W0: sửa 2 file của W4 (`ConnectorFormat.ts` `draftOf`, `ConnectorForm.tsx` `draft()`) thêm `target`, `contextPackId` (giữ giá trị của connector khi sửa, rỗng khi tạo) vì `ConnectorDraft` = `SaveConnectorRequest` làm `tsc` vỡ sau khi thêm trường proto; W4 thay bằng chọn đích thật.
- DEVIATION W0: `ContextUri.IsPath` làm đúng D7, không cấm đoạn rỗng (`//`) vì external_id của connector web là URL `https://…` (D21 path = external_id).
- 2026-12-02 W5 PASS: C-56 trong 03-quyet-dinh; mục "Ngữ cảnh làm việc (C-56)" + "Chưa làm" ở 20/09; 20/10 §5c; 20/05, 20/12 (trạng thái + "GĐ4 làm khác"), 30/01 §9, 30/03 (vi+en), 60/01; README giữ dòng 09. Checklist 4/4. Chỗ phụ thuộc mã đánh dấu `<!-- đối chiếu mã (C-56): … -->` (5 chỗ) chờ phiên chính đối chiếu.
- 2026-12-02 W2 PASS: `AgentLoop` nhận `IRunContextSource?` (tham số cuối), `AgentLoop.Context.cs`, khối ngữ cảnh nối cuối system message, `context` trong kết quả `tool_load`, `RunCheckpoint.AttachedContexts`, factory DI ở `Program.cs`. Build 0 lỗi, CodeGate 0, scenarios không DB 29/29 (5 `harness_context_*` PASS), `--pg` (55464, embedding giả bag-of-words) 182/182; server Debug + chat thật (provider trỏ cổng 9, không gọi LLM): checkpoint `attachedContexts=["general"]`, `loadedTools=["context_*"]`, system message có khối `## Working context`.
- DEVIATION W2: `ContextAsync`/`ToolNamesAsync` nhận `bool dynamic` thay vì `AgentDefinition` vì `RunMetaAsync` không có agent và đổi chữ ký nó phải sửa `AgentLoop.Tools.cs` (ngoài Ownership); thêm `AttachContextAsync` lấy câu hỏi = tin user cuối trong `run.Messages`.
- DEVIATION W2: `RenderInstructions` chạy **trước** khi gọi nguồn ⇒ `{{loaded}}` trong prompt không liệt kê `context_*` do nguồn thêm (giữ bất biến "system = bản không nguồn + \n\n + Text" cho mọi template); tool vẫn có trong `ChatOptions.Tools`.
- DEVIATION W2: lỗi nguồn không có logger trong harness ⇒ ghi lên activity `agent.context` (`error.type = CONTEXT_UNAVAILABLE`); không nguồn ⇒ không resolve tool, không mở activity.
- DEVIATION W2: checklist `grep 'Copilot\.Modules' src/Harness` ra 1 dòng có sẵn từ trước (`Copilot.Harness.Generators/ModuleGenerator.cs:15`, chuỗi category của diagnostic), W2 không thêm dòng nào.
- 2026-12-02 W4 PASS (mã): tab "Ngữ cảnh" (`ContextTab/PackList/PackForm/Items/ItemEditor/Versions/SettingsCard/Preview/TargetField.tsx` + `ContextFormat.ts`), ô "Đích" + chọn pack theo D20 (khoá khi sửa) trong `ConnectorForm.tsx`, "→ pack" trong `ConnectorList.tsx`, 82 chuỗi EN. tsc admin+chat 0, i18n ok, comments 0, vite build 0. Trang tạm + client giả (đã xoá): 1440/390 px × quản trị hệ thống/quản lý workspace, 32 màn `scrollWidth <= innerWidth` đều `true`, không lỗi console; lớp Chung chỉ hiện nút tạo/sửa với quản trị hệ thống. Chưa kiểm với server thật (lượt stack).
- DEVIATION W4: proto không có `kind_manual`/cờ tiêu đề nhập tay ⇒ trình sửa item điền sẵn loại và tiêu đề hiện tại (lưu lại có thể đánh dấu loại là nhập tay), xoá trống = tự động; tóm tắt chỉ điền sẵn khi `summary_manual`. "Khôi phục" lưu nội dung bản cũ, giữ path/loại/tiêu đề/tóm tắt đang có trong form.
- DEVIATION W4: `Knowledge.tsx` bọc `Tabs` trong `div.shrink-0.overflow-x-auto` vì 6 tab vượt 390 px (`Tabs` ở `packages/ui`, ngoài Ownership); pack mới mặc định `auto_inject = false` (như DB); chọn đích context đặt loại tệp `.md,.txt`.
- DEVIATION W4: hộp xoá connector (`ConnectorTab.tsx`, ngoài Ownership) vẫn ghi "giữ tài liệu thành nguồn thường" cả khi đích là context (D21: item được tách khỏi connector) — chưa sửa, cần phiên chính/W1b chỉnh chữ.
- 2026-12-02 W1b PASS: connector đích context (D20/D21/D22) — build 0 lỗi, CodeGate 0, scenarios PG 55462 sau khi W1a có writer: 4/4 `knowledge_context_connector_*` PASS, 21/21 `knowledge_connector_*` GĐ3 PASS, tổng 189/190 (FAIL duy nhất `mcp_context_tools_call` của W3, không thuộc W1b); mốc trước wave 177/177.
- DEVIATION W1b: không thêm lớp DI `ConnectorTargets` (đăng ký phải sửa `KnowledgeModule.Register`, đã đúng 40 dòng, file không thuộc W1b) ⇒ rẽ nhánh đích nằm trong `ConnectorDocuments` (nhận thêm `IContextWriter`); `ConnectorTargets` chỉ là hằng `sources|context`.
- DEVIATION W1b: push/xoá tài liệu đích context tìm item theo path bằng `IContextWriter.ConnectorItemsAsync(…, int.MaxValue)` rồi lọc trong bộ nhớ (hợp đồng W0 không có hàm lấy một item) ⇒ mỗi lần push đọc mọi item của connector (≤ 5000/pack); nên thêm `ConnectorItemAsync(pack, connector, path)` vào hợp đồng sau.
- DEVIATION W1b: connector `instance` đích pack shared bị từ chối (`IAM_PERMISSION_DENIED`) khi người gọi dùng API key gắn workspace (trừ `IsSystem`) — áp luật sửa shared của D4 cho tạo/sửa/push/xoá/chạy (kiểm trong `ConnectorAccess.LoadAsync` và khi tạo).
- DEVIATION W1b: kịch bản git mirror dùng `data.csv` để có `skipped 1` (D21 a0) vì `logo.png` bị lọc đuôi ngay khi quét (không vào runner, như GĐ3); vẫn giữ `logo.png` trong archive. Pack/item nhập tay trong kịch bản tạo bằng SQL; `DeleteContextPackCommand` của W1a dùng thật cho `PACK_IN_USE`.
- DEVIATION W1b: `UpdateConnector.sql` không đổi vì `target`, `context_pack_id` bất biến sau khi tạo; `ClaimConnector.sql`/`ClaimConnectorPurge.sql` trả thêm hai cột để purger rẽ theo đích.
- Review W2: PASS. Phiên chính sửa `ReplayRun.cs` chép `AttachedContexts`. BACKLOG: `AgentLoop.Expert.cs:44` resolve tool lần hai (lọc lại từ `available`); `AgentLoop.Context.cs:32` ResolveAsync ngoài try; khối MCP có thể gắn lại ở run sau cùng thread (đúng D14, theo dõi token).
- 2026-12-02 W4 sửa sau review: trình sửa item chỉ gửi `kind`/`title` khi người dùng đã chạm ô (không chạm ⇒ `""`, server tự suy lại); "Khôi phục" gửi nội dung bản cũ + path đã lưu, `kind`/`title` rỗng, không kèm thay đổi chưa lưu; `ConnectorTab.tsx` (phiên chính cho phép) hộp xoá connector đích context ghi "Giữ item trong pack (tách khỏi connector)", +3 chuỗi EN. tsc admin+chat 0, i18n ok, comments 0, vite build 0.
- Phiên chính (chờ W1a xong): thêm `kind_manual` vào `ContextItem` (proto + map gRPC) để UI gửi lại loại nhập tay khi không chạm ô Loại; hiện mở-lưu item làm mất loại nhập tay.
- Review W1b: PASS. BACKLOG: `DeleteConnector.cs:22` DetachAsync commit ở transaction riêng trước khi xoá mềm connector; `ConnectorAccess.cs:34` chặn cả ListConnectorRuns với key gắn workspace (rộng hơn D4, an toàn); race `SaveConnector.cs:80` pack bị xoá giữa kiểm và insert (tài liệu đếm failed, không mất dữ liệu); `ConnectorDocuments.cs:22` FindAsync đọc mọi item (thêm `ConnectorItemAsync` vào hợp đồng).
- 2026-12-02 W3 PASS: `McpContextAccess`, `McpResources`, `McpPrompts`, `McpRpc`/`McpEndpoint` (D18). Build 0 lỗi, CodeGate 0, grep checklist = 5; scenarios `--pg` (PG 55465, embedding giả bag-of-words 18165) 190/190, 4 `mcp_context_*` + 5 `mcp_*` cũ PASS, mốc trước wave 177/177 không FAIL ⇒ không FAIL mới; `knowledge_context_folder_real_stack` + `knowledge_push_folder_real_stack` PASS (40/40) trên server Debug JIT cổng 15465 với embedding giả, 54 item, dọn sạch (pack + connector xoá, 0 item sống).
- DEVIATION W3: dữ liệu kịch bản `mcp_context_*` chèn bằng SQL theo bảng D2 (không qua lệnh W1a, vì chữ ký lệnh chưa cố định khi viết), nhúng bằng `ContextEmbedder.EmbedNextAsync`; cuối `mcp_context_tools_call` xoá mềm các pack `mcpctx-*` để không lẫn vào kịch bản tri thức chạy sau trên cùng DB.
- DEVIATION W3: `knowledge_context_folder_real_stack` gọi `context_list` với `{"layer":"workspace","limit":200}` (thêm lọc lớp) để pack chung có sẵn trên stack không đẩy item của pack ra ngoài trang 200.
- DEVIATION W3: lượt chạy dữ liệu thật của W3 dùng server Debug JIT + embedding giả (không bge-m3, không AOT); lượt stack của phiên chính vẫn phải chạy lại với AOT + bge-m3 qua tunnel.
- 2026-12-02 W1a PASS: migration `202612050900_knowledge_context.sql`, 40 SQL `K/Sql/Knowledge/Context/`, `ContextSql` + 6 row, `ContextSettingsCache`/`Values`, `ContextAccess`, `ContextRules`, `ContextSummary`/`FrontMatter`, `ContextItems`, `ContextReader`, `ContextWriter`, `ContextEmbedder`/`EmbedWorker`, 12 lệnh/truy vấn `K/Context/Commands/`, `ContextTools`, `ContextGrpcService` 12 RPC, fixture có tool `context_*`, 10 kịch bản. Build 0 lỗi, CodeGate 0; scenarios `--pg` (PG 55461, embedding giả bag-of-words 18161) 208/208, mốc trước wave 177/177 không FAIL.
- DEVIATION W1a: `Register` gọi `RegisterContext(services, configuration)` (sửa đúng dòng gọi, `Register` vẫn 40 dòng) để đọc `Knowledge:ContextWorkers`.
- DEVIATION W1a: thêm SQL `ContextLockPack` (`FOR UPDATE` pack, tuần tự hoá ghi item trong một pack, giữ đúng giới hạn 5000 item) và `ContextReleaseEmbed`; `ContextFinishEmbed`/`ContextFailEmbed` kiểm thêm `locked_at` của lượt claim (đổi chỉ kind trong lúc nhúng ⇒ trả về `queued` thay vì kẹt `processing` 10 phút).
- DEVIATION W1a: kind/summary gửi lên bằng đúng giá trị tự sinh được lưu là tự động (`*_manual = false`) để UI gửi lại không khoá chúng; title không có cờ nhập tay: rỗng ⇒ tự sinh, connector đồng bộ luôn sinh lại title (khớp "Đã biết").
- DEVIATION W1a: tìm theo nghĩa bỏ item `embed_status = 'failed'` nhưng giữ chunk cũ của item đang `queued` (vẫn tìm được bằng vector cũ cho tới khi nhúng lại).
- DEVIATION W1a: lệnh/truy vấn ngữ cảnh khai `[Access(AccessKind.Authenticated)]` và kiểm D4 trong handler (pack shared không có workspace); `ListContextPacks`/`SearchContext`/`PreviewContext` có `workspace_id` ⇒ cần `workspace.read` (`IAM_PERMISSION_DENIED`), không có ⇒ chỉ lớp shared.
- 2026-12-02 W1a bổ sung (phiên chính yêu cầu): `ContextItem.kind_manual = 20` trong `context.proto`, TS gen lại, `ContextGrpcService` map từ cột `kind_manual`. buf lint 0, tsc admin 0, build 0 lỗi, CodeGate 0.
- Review W3: PASS. Phiên chính sửa lỗ quyền có từ trước: `McpSessions.WorkspaceAsync` với key gắn workspace nay kiểm lại `workspace.read` (người bị xoá khỏi workspace không còn đọc ngữ cảnh/tool qua `/mcp`). BACKLOG: cắt độ dài uri/name trong lỗi `McpResources.cs:37`/`McpPrompts.cs:36`; dọn dữ liệu kịch bản `RunScenarios.McpContext.cs:27`, `GrpcScenarios.Context.cs:150`; `prompts/get` tải lại 500 skill.
- Phiên chính: UI gửi lại loại khi `kindManual` (mở-lưu và Khôi phục giữ loại nhập tay).
- 2026-12-02 W1c PASS: `ContextRunSource` thật (D12, D13 đọc qua `ContextSettingsCache`, D15, D16, D19) + `ContextBudget`, `ContextBlocks`, `ContextRelevance` + 4 SQL `ContextRun/` + 8 kịch bản. Build 0 lỗi, CodeGate 0; scenarios `--pg` (PG 55463, embedding giả bag-of-words 18163) 207/208, 8/8 `knowledge_context_run_*`/`knowledge_context_chat_receives_context` PASS (đã gộp W1a + W2 trên cây chung); FAIL duy nhất `mcp_context_resources_list_read` của W3 đang làm. Đột biến bỏ phần chừa chỗ `(+n more…)` ⇒ `knowledge_context_run_general_budget` FAIL (kịch bản bắt được).
- DEVIATION W1c: kịch bản dùng tên MCP server duy nhất (`docs-<hex>`, `a-docs-<hex>`, `b-docs-<hex>`) thay cho `docs`/`a-docs`/`b-docs` vì pack chung áp cả instance và DB kịch bản dùng chung giữa các kịch bản; mỗi kịch bản xoá pack của mình và trả cấu hình về mặc định trong `finally`.
- DEVIATION W1c: SQL nạp tối đa 2000 item mỗi lớp (khối chung) và mỗi server (khối MCP) theo path; `count(*) OVER` giữ n của `(+n more…)` đúng tổng; chọn theo độ liên quan chỉ trong 2000 item đó.
- DEVIATION W1c: dòng mục lục gộp xuống dòng/tab của title, summary thành dấu cách (mỗi item đúng một dòng); câu hỏi cắt 4000 ký tự trước khi nhúng.
- DEVIATION W1c: khối MCP đọc nội dung cắt ở `3 × mcp_tokens` ký tự (đủ để quyết toàn văn: toàn văn chỉ khi mọi item vừa và tổng `Estimate` ≤ ngân sách); toàn văn xếp shared → workspace → personal rồi path, mục lục xếp theo path.
- DEVIATION W1c: ngân sách lớp nhỏ hơn cả dòng `(+n more…)` ⇒ bỏ cả lớp; server không có item hiển thị ⇒ không khối và không thêm `mcp:<server>` vào `Attached`; dựng khối chung lỗi ⇒ không thêm `general` (lần `tool_load` sau thử lại); `RunTouchItems` luôn xoá `stale` kể cả trong 1 giờ.
- Review W1a: bảo mật FAIL 1 (SaveContextItem lộ item tồn tại), dữ liệu PASS; giao W1a sửa lỗi chặn + 10 điểm rẻ. BACKLOG: race cache cấu hình ghi đè sau Invalidate (bộ đếm thế hệ); title không có cờ nhập tay (sửa nội dung làm title nhập tay quay về tự sinh).
- Phiên chính: `mcp_context_resources_list_read` đổi kỳ vọng — key gắn workspace mà người dùng không còn `workspace.read` bị từ chối (theo bản vá McpSessions).
- 2026-12-02 W1a sửa theo review: `SaveContextItem` kiểm quyền pack của item trước khi so `pack_id` (không đọc được ⇒ NOT_FOUND); regex tên pack/MCP server `\z`; title/summary nhập tay cấm ký tự điều khiển, tự sinh thì làm phẳng; `query`/`question` ≤ 2000 ký tự; cắt không tách cặp surrogate; bỏ BOM trước frontmatter; tóm tắt tự sinh ≤ 2000; claim lại `processing` quá hạn tăng `embed_attempts`, lượt cuối ⇒ `failed`; khoá advisory (lớp, ws, chủ) + unique violation ⇒ `KNOWLEDGE_CONTEXT_NAME_TAKEN`; xoá chunk bằng câu riêng sau UPDATE (`ContextDeleteChunks`, `ContextDeletePackChunks`); chỉ đổi cờ manual ⇒ `ContextSetFlags`, không tăng version. Build 0, CodeGate 0, scenarios `--pg` 208/208 (26 `knowledge_context_*` + `mcp_context_*` PASS, embedding giả); claim hết hạn kiểm tay bằng psql.
- 2026-12-02 W1c sửa theo review: `RunMcpItems` chỉ trả content khi tổng `char_length` của server ≤ 3 × `mcp_tokens` (cột `whole`), ngược lại chỉ cột mục lục; `Flat` thay mọi ký tự điều khiển và U+2028/U+2029 bằng dấu cách; `ContextRelevance` nhớ lỗi đọc khoảng cách trong lượt. Build 0 lỗi, CodeGate 0, scenarios `--pg` (PG 55463, embedding giả) 208/208, 8/8 kịch bản W1c PASS.
- 2026-12-02 Lượt stack chung PASS: build 0 lỗi/0 cảnh báo, CodeGate 0, buf lint, i18n, strip-comments, tsc admin+chat, vite; AOT publish 0 `IL[0-9]{4}`, lock khôi phục; scenarios `--pg` (PG 55432, embedding giả bag-of-words) 208/208; dữ liệu thật trên server AOT với bge-m3 qua tunnel SSH, `GraphMaxCalls=0`, LLM trỏ cổng 9: `knowledge_context_folder_real_stack` + `knowledge_push_folder_real_stack` PASS, 40/40; UI tab Ngữ cảnh 1440 px và 390 px (tạo pack OK, không cuộn ngang). Dọn sạch container, server, tunnel, proxy.
- DEVIATION 2026-12-02 lượt stack: `Tabs` dùng chung (`web/packages/ui/src/index.tsx`) thêm `overflow-x-auto` + `shrink-0 whitespace-nowrap` vì 6 tab ở 390 px bị xuống dòng; ngoài Ownership, sửa 2 class, mọi trang dùng `Tabs` hưởng lợi.
- 2026-12-02 Review toàn diff (mối nối) PASS, không lỗi chặn: phân vùng đọc, connector ↔ pack, vòng đời, replay/resume, proto ↔ C# ↔ TS, luật repo.
- BACKLOG (review toàn diff): `ReplayRun` chép `AttachedContexts`/`LoadedTools` của bản cuối dù `Messages` bị cắt ⇒ replay trước `tool_load` mất khối MCP (cùng kiểu với `LoadedTools` có sẵn).
- BACKLOG (review toàn diff, có từ trước): `RunAccess` cho người có `run.read`/`agent.write` đọc run của người khác ⇒ thấy mục lục/toàn văn item cá nhân trong system message; replay do người khác kích hoạt chạy với scope chủ run. Cùng hở với tri thức private GĐ3; cần quyết định riêng.
- BACKLOG (review toàn diff): số `connectors` của pack chung đếm connector mọi workspace (lộ số đếm, không lộ dữ liệu).
- BACKLOG (review toàn diff): run suspended trước nâng cấp, resume rồi `tool_load` lần đầu nhận khối `general` trong kết quả tool (một lần, vô hại).

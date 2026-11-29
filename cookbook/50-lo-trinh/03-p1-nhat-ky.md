# 50/03 — Nhật ký P1

> Kế hoạch đợt ở [50/01](01-lo-trinh.md). Mỗi đợt xong ghi: làm gì, kiểm chứng bằng gì, lệch gì so với thiết kế.

## Trạng thái đợt

| Đợt | Trạng thái |
|---|---|
| 1.1 Lõi | **Xong** (2026-11-25) |
| 1.2 Dữ liệu & danh tính | **Xong** (2026-11-25) |
| 1.2b Đăng nhập phiên | **Xong** (2026-11-25) |
| 1.3 Provider + BYOK + decision model | **Xong** (2026-11-25) |
| 1.4 Agent & tool | **Xong** (2026-11-25) |
| 1.5 Governance & run | **Xong** (2026-11-26) — hàng đợi `runs.queue` (`SKIP LOCKED`), replay từ bước, trace từ sự kiện |
| 1.6 Kênh chat proto | **Xong** (2026-11-25) — trừ `OpenSession` (widget, P3) |
| 1.7 MAF adapter | **Xong** (2026-11-26) — trong tiến trình + MAF runner (C-30) |
| 1.8 DevTools | **Xong** (2026-11-26) — 17/17 màn hình + Hạ tầng; S-06 môi trường dev/prod (C-33) |
| 1.9 Chatbox UI | **Gần xong** (2026-11-26) — chat, đính kèm, Key của tôi, 👍/👎, suy luận/tool lưu lại, token từng lượt, bảng Context + compact (C-32), i18n EN, chọn model theo lượt / tạo lại, tiêu đề do model, chấm chờ duyệt, ⌘K, trích nguồn |
| 1.10 Eval tối thiểu | **Xong** (2026-11-26) — module evals, 👎 → case, bộ mẫu 10 case đạt 10/10 trên qwen3:8b |

## 1.1 Lõi — 2026-11-25

**Làm:**
- `Copilot.Harness.Abstractions`: sự kiện run (`RunStarted`, `StepStarted`, `TextDelta`, `ToolCallStarted/Arguments/Completed`, `ApprovalRequested/Resolved`, `ClientToolRequested`, `RunSuspended`, `RunFinished`, `RunFailed`); `RunRequest`/`ResumeRequest` (`ApprovalDecision` cho phép sửa args, `ClientToolResult`); `IToolMiddleware` (quyết định `Allow/Deny/RequireApproval`, cái đầu tiên khác Allow theo `Order` thắng); `IRunMiddleware` (chặn trước run); `RunCheckpoint` + `IRunStore`; `AgentDefinition` + `IAgentCatalog`; `ITemplateRenderer`; `ToolMetadata` (`copilot.side_effect` trong `AIFunction.AdditionalProperties`).
- `Copilot.Harness`: `AgentLoop` **tự điều khiển vòng gọi tool** (không dùng `FunctionInvokingChatClient` — cần dừng giữa chừng): stream model → gom tool call → middleware quyết định → chạy / từ chối / chờ duyệt / chờ client → checkpoint → tiếp hoặc dừng; `ResumeAsync` áp quyết định duyệt + kết quả tool client rồi chạy tiếp; giới hạn `MaxSteps`, timeout tool; kết quả mọi tool call của một bước gộp vào **một** message `tool`. `CheckpointJson` (source-gen + resolver của MEAI cho `ChatMessage`/`AIContent`), `InMemoryRunStore` lưu dạng JSON (mỗi lần lưu là một lần thử serialize), `InMemoryAgentCatalog` (`key` / `key@version`), `ToolCatalog` (tên hoặc glob `prefix_*`), `TemplateRenderer` (C-12).
- `Copilot.Harness.Testing`: `ScriptedChatClient`. `tools/Copilot.Scenarios`: 16 kịch bản nghiệm thu, publish AOT được.
- Server: provider bỏ `UseFunctionInvocation`; đăng ký `AgentLoop`; proto thêm `RunSuspended` (thay đổi bổ sung, `buf breaking` đạt); `EventMapper` map đủ sự kiện mới.

**Kiểm chứng:**
- `copilot-scenarios` **16/16** cả JIT lẫn **bản AOT**: chỉ chữ, tool đọc, duyệt → chạy, từ chối → không chạy, người duyệt sửa args, tool bị cấm, tool client khứ hồi, 2 tool song song → 1 message tool, **resume bằng một `AgentLoop` mới từ checkpoint JSON** (mô phỏng khởi động lại), `max_steps`, timeout tool (< 3 s với giới hạn 1 s), lỗi provider, agent không tồn tại, resume run không chờ, cú pháp template, **render đủ 23 template của agentic-assistant** (kèm partial `base/*`, `domain/*`).
- Server AOT 0 cảnh báo; trang thử với Ollama: 2 tool chạy qua vòng lặp mới, kết thúc `completed`.
- Gate 0 vi phạm.

**Lỗi bắt được nhờ kịch bản:** checkpoint lưu **trước** khi tăng `Seq` cho sự kiện dừng/kết thúc → sau resume số thứ tự bị trùng (7 → 7). Đã sửa ở `SuspendAsync`, `FinishAsync`, `FailAsync`.

**Lệch so với thiết kế (đã sửa tài liệu):**
- Tên tool không được có dấu chấm (OpenAI chỉ nhận `^[a-zA-Z0-9_-]+$`) → quy ước `ticket_update`, glob `ticket_*`, tool plugin `<plugin>__<tool>` ([20/07](../20-kien-truc/07-quy-uoc.md)).
- Renderer không escape HTML (Handlebars mặc định có) — đầu ra là prompt, không phải markup.
- Mục "Tool pack" ở 20/03 còn ví dụ `Copilot.Tools.*` chưa tồn tại — giữ làm hướng, chưa tạo.

**Chưa làm trong 1.1 (chuyển đợt sau):** tool call song song thật (hiện chạy tuần tự), `IContextProvider` (memory, P2), kill-switch thật (1.5), `ValidateOnBuild` DI lúc khởi động (1.2).

## 1.2 Dữ liệu & danh tính — 2026-11-25

**Làm:**
- Migration `db/platform` (outbox, hàng đợi việc nền) và `db/iam` (users, workspaces, members, api_keys, embed_keys; token chỉ lưu HMAC + `hint`).
- CQRS: bộ sinh mã của t-platform sinh **một mediator mỗi assembly** — không hợp với mỗi module một project. Đổi sang: mỗi module sinh `GeneratedDispatcher : IRequestDispatcher` + `AddGeneratedHandlers()`, framework có **một `Mediator` chung** hỏi lần lượt từng dispatcher. `RequestContext` mang thêm `Access` (kiểu truy cập khai bằng `[Access]`).
- Module **Identity** (Kernel): `ICurrentUser`/`CurrentUser`; behavior theo thứ tự **Access → Authorization → UnitOfWork** (Access kiểm `Anonymous/Internal/InstanceAdmin/Authenticated`; Authorization kiểm quyền theo vai trò `owner/admin/builder/approver/viewer` trong workspace; key giới hạn workspace không vượt ra ngoài); lệnh `BootstrapInstance` (chỉ system), `CreateUser` (instance admin), `CreateWorkspace`, `SetMemberRole`, `CreateApiKey` (tuỳ chọn giới hạn một workspace), `RevokeApiKey`, `CreateEmbedKey` (agent, origin cho phép, hạn mức/phút), `RevokeEmbedKey`; truy vấn `GetMe`, `ListApiKeys`, `ListEmbedKeys`; `ApiKeyAuthenticator` (`Bearer cpk_…`). SQL trong `Sql/Iam/*.sql`, kiểu sinh mã.
- `Copilot.Data.AddCopilotData()`; `ScriptRunner.PendingAsync`.
- Channel Connect: `identity.proto` + `IdentityGrpcService`; `BearerAuthenticationMiddleware`; `ErrorInterceptor` đổi `AppException` → gRPC status + trailer `x-error-reason`, `x-error-field-*`.
- Server: `ValidateOnBuild` + `ValidateScopes` (DI sai là không khởi động); cấu hình `ConnectionStrings:Copilot`, `Security:TokenPepper` (bản dev trong `appsettings.Development.json`, production phải đặt qua biến môi trường).
- `tools/Copilot.Cli` (AOT): `copilot db apply|status`, `copilot admin bootstrap`. `deploy/dev/docker-compose.yml`: Postgres 17 + pgvector ở `127.0.0.1:55432`.

**Kiểm chứng:** `copilot-scenarios` **32/32** = 16 lõi + 12 Identity trên Postgres thật (database tạm mỗi lần chạy, tự xoá) + 4 đầu-cuối qua gRPC-Web với server AOT: migration áp một lần; bootstrap lần hai bị chặn; token không có dạng rõ trong DB; gọi ẩn danh / key lạ → Unauthenticated; viewer và người ngoài bị chặn; key giới hạn workspace không chạm workspace khác và không tạo được workspace; key thu hồi hết hiệu lực; kiểm tra đầu vào trả đúng trường lỗi; lệnh nội bộ chỉ cho system; lệnh lỗi không để lại dữ liệu dở. **Thử phá có chủ đích:** bỏ `AuthorizationBehavior` → 3 kịch bản đỏ ngay (đã khôi phục).

**Lỗi bắt được:** (1) dùng `DateTimeOffset.UtcNow` trong mã kịch bản — analyzer cấm, đổi sang `IClock`. (2) Trailer gRPC chỉ nhận ASCII; thông báo lỗi có "–" làm server ném lỗi, client nhận `Unknown` → percent-encode giá trị `x-error-field-*`.

**Chưa làm / lệch:** đăng nhập bằng mật khẩu/cookie và OIDC để đợt DevTools (1.8); `OpenSession` đổi embed key → token phiên để 1.6; `ChatService` vẫn mở ẩn danh (siết ở 1.6); bảng `platform.outbox`/`jobs` đã có nhưng dispatcher chưa chạy (cần khi có sự kiện đầu tiên); audit (`gov.audit`) để 1.5.

## DevTools: Sessions và trang run làm lại; chi phí tiền (C-34); ⌘K — 2026-11-26

**Bối cảnh:** người dùng thấy Sessions và trang chi tiết run vẫn rối và xấu; làm tiếp các việc còn lại của P1.

**Làm:**
- **Sessions:**
  - bảng gọn với cột thẳng hàng: hội thoại (tiêu đề; dưới là câu hỏi, hoặc lỗi màu đỏ), người dùng, model và agent, token và chi phí, thời lượng, cập nhật;
  - bộ lọc trạng thái dạng tab gạch chân (ẩn trạng thái không có run);
  - nút Dừng / Chạy tiếp chỉ hiện khi rê chuột.
- **Trang run:**
  - đầu trang gọn: đường về Sessions, tiêu đề, trạng thái, một dòng người hỏi · agent · model · môi trường · lúc nào;
  - 5 ô số liệu: token vào, token ra, chi phí, thời lượng, số lần gọi model · tool;
  - bên trái là hội thoại kiểu chat: câu hỏi, suy luận gập lại, tool kèm tham số và kết quả, câu trả lời dạng Markdown;
  - bên phải là các tab "Các bước" (mặc định, có replay), "Sơ đồ", "Sự kiện".
- **Sửa lỗi:** ở màn hình hẹp hơn `lg`, các khung "fill" chồng lên nhau, vì lưới bị ép `flex-1`. Nay chỉ ép từ `lg` trở lên.
- **Chi phí (C-34):**
  - giá model trong Providers;
  - `ByokChatClient` tính micro-USD cho từng lần gọi; `StepFinished.CostMicros`, `runs.runs.cost_micros`;
  - hiện ở Usage (số tổng và cột), Sessions, trang run, footer Chatbox.
- **⌘K trong DevTools:** nhảy tới mọi trang, hoặc tìm run theo câu hỏi / tiêu đề / model / lỗi; có nút "Tìm nhanh" ở thanh bên.
- **`SplitPane`** (`@copilot/ui`):
  - hai cột có thanh kéo ở giữa; dùng được phím ← → (Home hoặc nhấp đúp để về mặc định); nhớ tỉ lệ theo từng trang; màn hình hẹp thì xếp dọc;
  - trang run chia 50/50, Playground 70/30, Policies 65/35;
  - sơ đồ tuần tự co giãn theo khung, không còn thanh cuộn ngang.
- **Bảng Sessions co theo độ rộng:** cột token hiện từ `md`, người dùng từ `lg`, model và thời lượng từ `xl`; khi hẹp thì người dùng và model hiện dưới tiêu đề.

**Kiểm chứng:** 120/120.
- Kịch bản mới `model_price_costs_each_call`: giá âm bị từ chối; 10 token vào × 2,5 + 3 token ra × 10 = 55 micro-USD; model không có giá thì không có chi phí.
- `chat_insights_usage_and_tools` kiểm chi phí cộng dồn vào run (1 200 micro-USD).

## DevTools: Sessions dễ đọc, bố cục đầy chiều cao — 2026-11-26

**Bối cảnh:** người dùng phản ánh hai điều:
- Sessions toàn ID;
- các trang không lấp đầy chiều cao, các khung lệch nhau (ví dụ Playground).

**Làm:**
- **`RunSummary` có thêm** `environment`, `title` (tiêu đề hội thoại), `question` (câu hỏi của lượt, hoặc câu hỏi đầu trong checkpoint khi run không thuộc hội thoại nào), `model` (lần gọi cuối), `error` (`RunFailed`).
  - Lấy bằng join trong schema `runs`.
  - Tên người dùng tra ở UI qua `ListMembers`, vì luật CPSQL020 không cho SQL của runs đọc `iam`.
- **Sessions:** danh sách gom theo ngày; mỗi run hiện:
  - avatar và tên người hỏi, chấm trạng thái;
  - tiêu đề và câu hỏi, lỗi màu đỏ;
  - agent ("Chuyên gia" thay cho `auto`), model, môi trường, token, thời gian chạy.
  - Bộ lọc trạng thái dạng nút có đếm số, lọc theo môi trường, tìm theo nội dung.
- **SessionView:** tiêu đề là tiêu đề hoặc câu hỏi; dòng mô tả dễ đọc; ID chỉ còn là chú thích nhỏ.
- **Overview:** "Run gần đây" dùng chung `RunItem` với Sessions (`runView.tsx`).
- **Bố cục:**
  - `main` của DevTools là cột flex;
  - `Card fill` giãn hết chiều cao còn lại (tối thiểu 420px), nội dung cuộn bên trong;
  - trang hai cột dùng lưới `lg:grid-rows-[minmax(0,1fr)]` nên hai cột cao bằng nhau.
  - Áp cho Playground (khung hội thoại giãn đầy, ô nhập luôn ở đáy, tự cuộn xuống), SessionView, Policies (ô soạn YAML giãn đầy), Decision, Members, Agents (templates), Sessions, Approvals, Audit, Overview, Kill-switch, Usage, Providers, Tools, Evals, Knowledge.

**Kiểm chứng:** 119/119. `chat_model_title_and_waiting_dot` kiểm thêm: run trong hội thoại có `title` / `question` / `environment`; run ngoài hội thoại lấy câu hỏi từ checkpoint (jsonpath). Đã xem trên trình duyệt từng trang.

## 1.8 (tiếp): S-06 Môi trường dev / prod — 2026-11-26 (C-33)

**Làm:**
- **Harness:** `RunEnvironment`, `IRunEnvironments`, `IPolicyVersions`. `RunRequest` / `RunCheckpoint` / `ToolCallContext` mang `Environment`. `AgentLoop`:
  - ghim version agent, ghim template (overload mới của `IAgentCatalog.GetAsync`);
  - áp giới hạn, lấy model theo tier;
  - cho prompt đọc `{{env.name}}` và `{{env.flags.*}}`.
- **Agents:**
  - migration `agents/202611262200_environments`; `DbRunEnvironments` (cache 5 s);
  - `GetEnvironments` (ghim + giá trị đang hiệu lực + các version ghim được);
  - `SaveEnvironment` (kiểm version agent đã publish, template tồn tại, policy ≤ bản mới nhất, giới hạn hợp lệ, tối đa 50 cờ);
  - `PromoteEnvironment`.
- **Governance:** policy theo version môi trường ghim (`PolicyAt`); `GovernanceReader` cài `IPolicyVersions`.
- **Runs:**
  - cột `runs.runs.environment` (migration `runs/202611262210_run_environment`);
  - `BudgetRunMiddleware` (`ENV_BUDGET_EXCEEDED`).
  - Chatbox chạy prod, Evals chạy dev; `StreamRequest.environment` cho Playground.
- **DevTools:**
  - trang **Môi trường**: hai cột dev / prod, chấm vàng ở những mục hai bên khác nhau;
  - nút "Thăng cấp dev → prod" mở bảng liệt kê từng thay đổi và hỏi xác nhận;
  - Playground chọn được dev / prod.

**Kiểm chứng:** 119/119. Hai kịch bản mới:
- `environments_pin_promote`:
  - builder sửa được dev, không sửa được prod và không thăng cấp được; viewer không sửa được gì;
  - ghim version chưa publish và tên môi trường lạ bị từ chối;
  - run dev dùng v1 và cờ `beta=on`, run prod dùng v2;
  - admin thăng cấp → prod ghim v1, max steps 3, policy v3, và run prod chuyển sang v1;
  - giá trị hiệu lực = các mục đã ghim + bản mới nhất cho phần còn lại.
- `environment_daily_budget`: prod vượt ngân sách bị chặn; dev có ngân sách riêng; không đặt ngân sách thì không giới hạn.

**Chưa làm:** staging; lịch sử thăng cấp và quay lại bản trước; chi phí bằng tiền (chưa có bảng giá model).

## 1.9 (tiếp): chọn model theo lượt, tiêu đề do model đặt, chấm chờ duyệt, ⌘K, trích nguồn — 2026-11-26

**Làm:**
- **Chọn model theo lượt:**
  - `ProviderScope.Model`; `FindCandidates` nhận `@model`, chỉ lấy các key có model đó, ở bất kỳ tier nào.
  - `RunRequest` và `RunCheckpoint.Model` giữ lựa chọn khi resume và replay.
  - Proto: `StreamRequest.model`, `RegenerateRequest.model`; `ProvidersService.ListMyModels` liệt kê model của key cá nhân, workspace, instance theo chính sách BYOK.
  - Chatbox: chip model ở ô nhập (nhớ lựa chọn), menu "Tạo lại với…" cạnh nút tạo lại.
- **Tiêu đề do model đặt:** `ThreadTitler`, bật bằng `Chat:ModelTitles`. Sau câu trả lời đầu tiên, gọi model tier `cheap` bằng key của người dùng. `AutoTitle` chỉ thay tiêu đề lấy từ tin nhắn đầu, một lần, và không đè tên người dùng đã đổi.
- **Chấm chờ duyệt:** `ThreadRow.Waiting` (có run `suspended`) → chấm vàng ở thanh bên. Index `runs.thread_runs (thread_id)`.
- **⌘K / Ctrl+K:** tạo hội thoại mới hoặc tìm và nhảy tới hội thoại; điều khiển bằng bàn phím.
- **Trích nguồn:** `[n]` khớp kết quả `knowledge_search` của cùng lượt thành chip; rê chuột thấy nguồn và đoạn trích.

**Kiểm chứng:** 117/117. Kịch bản mới `chat_model_title_and_waiting_dot`:
- tiêu đề được làm sạch (bỏ `<think>`, ngoặc kép, dấu chấm cuối); lần đặt thứ hai không đè;
- thread có run chờ client tool hiện `Waiting`;
- model chọn cho lượt đi tới `ProviderScope.Model`.

## Chatbox: lượt rõ ràng, token, context, compact; cổng i18n — 2026-11-26 (C-32)

**Bối cảnh:** người dùng (lấy Claude làm thước đo) phản ánh bốn điều:
- khó phân biệt các lượt;
- suy luận và tool biến mất sau khi trả lời;
- không biết token và context đang dùng;
- thiếu compact.

Cùng lúc phát hiện thêm: Ollama 0.9.6 mặc định chỉ có 4096 token context, và còn chuỗi giao diện chưa dịch.

**Làm:**
- **BE:**
  - `StepFinished` mang số ký tự của yêu cầu theo phần (`ContextSize`).
  - `GetThreadInsights` trả usage từng lượt, phần tách của lần gọi cuối, suy luận và tool call của từng lượt (dựng lại từ log sự kiện), các compact và cửa sổ context theo model.
  - `CompactThread` cộng với `CompactionWorker` / `ThreadSummarizer`; compact tự động ở 80% cửa sổ.
  - Lịch sử gửi model thay phần đã compact bằng `system: bản tóm tắt`.
  - Migration `runs/202611262000_compactions`.
- **Infra:** Ollama `OLLAMA_CONTEXT_LENGTH=16384`, flash attention, KV cache `q8_0` (RTX 3060 12 GB).
- **Chatbox:**
  - Mỗi lượt cách nhau bằng đường kẻ. Câu trả lời có avatar, tên Copilot, model và giờ.
  - Suy luận và tool (tham số, kết quả, trạng thái duyệt) gập lại nhưng không mất sau khi tải lại.
  - Mỗi câu trả lời có dòng token vào/ra, số lần gọi model, số tool và thời gian; lượt đang chạy cập nhật trực tiếp.
  - Vòng % context ở thanh đầu mở bảng Context kiểu Claude: đã dùng / cửa sổ; thanh phân bổ system / tool / tóm tắt / tin nhắn, dự phòng tự tóm tắt, còn trống; tổng của hội thoại; nút tóm tắt kèm hướng dẫn; lịch sử compact.
  - `/compact` gõ trong ô nhập.
  - Mốc compact giữa hội thoại: mở xem được bản tóm tắt, các tin nhắn đã bị tóm tắt hiện mờ.
  - Ô nhập tự giãn tới 12 dòng (trước đây kẹt 1 dòng với thanh cuộn); dòng dưới ô nhập báo context và còn bao nhiêu % trước khi tự tóm tắt.
- **i18n:**
  - `web/scripts/i18n-check.mjs` chạy trong `deploy/node/build.sh`: mọi `t()` phải có bản EN; chữ tiếng Việt ngoài `t()` (kể cả không dấu như "Token theo agent", "Xoay", "Ghim") phải là khoá có trong từ điển.
  - Sửa 15 chuỗi sót: DataFlow, SessionFlow, Knowledge, Agents, Providers, Usage, Trace, Sheet, Sidebar.

**Kiểm chứng:** 116/116, thêm hai kịch bản:
- `chat_compaction_replaces_history`:
  - compact thứ hai khi bản trước còn mở bị từ chối; người khác không compact được;
  - prompt tóm tắt có tin nhắn và hướng dẫn; bỏ thẻ `<think>`;
  - lượt sau chỉ gửi `[system, system: tóm tắt, câu hỏi mới]`; phần tách ký tự đúng.
- `chat_insights_usage_and_tools`:
  - usage 2 lần gọi, tool giữ tham số và kết quả;
  - 30k/32k token tự xếp compact `auto`; người khác không đọc được;
  - cửa sổ theo tiền tố và ngưỡng 75% đúng biên.

Trên UI thật (DeepSeek BYOK), hội thoại "phụ cấp công tác":
- sau khi tải lại vẫn thấy suy luận và 4 tool; dòng "4.2K in · 701 out · 3 model calls · 4 tools · 5.2s"; vòng context 2% của 131K;
- lượt mới hiện suy luận và tool trực tiếp;
- `/compact giữ các con số` → mốc "Compacted 4 messages · 584 → 441 tokens", tin nhắn cũ mờ;
- câu hỏi tiếp theo cần ngữ cảnh cũ: model trả lời đúng ("Giám đốc Bình duyệt…") từ bản tóm tắt;
- bảng Context tách system 660 / tool 916 / tóm tắt 421 / tin nhắn 113 token.

Ollama trên infra được tạo lại với `OLLAMA_CONTEXT_LENGTH=16384`.

**Lỗi không tải được file do tool tạo (sửa cùng đợt):**
- Nguyên nhân: tool `report_create` trả đúng `url: /files/<id>`, nhưng DeepSeek viết link `[tên](<id>)`. Trình duyệt hiểu id trần là đường dẫn tương đối → `/chat/t/<id>`.
- Sửa ba lớp:
  - Markdown chuẩn hoá link và ảnh dạng `<id>`, `files/<id>`, `file:<id>` thành `/files/<id>`;
  - dưới mỗi câu trả lời có khối "Tệp đã tạo" lấy từ `files[]` trong kết quả tool (ảnh có xem trước), không phụ thuộc link model viết;
  - prompt `expert` yêu cầu chép nguyên `url` và nhúng ảnh bằng `![…](/files/<id>)`.
- Kiểm trên đúng hội thoại lỗi: cả hai file (`.docx`, `.png`) trả 200.

## Tri thức (vector + graph), sửa DevTools, luồng dữ liệu — 2026-11-26 (C-31)

**Làm:**
- **Postgres infra** có Apache AGE: ảnh `copilot/postgres:age` (`pgvector:pg17` + AGE PG17 1.6 build từ mã nguồn), `session_preload_libraries=age`; dữ liệu cũ giữ nguyên.
- **Module `knowledge`**: nguồn (workspace / file chat theo thread) → trích text → chunk → bge-m3 (1024, HNSW cosine) → model rút thực thể/quan hệ → graph AGE `kgraph`; worker nền `SKIP LOCKED`; plugin `knowledge_search` (vector + 1 bước đồ thị, trích `[n]`); file đính kèm chat được nạp tự động, chỉ tra được trong hội thoại đó.
- **DevTools**: Tri thức (nguồn + tiến độ, chunk + vector, tìm thử, đồ thị lực), Dòng dữ liệu (`GetFlowStats`: queue, run, model call + token, tool theo dịch vụ, tri thức, file — đường có hoạt động thì chạy), Session → Luồng (sơ đồ tuần tự trực tiếp), Infra có kiểm sandbox / vision / embedding / MAF runner / pgvector / AGE, Tools có plugin, Agents có agent trong mã + template `expert` mặc định/ghi đè.
- **Sửa lỗi DevTools**: không chuyển được ngôn ngữ (ngôn ngữ hồ sơ bị áp lại mỗi lần render lại; nay áp một lần mỗi lần tải trang và công tắc VI/EN lưu vào hồ sơ); nhãn nhóm bị khoá một ngôn ngữ (hằng số cấp module); Sheet bị kẹt trong thanh bên (portal).

**Lỗi tìm thấy khi chạy thật (đã sửa):** AGE tạo schema trùng tên graph (graph `knowledge` đụng schema `knowledge` → `kgraph`, tên ≥ 3 ký tự); toán tử AGE cần `ag_catalog` trong `search_path` (`DataSources.Graph`); `NOT (e)-[]-()` không được AGE hỗ trợ; Npgsql slim không đọc `agtype` (ép `::text`); trình tạo CQRS gọi `Pipeline.Run` không định danh đầy đủ → namespace `Pipeline` của module làm hỏng build (đổi `Ingestion`; nên sửa generator); rút thực thể trả rỗng vì model suy nghĩ hết ngân sách token (qwen3 cần `/no_think`; người dùng có key DeepSeek riêng → `reasoning_effort=none`).

**Vẽ lại Dòng dữ liệu + làm nhẹ DevTools:** bản đầu bị chê → vẽ theo kiểu board Monitoring của `agentic` (bo mạch: chip có chân, đường đồng Manhattan bo góc, màu theo tải xám → xanh → tím → cam → vàng) nhưng không dùng thư viện đồ thị: một SVG tĩnh (memo, chỉ vẽ lại khi số liệu đổi) + một canvas cho hạt, `requestAnimationFrame` chỉ chạy khi còn hạt, không sinh hạt khi tab ẩn, tối đa 80 hạt. Hạt = phần tăng thật giữa hai lần đọc `GetFlowStats` (5 s). Đường dày ở cột phải có làn riêng (`mid`), nhãn hiện thành huy hiệu trên chip đích. Mọi trang trừ Tổng quan tải lười: bundle đầu 610 → 308 KB (gzip 186 → 99 KB), trang Dòng dữ liệu 12 KB. Index `runs.events (type, at)` cho truy vấn đếm theo loại sự kiện.

**Kiểm chứng:** 114/114 (thêm `knowledge_ingest_search_graph_delete` và `knowledge_thread_attachments_stay_in_thread` trên Postgres + AGE + bge-m3 thật). Trên UI: nạp `quy-che-cong-tac-phi.md` → 1 chunk, 8 thực thể, 7 quan hệ; hỏi trong Chatbox "đi công tác nước ngoài được phụ cấp bao nhiêu và ai duyệt?" → chuyên gia gọi `knowledge_search`, trả đúng (60 USD/ngày, Giám đốc Bình) và trích `[1]`; Luồng và Dòng dữ liệu hiện đúng lượt đó; đổi EN rồi tải lại vẫn EN.

## 1.7 MAF runner — 2026-11-26 (C-30)

**Làm:**
- `copilot.plugin.v1` mở rộng (không phá): `RunAgentRequest.call_token/input_json/session_json/tools`, `RunAgentResponse.update_json`, `CallHostModelRequest.messages_json/tools`, `ToolDeclaration`.
- Host (module maf): `RemoteAIAgent`, `RemoteSession`, `RunnerCallbacks` (token theo lượt), `PluginHostCore` + `PluginHostGrpcService`, `GrpcMafRunnerClient` (gRPC-Web), `RunnerAgentLoader`; `MafRegistry` thêm được agent lúc chạy.
- SDK: `RunnerCore`, `HostChatClient`, `HostFunction`, `MeaiJson` (bỏ `AgentRequestMessageSourceAttribution` khi lên dây), `[CopilotAgent]`.
- Runner `src/Hosts/Copilot.MafRunner` (JIT) + mẫu `samples/Copilot.MafAgents.Samples` (agent `briefing`, Handlebars.Net); ảnh `copilot/maf-runner`, dịch vụ `maf-runner` trong compose.
- Sửa lỗi thật tìm được: id duyệt MAF lấy thẳng `RequestId` của model → hai run trùng id thì duyệt sau bị `ON CONFLICT DO NOTHING` nuốt; nay `runId/requestId`.

**Kiểm chứng:** 112/112 — 6 kịch bản `maf_*` chạy lại nguyên vẹn qua runner loopback (`maf_runner_*`: văn bản + tool + BYOK scope, duyệt sửa tham số rồi resume, từ chối tới model, policy deny, kill-switch, lượt chat trong thread).

## Rà soát MAF, template snapshot, hồ sơ, đa ngôn ngữ — 2026-11-26 (C-29)

**Làm:**
- **Rà soát MAF** theo tài liệu Microsoft (C#): `10-khao-sat/05-ra-soat-maf.md`. Khớp: tạo agent, chạy stream, duyệt tool (`ApprovalRequiredAIFunction` → `ToolApprovalRequestContent` → `CreateResponse`), middleware IChatClient. Lệch: session dựng tay bằng khoá nội bộ thay vì `ChatHistoryProvider`; chưa có OpenTelemetry; chưa dùng `AIContextProvider`. 1.28 là bản mới nhất.
- **Template:** prompt chuyên gia thành template `expert` sửa được theo workspace; snapshot `RunCheckpoint.Prompt` (template + partial@version) và `RunCheckpoint.Profile` khi run bắt đầu.
- **Hồ sơ** (`UpdateProfile`, `ListMySessions`, `RevokeMySession`; migration `iam/202611261400_profile`): Chatbox → avatar ở thanh bên mở trang Tài khoản: thẻ danh tính (ảnh, tên, chức danh, email, workspace/vai trò, ngày tham gia), tab Hồ sơ (ảnh, tên, chức danh, ngôn ngữ, múi giờ), Cá nhân hoá (hướng dẫn cho chuyên gia, 4000 ký tự), Bảo mật (đổi mật khẩu, thiết bị đăng nhập + đăng xuất từng thiết bị), Key của tôi, Đăng xuất.
- **Đa ngôn ngữ:** `t()` + từ điển tiếng Anh 320 chuỗi cho Chatbox, DevTools và trang đăng nhập; số/ngày theo ngôn ngữ; công tắc VI/EN ở trang đăng nhập và DevTools; Chatbox lấy ngôn ngữ từ hồ sơ.

**Kiểm chứng:** 106/106 (thêm `prompt_snapshot_survives_template_edit` — sửa template giữa lúc run chờ duyệt, resume vẫn dùng prompt cũ, snapshot ghi expert@3; `profile_update_and_devices` — lưu hồ sơ, từ chối dữ liệu sai, đăng xuất một thiết bị làm phiên đó mất hiệu lực).

**Chưa làm:** đổi session MAF sang `ChatHistoryProvider` (cần đổi API SDK, làm cùng MAF runner); OpenTelemetry (chưa có collector); tập Handlebars mở rộng (`#unless`, `#with`, helper).

## 1.8 (tiếp) + 1.5 (tiếp) — 2026-11-26

**Làm:**
- **`StepFinished`** sau mỗi lần gọi model: token vào/ra, độ trễ, model trả lời (proto mở rộng, không phá tương thích).
- **S-15 Trace** trong trang session: cây bước → lần gọi model (model, token, thời gian, thanh tỉ lệ) → tool call (tham số, kết quả, thời gian, duyệt); tab "Sự kiện" giữ dòng thời gian cũ.
- **Replay** (`RunService.ReplayRun`): run mới chép checkpoint tới trước bước N (các bước của run là `run.Step` câu trả lời assistant cuối), đánh dấu interrupted rồi xếp hàng resume; run gốc và thread không đổi; nút ↻ trên mỗi bước của trace.
- **S-16 Usage** (`RunService.GetUsage`): run, lỗi, token theo ngày/agent/người dùng; thống kê và thanh token theo agent.
- **S-02 trực tiếp** (`RunService.WatchRuns`): server đọc lại danh sách mỗi 2 s, chỉ đẩy run đổi `updated_at`; UI tự nối lại sau lỗi.
- **Hàng đợi run** (`runs.queue`): cả 5 chỗ khởi chạy (chat, tạo lại, duyệt, kết quả tool phía client, resume) ghi job trong giao dịch của lệnh; sau commit node nhận ngay bằng `FOR UPDATE SKIP LOCKED` (không chậm hơn trước); `RunQueuePoller` nhận mỗi 3 s phần còn lại; giới hạn `Runs:MaxConcurrent` (mặc định 4) mỗi node; khởi động lại thì job node đó đang giữ chuyển `failed` (run bị quét thành interrupted như cũ).

**Kiểm chứng:** 104/104 (thêm `run_queue_claims_once` — 3 claimer đồng thời lấy 6 job, không trùng; lượt chat qua hàng đợi xong và job đóng; `run_replay_from_step` — model mới thấy kết quả tool của bước 1, run gốc không đổi, bước không tồn tại bị từ chối).

**Chưa làm:** S-06 môi trường dev/prod; replay đổi model/prompt (hiện dùng model/prompt hiện tại); chi phí tiền (chưa có bảng giá model); `WatchRuns` đẩy qua LISTEN/NOTIFY thay vì đọc lại 2 s.

## 1.9 (tiếp) + 1.10 Eval — 2026-11-26

**Làm:**
- **👍/👎:** `ThreadService.RateMessage` (một phiếu mỗi người mỗi câu trả lời, đổi được, 👎 hỏi lý do); bảng `runs.feedback`.
- **Khối suy luận:** sự kiện `ReasoningDelta` (từ `TextReasoningContent`: DeepSeek `reasoning_content`, thẻ `<think>`) → khối "Suy luận" gập lại trong Chatbox; ghi vào log sự kiện, không vào thread.
- **Module `evals`** (Products): `evals.cases` (tiêu chí xác định: phải có / không được có / tool phải gọi), `evals.runs` (kết quả từng case); chạy nền tuần tự, mỗi case ≤ 5 phút, một lần chạy mỗi workspace; bộ mẫu 10 case cho chuyên gia `auto`.
- **DevTools S-13 Evals:** lần chạy (tự làm mới khi đang chạy, mở xem từng case), bộ case (thêm/sửa/xoá, nạp bộ mẫu), phản hồi 👍/👎 → "Tạo case".

**Kiểm chứng:** kịch bản 102/102 (thêm `chat_feedback_votes`, `eval_runner_checks_criteria` chạy bằng `ScriptedChatClient` — phần CI của 1.10). Trên UI thật: 👎 kèm lý do hiện trong DevTools; nạp bộ mẫu rồi chạy trên qwen3:8b: **10/10 đạt** (cổng ≥ 8), 3–18 s mỗi case.

**Chưa làm:** đổi model khi tạo lại (cần chọn connection/model theo lượt); giao diện tiếng Anh; LLM-as-judge (P2).

## Chuyên gia động, plugin, file, sandbox, vision, DeepSeek — 2026-11-26 (C-28)

**Bối cảnh:** người dùng: chọn agent cố định là hướng sai; cần đính kèm file, xử lý file/ảnh, tạo report, provider DeepSeek.

**Làm:**
- **DeepSeek:** `ProviderType.DeepSeek` + `DeepSeekChatClient` viết tay (SSE): `reasoning_content` ↔ `TextReasoningContent`, gửi lại ở mọi lượt assistant (DeepSeek trả 400 nếu thiếu khi có tools), tool call gom theo index, usage có cache hit; migration mở ràng buộc `provider_type`; preset trong Chatbox/DevTools.
- **Chuyên gia động:** agent mặc định `auto` (`Dynamic`); preload plugin theo từ khoá tin nhắn; meta tool `tool_search`/`tool_load`; `RunCheckpoint.LoadedTools`; prompt liệt kê plugin, dặn sửa tham số và gọi lại khi tool lỗi, chèn link file. Chatbox bỏ ô chọn agent.
- **Module `files`:** bảng `files.files` (bytea ≤ 25 MB), `FilesService.Upload`, `StreamRequest.file_ids` → dòng `📎 … file:<id>` trong tin nhắn, `GET /files/{id}` (chỉ ảnh raster inline, `nosniff`, CSP `sandbox`).
- **Sandbox** `copilot-sandbox` (Python) trên mạng Docker internal 172.31.91.0/24, chỉ thao tác cố định; plugin `files` (đọc, xem bảng, giải nén, chuyển đổi) và `reports` (docx/pdf/xlsx/html/md, biểu đồ png).
- **Vision:** `qwen2.5vl:7b` trên GPU infra; plugin `vision` (mô tả, OCR, detect bbox).
- Chatbox: nút đính kèm, kéo thả, dán ảnh, chip file trong ô soạn và trong tin nhắn (link tải).

**Kiểm chứng:** kịch bản đầy đủ **100/100** trên Postgres thật (qua mạng của node), gồm `chat_attachments_are_private` (thêm `deepseek_reasoning_round_trip`, `expert_loads_tools_in_loop`, `expert_preloads_from_message`, `plugin_tools_match_catalog`). Trên UI thật (localhost, qwen3:8b): đính kèm CSV → `file_table` (sandbox) → `chart_create` → `report_create` docx 53 KB có biểu đồ, link tải hoạt động; đính kèm PNG → `vision_describe` đọc đúng biểu đồ. Sandbox không ra Internet (đã thử).

**Lỗi tìm thấy khi chạy thật (đã sửa, có kịch bản chặn):** tham số `JsonElement` sinh schema `true` → Ollama trả 400 (kịch bản kiểm mọi property là object); `JsonElement?` thiếu trong JSON source-gen → tool sẽ hỏng trong AOT; tham số tuỳ chọn bị coi là bắt buộc (dùng giá trị mặc định trong lambda); model truyền JSON trong chuỗi bằng nháy đơn → đổi sang tham số JSON thật.

**Chưa làm:** nghiên cứu web (hoãn); vision cloud qua BYOK; xoá file và hạn mức dung lượng; qwen3:8b chậm (~35 s/bước).

## Infra Docker + node WireGuard, tự đăng ký, BYOK cá nhân — 2026-11-26 (C-27)

**Bối cảnh:** prod (k3s) mất kết nối → chuyển sang infra Docker trên <infra-host> (Windows 11, RTX 3060) và node chạy ở PC bất kỳ.

**Làm:**
- `deploy/infra`: `wg-hub` (10.90.0.1/16, UDP 51830, `ROUTE_OUT` NAT overlay → mạng infra 172.31.90.0/24), Postgres pgvector pg17, Ollama GPU với `qwen3:8b` + `bge-m3`; `up.sh` (Docker Desktop qua SSH: `DOCKER_CONFIG` riêng, `DOCKER_BUILDKIT=0`), `add-peer.sh`.
- Ảnh `copilot/node` (Debian slim + wireguard-tools): sinh key trong volume `/state`, dựng `wg0`, chạy migration (thử lại 12 lần), hạ quyền `app` rồi chạy server; `/tmp/wg-status` cho trang Hạ tầng. `deploy/node/init.sh`, `build.sh` (build trên chính PC, 2 CPU), `compose.yaml` ở gốc repo (`include` node compose).
- **Tự đăng ký** (`Identity:AllowSignup`): `RegisterCommand` ẩn danh → user + mật khẩu + workspace cá nhân (owner); `AuthService.Register` / `GetAuthConfig`; trang đăng nhập dùng chung có chế độ đăng ký (bật ở Chatbox).
- **Chatbox → "Key của tôi"**: thêm/kiểm tra/xoá connection cá nhân (OpenAI, OpenAI-compatible, Anthropic, TypeSafe); owner/admin workspace có thể chia sẻ cho workspace.
- **DevTools → Hạ tầng** (`OpsService.GetInfraStatus`, chỉ instance admin): WireGuard (overlay, hub, tuổi handshake), Postgres (độ trễ, số migration), model (endpoint, danh sách model), modules; làm mới 10 giây. Preset provider mặc định trỏ Ollama infra.
- **`ThinkTagChatClient`** bọc mọi client OpenAI-compatible: văn bản trong `<think>…</think>` (Ollama 0.9.6 bỏ qua `reasoning_effort`) thành `TextReasoningContent` — không hiện, không lưu; xử lý thẻ bị cắt giữa các chunk.

**Kiểm chứng:** infra 3 container chạy; node `10.90.0.10` handshake với hub, áp 9 migration qua overlay, `/health/live` 200; trên trình duyệt (localhost): đăng ký tài khoản test → workspace riêng → chat với qwen3:8b qua GPU infra; sau khi sửa, câu trả lời và bản lưu trong `runs.messages` không còn phần suy luận. Typecheck web, `buf lint`, build .NET, gate sạch.

**Chưa làm / lệch:** kịch bản `think_tags_become_reasoning` đã viết nhưng chưa chạy (Postgres chỉ vào được qua overlay, runner cần DB); chưa bootstrap admin trên node nên trang Hạ tầng và "Key của tôi" chưa kiểm trên trình duyệt; frp UDP 51830 trên <public-ip> do người dùng cấu hình; `bge-m3` đã tải nhưng chưa dùng (RAG ở đợt sau).

**Sai sót vận hành:** để lại container/volume cũ của C-24 trên máy dev và kiểm chứng bằng lệnh chạy ngầm không cho người dùng thấy — đã dọn (5 container, network, image, 2 volume Postgres cũ) và thêm luật dọn vào CLAUDE.md.

## 1.9 Chatbox UI — 2026-11-25

**Làm:**
- `web/apps/chat` (cùng stack, dùng chung `packages/client` + `packages/ui`); đăng nhập/phiên chuyển sang `packages/ui` dùng chung với DevTools. Phục vụ tại `/chat/`; `copilot.example.com/` chuyển hướng tới đó (`admin.*/` → `/devtools/`). `build.sh` build cả hai app trên server.
- **Thanh bên:** hội thoại mới, tìm theo tiêu đề, nhóm Đã ghim / Hôm nay / 7 ngày / 30 ngày / Cũ hơn, menu ghim · đổi tên · xoá, ngăn kéo trên mobile, sáng/tối, đăng xuất.
- **Hội thoại:** cây tin nhắn → nhánh đang chọn, `‹ i/n ›` ở mọi tin có anh em; **sửa câu hỏi** gửi dưới cha của nó (gốc = UUID 0) → nhánh mới; **tạo lại** (`Regenerate`) → câu trả lời anh em; sao chép; chọn agent (built-in + agent đã publish, khoá khi hội thoại đã có tin).
- **Run trực tiếp** (`useLiveRun`): stream `TextDelta`, dòng tool call mở xem tham số/kết quả, **thẻ duyệt trong hội thoại** (Duyệt / Từ chối / Sửa tham số, khoá sau khi quyết định) → `DecideApproval` rồi `Resume(after_seq)` để xem tiếp; **Dừng** (`Cancel`, Esc); mất mạng → tự `Resume` từ seq cuối (6 lần, lùi dần); mở lại hội thoại có run `running`/`suspended` → theo dõi lại từ đầu run; thẻ lỗi có mã + gợi ý (`PROVIDER_KEY_INVALID`, `PROVIDER_NO_ELIGIBLE_MODEL`, `RATE_LIMITED`).
- **Markdown:** `react-markdown` + `remark-gfm`, `skipHtml` (không HTML thô), link `target=_blank rel=noopener noreferrer`, code có nút chép. Ô soạn: Enter gửi, Shift+Enter xuống dòng, bỏ qua Enter khi đang gõ IME, bản nháp theo hội thoại, `aria-live` cho vùng trả lời, nút về cuối khi cuộn lên.

**Kiểm chứng:** typecheck + build cả hai app sạch; deploy; `/` → 302 `/chat/`, deep link `/chat/t/…` 200, `admin.*/` → 302 `/devtools/`; trang đăng nhập Chatbox và DevTools hiển thị đúng, console không lỗi; kịch bản gRPC 26/26 qua HTTPS. **Luồng chat sau đăng nhập chưa kiểm trên trình duyệt** (agent không nhập mật khẩu admin trên môi trường thật; cụm chưa có connection LLM nên mọi lượt sẽ ra thẻ `PROVIDER_NO_ELIGIBLE_MODEL`).

**Lỗi tìm thấy khi deploy:** Tailwind v4 chỉ quét file của app đang build → class trong `packages/ui` (trang đăng nhập dùng chung) không được sinh, form vỡ bố cục ở Chatbox (DevTools tình cờ trùng class). Sửa: `@source "./"` trong `packages/ui/src/index.css`.

**Chưa làm (ghi rõ):** đính kèm file/ảnh (cần upload + `DataContent`), giọng nói, khối suy luận, trích nguồn, 👍/👎 (1.10), chọn model/tier, tiêu đề bằng model, xuất Markdown, chấm vàng "chờ duyệt" ở thanh bên (cần trạng thái run theo thread), nhiều tab chế độ xem, gợi ý lệnh `/`, ⌘K và phím tắt khác, ảo hoá danh sách 200 tin, giao diện tiếng Anh, tô màu code (shiki), tool phía client chạy trong trình duyệt (mới hiện dòng tool call, chưa có bộ thực thi).

## 1.8 DevTools — 2026-11-25

**Làm:**
- `web/` theo C-14: `packages/client` (Connect client sinh từ proto, gRPC-Web cùng origin + cookie, `errorMessage` đọc trailer `x-error-reason`/`x-error-field-*`), `packages/ui` (token màu chép từ t-platform, component dùng chung), `apps/devtools` (React 19, TanStack Router/Query, Tailwind 4). Đăng nhập phiên, chọn workspace, điều hướng 4 nhóm theo 30/01.
- **13 màn hình:** S-01 Tổng quan, S-02 Sessions (dừng, chạy tiếp run `interrupted`), S-03 Xem session (hội thoại dựng lại từ sự kiện + dòng thời gian qua `WatchRun`, dừng, duyệt thay), S-04 Duyệt (sửa tham số), S-05 Kill-switch (+ lịch sử từ audit), S-07 Providers & key (thêm, test, xoay, model theo tier, BYOK policy, usage), S-08 Agents (nháp/publish, template), S-09 Tools & MCP (thử tool, xác nhận side effect), S-10 Policies (editor YAML + thử luật), S-11 Thành viên & key, S-12 Playground (kênh chat thật), S-14 Decision playground, S-17 Audit.
- Backend thêm: `RunService.ListApprovals` (hàng chờ theo workspace), `IdentityService.ListMembers`.
- Server phục vụ SPA ở `/devtools/` (route không có file → `index.html`); `admin.<domain>/` chuyển hướng tới đó. `build.sh` build web trong container `node:22` trên server (`--cpus=2`) trước AOT.
- `deploy/server/tunnel.sh` sửa: port-forward cũ trên server giữ cổng 55432 sau khi ssh đóng; kubectl xoá argv nên `pkill -f` không thấy → kill theo PID của tiến trình đang nghe cổng.

**Kiểm chứng:** typecheck + build web sạch; deploy lên `https://admin.copilot.example.com`: chuyển hướng, trang đăng nhập, deep link `/devtools/sessions`, console không lỗi. `copilot-scenarios` **104/104** (DB trong cụm + HTTPS), kịch bản gRPC phủ `ListApprovals` (status sai → `INVALID_ARGUMENT`) và `ListMembers`. **Các màn hình sau đăng nhập chưa kiểm trên trình duyệt** (người dùng chọn bỏ qua; agent không tự nhập mật khẩu admin trên môi trường thật).

**Sửa kịch bản:** key agent trong `grpc_agent_and_tool_catalog` lấy 8 hex đầu UUIDv7 (dấu thời gian, đổi ~65 s) → trùng khi chạy lại liền trên DB bền của server; đổi sang phần ngẫu nhiên.

**Chưa làm / lệch spec:** S-06 Môi trường (chưa có backend), S-13 Evals (1.10), S-15 Trace (chưa có span), S-16 usage tổng (mới có theo connection), bảng lệnh ⌘K; Sessions/Duyệt **làm mới 3–5 s thay vì stream** (`WatchRuns` chưa có); bundle ~500 KB chưa tách chunk.

## Chuyển hạ tầng lên cụm k3s `prod` — 2026-11-25 (C-26)

**Làm:** `deploy/k8s/copilot-k3s.yaml` (namespace `copilot`: Postgres `pgvector/pg17` riêng, `copilot-server` + initContainer migration, Certificate DNS-01, Ingress Traefik 3 host), `deploy/server/{secrets,build,deploy,tunnel}.sh`, `deploy/docker/server.runtime.Dockerfile`. Ảnh build **trên server** (container SDK `--cpus=2`, ~5 phút lần đầu), nạp vào containerd k3s, ghim node `prod`. Secret sinh trên server. Admin đầu tiên (`admin@copilot.example.com`, workspace `demo`) tạo bằng Job một lần; mật khẩu ở Secret key `admin-password`; Job đã xoá. `CLAUDE.md` đổi sang lệnh server.

**Kiểm chứng:** publish AOT linux-x64 0 cảnh báo IL; 9 migration áp trên Postgres mới; chứng chỉ cấp sau 50 s; `https://{copilot,admin.copilot,api.copilot}.example.com/health/live` → 200; `copilot-scenarios` **104/104** với DB trong cụm (đường hầm) và gRPC-Web qua HTTPS công khai.

**Chưa làm:** cụm chưa có LLM → admin phải thêm connection BYOK trước khi chat; chưa có CI/registry (repo chưa có remote GitHub); cờ `Secure` của cookie sau Traefik chưa kiểm riêng; chưa có backup Postgres; docker Postgres local (volume `copilot-dev-pg`) vẫn còn trên máy, đã dừng, chưa xoá.

## Nâng MAF 1.19 → 1.28 — 2026-11-25

**Làm:** `Microsoft.Agents.AI` 1.28.0, kéo theo `Microsoft.Extensions.AI` (+ Abstractions, OpenAI) 10.9 → **10.11**; lock file cập nhật. Mã ngoài MAF adapter không phải sửa.

**Vỡ ở MAF adapter, đã sửa (C-25 cập nhật):**
1. 1.28 lưu yêu cầu duyệt đang chờ trong `session.stateBag._pendingApprovalRequests`; MafLoop dùng session mới mỗi lượt nên phản hồi duyệt bị bỏ qua (`no matching ToolApprovalResponseContent`). Khoanh vùng bằng spike S15c (FICC một mình chạy được; nạp lịch sử vào `InMemoryChatHistoryProvider` chưa đủ). Sửa: `MafSessionState` dựng session từ checkpoint (lịch sử + yêu cầu đang trả lời), input chỉ là phần mới.
2. 1.28 gắn `AgentRequestMessageSourceAttribution` vào `AdditionalProperties` của message được truyền vào → checkpoint của Copilot không serialize được trong AOT. Sửa: gỡ khoá đó trước khi lưu (đây cũng là gốc của lỗi serialize session sau duyệt).
3. Câu chữ kết quả từ chối của FICC đổi → sự kiện `GOV_DENIED` bị nhân đôi. Sửa: lọc theo call id đã bị chặn, không dựa câu chữ.

**Kiểm chứng:** `copilot-scenarios` **104/104** (có gRPC trên server AOT); publish AOT 0 cảnh báo IL, 32,1 MB; `maf-hello` chạy với Ollama thật, gọi `get_utc_now`, `completed`. Sau khi tách hàm cho gate: build + gate sạch, 94/94 kịch bản DB (binary AOT đã thử là bản trước khi tách hàm — chỉ đổi cấu trúc, không đổi logic).

**Rủi ro ghi lại:** MafLoop phụ thuộc định dạng session nội bộ của MAF (`stateBag`); đổi bản MAF phải chạy lại kịch bản `maf_*`.

## 1.7 MAF adapter — 2026-11-25

**Làm:**
- Gói **`Copilot.Maf.Sdk`** (`src/Sdk`): `MafAgentContext` (chat client + tool của Copilot), `MafAgentRegistration`, `services.AddCopilotMafAgent(key, factory, toolPatterns)` — đăng ký tường minh, không quét assembly.
- Module **`Copilot.Modules.Maf`**: `IAgentEngine` (mới, trong Abstractions) — `MafEngine` đưa agent MAF sang `MafLoop`, còn lại sang `AgentLoop`; `RecordingAgentRunner` ghi quanh engine nên run MAF có đủ: sự kiện, checkpoint, approval, thread, chạy nền, `Resume`.
- **Governance cho agent MAF** (C-25): tool bọc `ApprovalRequiredAIFunction` → MAF biến mỗi call thành yêu cầu duyệt MEAI, Copilot trả lời theo policy (allow tự duyệt; deny từ chối kèm `GOV_DENIED`, audit **một lần**; require_approval → run treo, người duyệt, sửa args được). Kill switch áp cho run MAF. Model call mang `ProviderScope` (BYOK).
- Lịch sử hội thoại MAF nằm trong checkpoint, mỗi lượt session mới.
- Server có agent mẫu **`maf-hello`** (`ChatClientAgent` + tool `get_*`).

**Kiểm chứng:** `copilot-scenarios` **104/104** (thêm 6 kịch bản MAF trên Postgres + 1 gRPC). Agent MAF: text + tool + scope BYOK + instructions; tool side effect treo chờ duyệt → duyệt có sửa args → MAF chạy tool với args mới, model nhận kết quả, run `completed`; từ chối → model được báo; deny → `GOV_DENIED`, run chạy tiếp, audit đúng một dòng; kill switch chặn; lượt chat MAF lưu vào thread. **Đầu-cuối trên server AOT (32,3 MB, 0 cảnh báo IL) với Ollama thật:** `maf-hello` gọi tool `get_utc_now` và trả lời, run `completed`.

**Đổi thiết kế giữa chừng (ghi C-25):**
1. Cách đầu: client bên dưới MAF tự đổi tool call thành `ToolApprovalRequestContent` → MAF/FICC **lọc mất**, run kết thúc như không có gì. Đổi sang `ApprovalRequiredAIFunction` để chính FICC tạo yêu cầu.
2. `SerializeSessionAsync` hỏng trong AOT: `AgentRequestMessageSourceAttribution` trong `AdditionalProperties` không có metadata; truyền options riêng thì mất context JSON internal của MAF (`ChatClientAgentSession`). Bỏ serialize session, Copilot giữ lịch sử.
3. FICC chạy tool bằng tham số của call gốc trong lịch sử, bỏ qua tham số trong phản hồi duyệt → ghi tham số đã sửa vào yêu cầu trong lịch sử.

**Thử phá:** governance của MAF luôn allow → 3 kịch bản đỏ (duyệt, từ chối, deny). Đã khôi phục, 104/104.

**Chưa làm:**
- **MAF runner** (`Copilot.MafRunner`, JIT, `copilot.plugin.v1`) cho agent MAF phụ thuộc gói không AOT — hoãn (S14) tới khi có agent cụ thể.
- Chạy lại agent của agentic-assistant (`DynamicPipelineAgent`…) như tiêu chí ở 20/04 §10: chưa — các agent đó dùng EF Core/Handlebars (cần runner).
- Agent MAF có state session riêng ngoài lịch sử (memory provider) sẽ mất state đó giữa các lượt.
- Mỗi tool call của agent MAF tốn thêm một vòng FICC (không thêm lời gọi model).

## 1.6 Kênh chat proto — 2026-11-25

**Làm:**
- **Mỗi lượt chat là một run chạy nền** (`RunExecutor`): stream đứt thì run vẫn chạy tới hết; client nối lại bằng `ChatService.Resume(run_id, after_seq)`. `RunFollower`: đăng ký hub trước, phát lại log trong DB, rồi nhận sự kiện trực tiếp trong tiến trình (độ trễ thấp); run do tiến trình khác chạy thì đọc log mỗi 300 ms; im lặng 20 s → `Heartbeat`.
- **Thread + message dạng cây** (migration `runs/202611251900_threads`): `threads` (riêng của từng user, tiêu đề tự động = 60 ký tự đầu câu hỏi, ghim, xoá mềm), `messages` (`parent_id`), `thread_runs` (run ↔ câu hỏi nó trả lời). Lịch sử gửi cho model = **nhánh** từ gốc tới câu hỏi. Sửa câu hỏi = gửi dưới cha của câu cũ (`parent_message_id`; UUID toàn 0 = gốc) → nhánh mới; `Regenerate` → câu trả lời anh em. Câu trả lời ghi vào thread khi run xong, kể cả xong sau duyệt / tool client.
- `ChatService`: `Stream` (item đầu là `ChatTurn` gồm run/thread/user message id), `Regenerate`, `Resume`, `SubmitToolResult`, `Cancel`; **bắt buộc đăng nhập** (API key hoặc cookie). `ThreadService`: `ListThreads` (tìm theo tiêu đề), `GetThread` (mọi nhánh), `UpdateThread` (đổi tên, ghim), `DeleteThread`. `OpenSession` (embed key → phiên) để P3 cùng widget.
- `RunRequest.RunId` do người gọi đặt; checkpoint lưu **ngay khi run bắt đầu**.
- Trang thử `wwwroot/index.html`: ô API key (lưu localStorage), xử lý `ChatTurn`; mã JS sinh lại từ proto.

**Kiểm chứng:** `copilot-scenarios` **97/97** (thêm 9 kịch bản chat + 1 gRPC). Lượt đầu tạo thread/tiêu đề/câu trả lời, stream liền mạch từ seq 1; lượt hai gửi đúng lịch sử; sửa câu hỏi tạo gốc thứ hai và không mang lịch sử cũ; regenerate thêm câu trả lời anh em; nối lại với `after_seq`; tool client (chờ → gửi kết quả → chạy tiếp, call sai bị từ chối, viewer không gửi hộ được); huỷ run đang chạy; thread riêng tư, ghim, tìm, xoá; chat ẩn danh bị từ chối. **Đầu-cuối gRPC-Web trên server AOT với model thật (Ollama):** run `completed`, câu trả lời lưu vào thread, `Resume` phát lại đúng phần còn lại, thread được liệt kê, ẩn danh → `UNAUTHENTICATED`. AOT 0 cảnh báo IL, 30,8 MB.

**Lỗi thật tìm thấy:**
- Run chỉ có dòng trong DB sau bước đầu tiên → đang chạy bước đầu thì không huỷ được, không ai thấy. Sửa: lưu checkpoint lúc bắt đầu.
- `Seq` của checkpoint đi sau log sự kiện (checkpoint lưu mỗi bước) → sự kiện huỷ và sự kiện của run `interrupted` chạy tiếp **trùng seq và bị bỏ lặng lẽ** (`ON CONFLICT DO NOTHING`). Sửa tận gốc: `PostgresRunStore.LoadAsync` tiếp tục từ seq lớn nhất trong log. Kịch bản `interrupted_sweep_and_resume` giờ cố tình để checkpoint tụt 3 seq; bỏ bản sửa → kịch bản đỏ.

**Thử phá:** lịch sử lấy cả thread thay vì nhánh → `chat_regenerate_adds_sibling_answer` đỏ. Đã khôi phục, 97/97.

**Chưa làm / lệch:**
- Tiêu đề tự động chỉ là cắt câu hỏi, chưa nhờ model tóm tắt.
- Trang thử `wwwroot` sau khi sửa **chưa thử trong trình duyệt** (đường gRPC-Web đã thử bằng kịch bản .NET).
- Hub sự kiện chỉ trong một tiến trình; nhiều node thì client của node khác đọc log mỗi 300 ms.
- Huỷ một run đang chạy ở **tiến trình khác** chưa được (chỉ đánh dấu, tiến trình kia không biết).

## 1.5 Governance & run — 2026-11-25

**Làm:**
- Module mới **Governance** (schema `gov`): policy pack theo workspace, định dạng YAML của AgentGovernance (C-13), đọc bằng node model của YamlDotNet; điều kiện `==`, `!=`, `in [..]`, `not in`, `and`, `or`, `not`, ngoặc; biến `tool_name`, `side_effect`, `agent`, `args.x` (hoặc tên tham số trần). Luật khớp có priority cao nhất thắng, **bằng priority thì luật chặt hơn thắng**; không khớp luật nào → tool side effect cần duyệt (trừ khi default là deny). Kill switch theo workspace hoặc toàn instance (chỉ instance admin). `gov.audit`: đổi policy, bật/tắt kill switch, duyệt/từ chối, tool bị chặn/chờ duyệt/warn/log.
- `GovernanceToolMiddleware` (mọi tool call) + `KillSwitchRunMiddleware` (run mới **và** resume). `ToolCallContext` có `WorkspaceId`. SideEffectApproval tạm của kịch bản không còn dùng ở server.
- Module mới **Runs** (Core, schema `runs`): `runs` (checkpoint jsonb + status/token/chủ), `events` (mọi `RunEvent`, phát lại bằng `after_seq`), `approvals`. `PostgresRunStore` thay bộ nhớ; `RecordingAgentRunner` bọc `AgentLoop` (kênh chat giờ cũng lưu run). Heartbeat ≤ 10 s; lúc khởi động server, run `running` mất heartbeat > 2 phút → `interrupted`, chạy tiếp bằng `ResumeRun`.
- Duyệt: `DecideApproval` (sửa args, quyết định đầu tiên thắng → `GOV_APPROVAL_DECIDED`), audit, **resume chạy nền sau khi transaction commit** (`IAfterCommit` giờ có cài đặt thật trong `UnitOfWorkBehavior`). `CancelRun` (dừng chạy nền, đóng run đang chờ), `RunStatus` thêm `Cancelled`, `Interrupted`. Run cá nhân (không workspace) chỉ chủ của nó thấy.
- Proto `governance.proto` (`GovernanceService`), `runs.proto` (`RunService`: `ListRuns`, `GetRun`, `WatchRun` — poll log sự kiện nên chạy được khi nhiều tiến trình, `DecideApproval`, `CancelRun`, `ResumeRun`).

**Kiểm chứng:** `copilot-scenarios` **87/87** (thêm 11 kịch bản Runs/Governance trên Postgres + 1 gRPC). Policy `maestro.enforce.yaml` thật của agentic-assistant đọc được (6 luật); action lạ và `=` bị từ chối; điều kiện lồng nhau. Engine: deny, allow tường minh thắng mặc định side effect, bằng priority chọn luật chặt hơn. Run lưu đủ sự kiện seq 1..n không hổng, phát lại theo `after_seq`. Duyệt: viewer bị cấm, args sửa được dùng thật, duyệt lần hai bị từ chối, resume nền xong `completed`, audit có. Từ chối → `GOV_REJECTED`, run vẫn chạy tiếp. Deny được audit kèm tên luật. Kill switch chặn run mới và resume, tắt thì chạy lại. Huỷ run đang chờ. Run bị gián đoạn được quét và chạy tiếp. Run cá nhân không lộ. AOT 0 cảnh báo IL, binary 30,5 MB.

**Lỗi tìm thấy khi làm:** `jsonb` của Postgres **sắp xếp lại khoá** → `$type` (phân loại đa hình của STJ) không còn đứng đầu → checkpoint đọc lại hỏng (5 kịch bản đỏ). Sửa: `AllowOutOfOrderMetadataProperties` trong `CheckpointJson`.

**Thử phá:** bỏ mặc định "side effect cần duyệt" → 5 kịch bản đỏ; bỏ điều kiện `status = 'pending'` khi duyệt → `approval_edits_args_and_resumes` đỏ. Đã khôi phục, 87/87.

**Chưa làm (còn trong 1.5 theo lộ trình):**
- Hàng đợi run nền `FOR UPDATE SKIP LOCKED` (hiện chạy nền trong tiến trình, mất khi server tắt — được quét thành `interrupted`).
- Replay run, `runs.spans` (trace). (Thread/message và nhánh hội thoại: xong ở 1.6.)
- `approvers` trong policy được đọc nhưng **chưa ép** (ai có `gov.approve` đều duyệt được).
- Resume run `interrupted` khi bước cuối là tool side effect chưa xác nhận: chưa chặn.
- `TextDelta` lưu từng mẩu → bảng `events` lớn nhanh; chưa gom, chưa phân vùng/xoá theo hạn.
- Chưa có `WatchRuns` (theo dõi nhiều run cho DevTools).

## 1.4 Agent & tool — 2026-11-25

**Làm:**
- Module mới `Copilot.Modules.Agents` (schema `agents`): `definitions` (key + version theo workspace, `draft → published`, spec `jsonb`, chỉ một draft mỗi key) và `templates` (partial `{{> key}}`, có version, dùng bản mới nhất). Lệnh `SaveAgentDraft` (draft là version kế tiếp, sửa draft không đụng bản đã publish), `PublishAgent` (render thử để chắc mọi partial tồn tại → `AGENT_TEMPLATE_INVALID`), `GetAgent` (`key`, `key@3`, `key@draft`), `ListAgents`, `SaveTemplate`, `ListTemplates`.
- `DbAgentCatalog` thay catalog trong bộ nhớ: agent của workspace (published / `@n` / `@draft`) + template làm partial; agent built-in trong mã trả lời khi workspace không có agent cùng key (agent workspace **che** built-in, chỉ trong workspace đó).
- Harness: `IAgentCatalog.GetAsync` nhận workspace; `AgentDefinition` thêm `Tier` + `Partials`; run **ghim version** lúc bắt đầu (`RunCheckpoint.AgentVersion`) → resume sau khi publish bản mới vẫn chạy đúng bản cũ. `IToolSource` + `ToolCatalog.ResolveAsync(patterns, scope)`: tool tĩnh + nguồn theo workspace; nguồn lỗi chỉ mất tool của nó.
- Module Tools có schema `tools.mcp_servers`: MCP server **Streamable HTTP** theo workspace (`ModelContextProtocol.Core` 2.2), tool tên `server__tool`, header `Authorization` mã hoá `SecretBox`. Tool **không** khai `readOnlyHint` bị coi là side effect → mặc định chờ duyệt. Chặn SSRF lúc thêm URL (loopback, private, link-local/metadata, `localhost`; mở bằng `Tools:Mcp:AllowPrivateNetworks`). Client cache theo `updated_at`, danh sách tool cache 1 phút.
- `ListTools`, `TestTool` (chạy một tool không qua model; tool side effect cần `confirm_side_effect` → `TOOL_CONFIRM_REQUIRED`).
- Proto `agents.proto` (`AgentService`), `tools.proto` (`ToolService`).

**Kiểm chứng:** `copilot-scenarios` **75/75** (16 lõi + 21 Identity + 18 Providers + 13 Agents/Tools trên Postgres + 7 gRPC-Web trên server AOT). Agents: version draft/publish, `@1` giữ nguyên sau khi publish v2, `@draft`; validation (key, tool có dấu chấm, `{{#if}}` không đóng, giới hạn, tier); viewer không lưu được, không lộ sang workspace khác; publish thiếu partial bị chặn; run thật dùng prompt từ template mới nhất; built-in và che built-in. Tools: MCP liệt kê `docs__search` (read-only) và `docs__delete_page` (side effect), header auth tới server, token không nằm thô trong DB; 6 URL SSRF bị từ chối; thử tool built-in và MCP, side effect cần xác nhận; **run gọi tool MCP**, tool side effect chờ duyệt, publish v2 bỏ tool rồi duyệt → vẫn chạy bằng tool của v1; server MCP chết chỉ mất tool của nó; cách ly workspace; gỡ server thì mất tool. Publish AOT 0 cảnh báo IL, binary 28,7 MB.

**Thử phá:** coi mọi tool MCP là read-only → 3 kịch bản đỏ; resume bỏ ghim version → `run_calls_mcp_tool_and_pins_version` đỏ (`TOOL_NOT_FOUND`). Đã khôi phục, chạy lại 75/75.

**Phát hiện:** SDK MCP 2.2 mở đầu bằng `server/discover` (giao thức 2026-07-28); server cũ trả "method not found" thì SDK tự lùi về `initialize`. Kịch bản chỉ thử đường lùi này — **chưa thử với server MCP thật** dùng giao thức mới.

**Lệch thiết kế / chưa làm:**
- Import/export YAML manifest; archive agent; diff giữa các version.
- `@draft` chạy được với quyền `workspace.read` (viewer chạy được draft) — siết ở 1.5/1.8.
- `TestTool` chạy side effect thật, chưa ghi audit (audit ở 1.5).
- SSRF chỉ kiểm IP literal/tên lúc thêm, chưa chặn DNS rebinding (cần egress proxy, P2). MCP stdio (tiến trình con) chưa hỗ trợ.
- Ghi đè cấu hình tool theo agent (mô tả, timeout riêng) chưa có.

## 1.3 Provider + BYOK + decision model — 2026-11-25

**Đối chiếu TypeSafe trước khi viết** (docs.typesafe.ai, công khai, đọc 2026-11-25) — kết quả ghi vào [20/04 §11.4](../20-kien-truc/04-agent-runtime.md): `noul` = xác suất câu yes/no là đúng (0–1, **không có confidence**); context `jev-1.14/1.13` = 64k token/request, 32k/câu hỏi (262k với header long-context); lỗi 401 key, 429 rate, 400 `max_tokens_exceeded`, 413 body > 32 MiB, 422 validation, 529 quá tải; rate limit tính theo **tổ chức**, token+request mỗi giây, không có header `X-RateLimit-*`. Chưa có trong tài liệu: mã lỗi model không tồn tại, tokenizer, `nimble`.

**Làm:**
- Migration `llm/202611251600_llm`: `connections` (chủ `instance/workspace/user`, ràng buộc CHECK theo chủ, `secret` bytea + `key_version`, `key_hint`, `rotated_at`), `models` (tier, `max_state_tokens`, `rpm_limit`), `byok_policy`, `usage` theo phút.
- `SecretBox` (Security): AES-256-GCM, **gắn id dòng làm associated data** (chép secret sang dòng khác không mở được), khoá chủ có version (`Security:SecretKeys` = `1:base64;2:base64`, version cao nhất mã hoá).
- `ConnectionResolver`: user → workspace → instance theo `byok_policy` (`allow_user_keys`, `allow_instance_fallback`), đọc DB mỗi lần gọi → xoay/xoá key có hiệu lực ngay. Cấu hình `Providers:Default` chỉ còn là đường dev khi DB chưa có connection.
- `ByokChatClient` (IChatClient harness dùng): fallback sang key được phép kế tiếp khi provider sập / rate limit / circuit mở — **không bao giờ sau key sai** (không âm thầm tiêu key của người khác); circuit 5 lỗi server liên tiếp → bỏ qua 30 s; RPM theo model; usage ghi về connection trả tiền. Mã lỗi đi tới `RunFailed` qua `ProviderException` (trước đây mọi lỗi model là `PROVIDER_UNAVAILABLE`).
- `AnthropicChatClient` tự viết (SSE, JsonNode/JsonDocument, không reflection): system tách riêng, tool result gộp vào lượt user, tool call trả khi block đóng, usage.
- `TypeSafeDecisionClient` + `DecisionService` (`IDecisionService`): kiểm kích thước state **trước khi gửi** (ký tự/2,5, giới hạn mặc định 32k), hạn chót 1,5 s, heuristic khi hết hạn / lỗi / confidence thấp, `DecidedBy` + `Fallback`. Lỗi của người gọi (state quá dài, request sai) **không** bị heuristic che.
- Tool `decide` (choice), nhận scope BYOK của run qua `AIFunctionArguments.Context`. `RunRequest`/`RunCheckpoint` có `WorkspaceId`; `ChatService.Stream` thêm `workspace_id` (kiểm `workspace.read`).
- `providers.proto` + `ProviderService` (create/list/rotate/delete/test connection, upsert model, BYOK policy, usage, decide). Key chỉ đi vào, ra chỉ có `key_hint`.
- Compose: biến `COPILOT_SECRET_KEYS` bắt buộc.

**Kiểm chứng:** `copilot-scenarios` **61/61** (16 lõi + 21 Identity + 18 Providers trên Postgres với endpoint giả offline + 6 gRPC-Web trên server AOT). Providers: quyền (viewer không tạo key workspace, không phải admin không tạo key instance, key cá nhân của người khác trả NOT_FOUND); secret trong DB không chứa key thô, API chỉ trả hint; thứ tự user → workspace → instance; policy tắt key cá nhân / tắt rơi về instance (`PROVIDER_NO_ELIGIBLE_MODEL`); xoay key có hiệu lực lần gọi kế; key bị thu hồi → `PROVIDER_KEY_INVALID`, không rơi sang key workspace; provider sập → rơi về instance, sau 5 lỗi circuit ngừng gọi; RPM đầy → key kế; usage đúng chủ, người khác không xem được; TestConnection báo mã. Anthropic: text, tool call với tham số tiếng Việt, usage, dạng request. TypeSafe: choice/score/noul và dạng `criteria`; hạn chót 300 ms → heuristic trong < 1,5 s; confidence thấp → heuristic; choice ngoài danh sách → `PROVIDER_BAD_RESPONSE`; key sai 6 lần **không** mở circuit; 400 `max_tokens_exceeded` → `PROVIDER_STATE_TOO_LARGE` không bị heuristic che; state quá giới hạn không được gửi. gRPC: tạo key cá nhân → list chỉ thấy hint → test cổng đóng `PROVIDER_UNAVAILABLE` → decide khi chưa có key decision `FAILED_PRECONDITION`. Publish AOT 0 cảnh báo IL, binary 24 MB.

**Thử phá:** bỏ kiểm `allow_user_keys` và cho key sai được rơi sang key khác → 3 kịch bản đỏ (policy, key bị thu hồi, circuit). Đã khôi phục, chạy lại 61/61.

**Lệch thiết kế / chưa làm:**
- Escalation theo tier khi retry và trần chi phí mỗi run: chưa (chưa có giá trong `models`).
- Circuit, RPM là trong tiến trình (một node); usage ghi đồng bộ sau mỗi lần gọi, chưa gom lô.
- Thêm mã `PROVIDER_BAD_REQUEST` (400/422 do request sai) — không có trong danh sách 20/07 cũ.
- Tool `decide` chỉ hỏi `choice`; governance đánh giá rủi ro và guardrail bằng decision model để 1.5.
- Chưa thử với TypeSafe/Anthropic **thật** (cần key của người dùng); mọi kiểm chứng giao thức dùng endpoint giả theo tài liệu.
- Đường `Providers:Default` (dev, chưa có connection trong DB) không có kịch bản riêng.

## 1.2b Đăng nhập phiên — 2026-11-25

**Làm:**
- Migration `iam/202611251400_login`: `users.password_hash`, `failed_logins`, `locked_until`; bảng `iam.sessions` (token `cps_` lưu HMAC, `user_agent`, `last_seen_at`, `expires_at`, `revoked_at`).
- Lệnh `Login` (ẩn danh), `Logout`, `ChangePassword` (đăng xuất mọi phiên khác), `SetUserPassword` (instance admin hoặc CLI — đồng thời mở khoá); `BootstrapInstance` và `CreateUser` nhận mật khẩu ban đầu (CLI đọc `COPILOT_ADMIN_PASSWORD`, không nhận qua tham số để không lọt vào lịch sử shell).
- Chính sách (`SessionPolicy`): hết hạn khi rảnh 12 giờ, tuyệt đối 7 ngày, khoá 15 phút sau 5 lần sai, mật khẩu ≥ 10 ký tự; email không tồn tại vẫn chạy một lần PBKDF2 giả để thời gian trả lời giống nhau.
- **`Login` trả kết quả có kiểu thay vì ném lỗi**: nếu ném, `UnitOfWorkBehavior` rollback luôn bộ đếm sai → không bao giờ khoá được.
- `RequestAuthenticator` (thay `ApiKeyAuthenticator`): API key hoặc cookie `copilot_session`; **cookie bị bỏ qua khi header `Origin` khác host** (chống CSRF) — API key không bị ảnh hưởng.
- `auth.proto` + `AuthGrpcService`: đăng nhập đặt cookie `HttpOnly`, `SameSite=Strict`, `Secure` khi HTTPS; **token không bao giờ nằm trong message** (JavaScript không đọc được). `IdentityService.CreateUser` thêm vào proto.
- `AccessBehavior`: system (CLI) được gọi lệnh `InstanceAdmin`.

**Kiểm chứng:** `copilot-scenarios` **41/41** (16 lõi + 20 Identity/phiên trên Postgres + 5 đầu-cuối gRPC-Web). Phiên: sai mật khẩu và email lạ trả cùng một lỗi; phiên đăng nhập xác thực được; cookie từ origin khác bị bỏ qua; đăng xuất thu hồi; khoá sau 5 lần sai, admin đặt lại thì mở; đổi mật khẩu đăng xuất phiên khác, giữ phiên hiện tại, mật khẩu cũ hết tác dụng; phiên hết hạn tuyệt đối và rảnh quá 12 giờ bị từ chối; mật khẩu yếu bị chặn. Đầu-cuối với **cookie thật** qua `CookieContainer`: đăng nhập → cookie `HttpOnly` → `GetMe` chỉ bằng cookie → gửi kèm `Origin: https://evil.example` bị từ chối → đăng xuất → hết quyền. Migration mới áp lên DB dev **đang có dữ liệu** (đường nâng cấp) đạt.

**Thử phá:** cho `Login` ném lỗi khi sai mật khẩu → kịch bản khoá tài khoản đỏ. Lưu ý trung thực: nó đỏ vì ngoại lệ lọt ra khỏi kịch bản, chưa phải vì đo được bộ đếm bị rollback — đủ để chặn cách làm sai này quay lại, nhưng không phải phép đo trực tiếp.

**Chưa làm:** OIDC/Zitadel (P2); trang đăng nhập trên UI (làm cùng 1.8/1.9); giới hạn tần suất đăng nhập theo IP (hiện chỉ theo tài khoản).


## 2026-11-26/27 — Prod trên prod (C-35) và danh sách cần sửa (50/05)

**Làm:**
- Prod: k3s `prod`, chart `gitops-org/apps/copilot` (server + MAF runner chung pod, `db` pgvector + AGE, `sandbox` cô lập),
  DB cũ chuyển sang (8 user, 14 run khớp), WireGuard tới Ollama ở nhà qua frp.
- CI/CD: runner `infra-i7` ở máy infra (dind riêng, cache bền), `deploy/ci/pipeline.sh` build tăng dần + chạy song song;
  merge vào `main` → ảnh GHCR → tag gitops → ArgoCD. Đổi PR làm việc: CI chạy trên PR, không triển khai.
- 50/05: FIX-01 SecretBox, FIX-02 outbox (giữ bảng), FIX-03 tool đọc song song, FIX-04 OpenTelemetry, FIX-07 CPCODE004,
  FIX-08 code sinh ra đĩa, FIX-09 bài 00/04, FIX-10 chạy một mình trên laptop, FIX-11 CI, FIX-12 gộp `runs.events`,
  FIX-13 `LISTEN/NOTIFY`, FIX-14 bảng theo dõi phụ thuộc.

**Kiểm chứng:** CI 122/122 kịch bản (thêm `read_only_tools_run_together_in_order`, `events_deltas_merged_after_run`,
`remote_run_events_pushed_by_notify`); thời gian CI 1–2,5 phút (mã server đổi thì AOT biên dịch lại).
Thử phá: hai job chồng nhau trên runner làm hai ILC cùng ghi `obj/` → thêm nhãn container và dọn khi huỷ.

**Lệch thiết kế / chưa làm:**
- ARC trên prod (2 lõi N100) mất ~21 phút mỗi lần → bỏ, runner chuyển về máy infra.
- `IFileBlobStore` (S3) của FIX-12 chưa làm; `CircuitBreaker`/`RateGate` vẫn theo từng node.
- Cổng LAN 51830 của máy Windows đóng → prod đi frp `<public-ip>:51830`.

## 2026-11-27 — connector GitHub Copilot (C-36), file sang S3 (FIX-12)

- **C-36:** người dùng nối gói GitHub Copilot bằng device flow; token niêm phong trong `llm.connections`
  (`github_copilot`, chỉ owner user); lượt chat đi qua sidecar `copilot-connector` (AOT, Copilot SDK in-process, không
  tool). Thẻ Claude / Antigravity / Codex dẫn sang thêm API key. Bật trên prod: [60/02 §6](../60-van-hanh/02-k3s-prod.md).
- **FIX-12 xong:** `Files:Store=s3` → byte file vào S3/MinIO (`S3BlobStore`, SigV4 tự viết để giữ AOT), hàng
  `files.files` chỉ giữ `blob_key`; file cũ vẫn đọc được từ cột `content`.
- CI: thêm gateway S3 `versitygw` (ảnh MinIO trên Docker Hub đã ngừng) để kịch bản file chạy với driver s3; build và
  đẩy ảnh `connector` (lớp native tách riêng).

**Kiểm chứng:** kịch bản `files_object_store_driver`, `connector_github_device_flow_and_chat` (GitHub + sidecar giả);
SigV4 thử tay với versitygw trên máy dev (tạo bucket hai lần, PUT/GET).

**Chưa làm:** gọi GitHub Copilot thật (chờ GitHub App); cách A — tool của ta qua Copilot SDK (CON-06).

## 2026-11-27 — CON-06: tool của ta qua connector GitHub Copilot

- Sidecar khai tool của agent làm custom tool (`ProxyTool`) trong phiên Copilot SDK; lời gọi tool dừng phiên và trả
  `FunctionCallContent` về `AgentLoop` → governance, duyệt, sự kiện như mọi model; lượt sau tiếp phiên bằng
  `continuation_id` (nằm trong `call_id`, server không giữ trạng thái). Phiên mất → phiên mới với bản ghi hội thoại.
- Quyền SDK: chỉ duyệt đúng tool đã khai. `PermissionDecision` còn là API thử nghiệm (`MCPSDK001`) → theo dõi ở 50/05 §5.

**Kiểm chứng:** `connector_tool_runs_under_agent_loop`, `connector_tool_approval_after_session_expired` (sidecar giả).
**Chưa:** thử với tài khoản GitHub Copilot thật.

## 2026-11-27 — MCP-01/02: harness là máy chủ MCP (C-37)

- `/mcp` (Streamable HTTP, JSON-RPC tự viết, AOT): API key cá nhân, phiên = run `mcp:<app>`, `tools/list` theo
  workspace, `tools/call` qua governance + ghi sự kiện. `ToolInvoker` tách từ `AgentLoop` để dùng chung.
- Chatbox: tạo key MCP cho từng app kèm cấu hình chép sẵn.

**Kiểm chứng:** kịch bản `mcp_session_tools_governed_and_recorded`; curl trên stack local.
**Lỗi tìm thấy khi thử thật:** `…` trong header `WWW-Authenticate` làm Kestrel trả 500 (header chỉ ASCII) → sửa;
JSON trả về bị escape `\u0022` → dùng encoder thường cho body.
**Chưa:** MCP-03 (chờ duyệt), thử bằng Claude Code thật.

## 2026-11-27 — Trang giới thiệu, trạng thái công khai, đăng ký (C-38)

- `web/apps/landing`: trang `/` (giới thiệu, tính năng, trạng thái hệ thống, MCP, hỏi đáp, nút vào Chat / tạo tài khoản)
  và `/guide` (cookbook 30/03). `admin.<domain>/` vẫn sang DevTools.
- `OpsService.GetPublicStatus`: chỉ số 24 giờ, ẩn danh, cache 1 phút.
- Đăng ký: `?signup=1` mở form đăng ký; báo rõ khi máy chủ chưa mở; giới hạn Register/Login theo IP. Compose local bật
  đăng ký mặc định như compose dev.

**Kiểm chứng:** stack local: `/`, `/guide` 200, `admin.` → `/devtools/`; trạng thái đọc từ DB; đăng ký qua giao diện vào
thẳng Chat; Login lần 31 trong 10 phút → `RESOURCE_EXHAUSTED`; khổ 375 px không tràn ngang.
**Chưa:** captcha / xác minh email trước khi mở đăng ký trên prod.

## 2026-11-27 — Landing làm lại với GSAP, sửa i18n

- Landing theo phong cách tím đêm (nút viên thuốc phát sáng, lưới chấm, khung app lớn dưới hero), hiệu ứng GSAP +
  ScrollTrigger trong `web/apps/landing/src/motion.ts`, điều khiển bằng thuộc tính `data-*`. Hệ thống bật "giảm chuyển
  động" → chỉ mờ dần; `?motion=full` để xem đủ.
- i18n: tiêu đề tab, mô tả và `lang` đổi theo ngôn ngữ; `/guide` có bản tiếng Anh; bỏ các khoá dùng chung sai nghĩa
  ("Đang chạy" → nhãn "Trực tiếp", đơn vị thời gian theo mẫu `{n} giờ`).
- Prod: bật đăng ký tự do (`signup: true` trong gitops).

## 2026-11-27 — Chat làm lại giao diện, số liệu landing, i18n lỗi server

- Chat: tông tím đồng bộ landing; thanh bên có logo, nút "Cuộc trò chuyện mới" nổi bật, mục đang mở có vạch nhấn, link
  hướng dẫn; trang trống có lời chào theo tên, ô soạn ở giữa và 4 gợi ý (bấm là gửi); bong bóng người dùng màu thương
  hiệu, trợ lý không khung; ô soạn dạng thẻ với thanh công cụ dưới; bỏ vạch kẻ giữa các lượt. Logic giữ nguyên.
- Landing: không phóng đại số liệu — khối trạng thái chỉ hiện sức khoẻ (ổn định, độ trễ API, lần kiểm) khi ít lượt
  chạy; dải "con số lớn" là sự thật về sản phẩm (13 công cụ, 7 nhà cung cấp, 4 app MCP, 130 kịch bản kiểm thử).
- i18n: lỗi hay gặp (sai mật khẩu, email đã có, chưa mở đăng ký, giới hạn tần suất…) hiện theo ngôn ngữ
  (`packages/ui/src/errors.ts` → `setReasonTranslator`); dev proxy giữ `Host` (`changeOrigin: false`) để cookie phiên
  hợp lệ khi chạy `npm run dev:*`.

**Kiểm chứng:** stack local + dev server: đăng ký, đăng nhập, hội thoại thật với `qwen3:1.7b` (2 lời gọi tool, câu trả
lời đúng), sáng/tối, 375 px.
**Lưu ý:** `deploy/node/build.sh` chạy `npm ci` Linux trên `web/node_modules` của máy → chạy lại `npm ci` trên Mac sau đó.

## 2026-11-27 — Sessions theo phiên, MCP-03…07, FIX-15

- DevTools Sessions một dòng một hội thoại; trang run hiện cả hội thoại (`GetSession`) — FIX-16/17, MCP-05.
- MCP: chờ duyệt thật với thẻ duyệt nổi trong Chat (MCP-03); `ask_agent` (MCP-04); hook Claude Code / Codex notify lưu
  nội dung chat (MCP-06); OAuth 2.1 không trạng thái, Claude Desktop thêm connector bằng URL (MCP-07). Chi tiết 20/10 §5b.
- FIX-15: tách suy luận cho model mở `<think>` ngầm; còn đo eval trên GPU.
- Landing/Chat: bo góc vừa phải (nút 10px, thẻ 12px), lưới tính năng 6 thẻ đều.

**Kiểm chứng:** build + CodeGate sạch; kịch bản mới chạy trên CI. **Chưa:** thử bằng Claude Desktop/Code/Codex thật trên prod.

## 2026-11-27 — Sessions ưu tiên phiên đang xử lý, danh sách người dùng, chặn DevTools (C-39)

- Sessions: nhóm "Đang xử lý" (đang chạy, chờ duyệt, gián đoạn) luôn ở đầu, sau đó theo ngày; mỗi dòng một hội thoại.
- DevTools → Người dùng (instance admin): mọi tài khoản, ngày đăng ký, lần hoạt động cuối, số workspace, bật/tắt DevTools.
- Người tự đăng ký vào DevTools thấy màn "dành cho người vận hành" + nút mở Chat.

**Kiểm chứng:** kịch bản `signup_user_chat_only_until_admin_allows`; bộ kịch bản 132/134 (2 bài tri thức cần embedding).

## 2026-11-27 — Admin Dashboard, workspace theo địa chỉ, người dùng CRUD, tri thức theo phạm vi (C-40, C-41)

- DevTools → **Admin Dashboard** (`/admin-dashboard`, chuyển hướng từ `/devtools`); theme tím đồng bộ Chat/landing; trang danh sách
  không còn kéo thẻ hết chiều cao (`Card fill` chỉ cho trang làm việc: Playground, Policies, phiên, Decision); thanh cuộn mảnh.
- **Người dùng**: thêm / sửa (tên, email, quản trị hệ thống, quyền Admin Dashboard) / khoá-mở khoá / đặt lại mật khẩu / xoá
  (chỉ khi chưa có dữ liệu) trong panel phải; hộp xác nhận gõ lại email. Các tài khoản "Cookie" trên prod là tài khoản thử do
  kịch bản gRPC tạo ngày 25/11, xoá được ở đây.
- **Workspace**: `demo` → `main`; `<slug>.<domain>` mở workspace trong Chat (chip workspace ở thanh bên, cảnh báo khi chưa là thành
  viên); trang Workspace: địa chỉ, owner, thành viên + vai trò, đổi tên/slug, xoá mềm (trừ main).
- **Tri thức**: dùng chung / riêng tư (Chat → Tài liệu của tôi) / đính kèm hội thoại; tìm vector có lọc + iterative scan; danh
  sách nguồn phân trang.

**Kiểm chứng:** build + CodeGate; kịch bản 134/137 tại chỗ (3 bài tri thức cần bge-m3, chạy trên CI); xem giao diện trên server
tại chỗ: Người dùng (tạo, panel, xác nhận xoá), Workspace, Tri thức, Chat (chip, Tài liệu của tôi).
**Cần ở hạ tầng:** `Workspaces__BaseDomain` cho server và chứng chỉ + host `*.copilot.example.com` ở ingress (gitops).

## 2026-11-27 — Vai trò & quyền làm lại, mã mời, Usage theo người (C-42)

- Ma trận vai trò trong DB + trang **Vai trò & quyền** (sửa ô, thêm/xoá vai trò). Menu và trang Admin Dashboard lọc theo quyền.
- Member chỉ thấy của mình: Sessions, run, Usage; admin thấy cả workspace, chuyển "Của tôi / Cả workspace".
- Usage: tổng, theo ngày, theo người, theo agent. Sửa lỗi ngày bắt đầu mang múi giờ máy (máy không phải UTC thì lỗi).
- Người dùng: thêm / đổi vai trò / gỡ ở nhiều workspace trong panel; Thành viên: gỡ, link mời (vai trò, hạn, số lần).
- Đăng ký: mã mời (link hoặc ô nhập) → vào workspace người mời; Chat: mở link khi đã đăng nhập → tham gia, chip có ô mã mời.

**Kiểm chứng:** kịch bản `runs_and_usage_scoped_by_role`, `invites_join_workspace_and_owner_rules`,
`role_matrix_editable_by_instance_admin`; 137/140 tại chỗ (3 bài tri thức cần bge-m3); xem giao diện trên server tại chỗ.

## 2026-11-28 — Landing ở example.com, giao diện làm lại theo orca.dev (C-47)

- **Tên miền**: `Web:LandingHost` — landing ở `example.com`, `copilot.example.com/` chuyển sang đó, sub-domain workspace mở Chat,
  `/chat` trên `example.com` về host app. Cần gitops (runbook 60/02 §5).
- **Giao diện** (landing, Chat, Admin): thang zinc đối xứng sáng/tối, tím chỉ là điểm nhấn; header full-width khung 1200 px;
  bo góc 4–10 px (`--radius-xl` 8, `--radius-2xl` 10); nút phẳng, hover chỉ đổi màu (bỏ nhấc nút, viền phát sáng, đèn theo
  chuột trên thẻ); logo mới `LogoMark` + `favicon.svg` cho cả 3 app; trang đăng nhập có logo.
- **Landing**: nội dung viết lại (VI/EN); ảnh tĩnh của app → demo tương tác `Demo.tsx` (hỏi tài liệu, duyệt hành động — bấm
  Phê duyệt/Từ chối đổi kết cục, phân tích số liệu; trace chạy theo từng bước; tự chuyển cảnh, dừng khi khuất); bỏ phần câu ghim
  khi cuộn; nút sáng/tối; "130+" kịch bản (bộ đã 137+).
- **Chuyển động** (lỗi hồi quy): trước đây `prefers-reduced-motion: reduce` tắt hết, chỉ còn fade → trình duyệt trên máy bật giảm
  chuyển động trông như không có hiệu ứng. Nay luôn chạy, chế độ giảm chỉ rút ngắn quãng di chuyển.
- **Nền chấm** `DotField` (packages/ui): lưới chấm CSS + canvas chỉ vẽ chấm gần con trỏ (sáng, to, ngả tím; landing có gợn
  sóng khi bấm), dừng vẽ khi đứng yên; Chat chỉ bật ở hội thoại mới, mở hội thoại thì mờ đi.
- **Chat**: bỏ cảnh báo vàng "chưa thuộc workspace"; bubble, nút "Cuộc trò chuyện mới", nút gửi, gợi ý phẳng; theme đổi có
  cross-fade (View Transitions) qua `ThemeToggle` dùng chung; Admin và landing đọc cùng `copilot.theme`.
- **Ngôn ngữ**: mặc định EN (lựa chọn đã lưu và ngôn ngữ hồ sơ vẫn được ưu tiên).

**Kiểm chứng:** typecheck 3 app, `i18n-check`, build 3 app, `dotnet build` server 0 cảnh báo, CodeGate 0 vi phạm. Xem bằng
Chromium headless: landing tối/sáng, 1440 px và 390 px (không cuộn ngang), giảm chuyển động (chữ hero vẫn chạy), demo 3 cảnh và
nhánh Từ chối, chấm sáng theo chuột; Chat (API giả lập GetMe) tối/sáng, mở hội thoại → nền chấm tắt. **Chưa:** chạy server thật
để thử chuyển hướng tên miền (logic đơn giản, chưa có test), Safari/Firefox thật.
- **Sau review (28/11):** slogan mới "Không chỉ trả lời — kết nối tài liệu và công cụ cho mọi AI của đội bạn." / "Not just
  answers. Your docs and tools, wired into every AI your team uses." (câu mở một dòng, phần hứa màu nhạt hơn), tiêu đề tab, meta
  và footer theo cùng ý. Các phần đọc có lớp phủ mờ 78% (`.section-veil`) mờ dần 10rem ở hai đầu: chấm vẫn thấy nhưng không đè
  chữ; eyebrow rõ hơn.

## 2026-11-29 — Hồ sơ trợ lý, tri thức toàn hệ thống (C-48)

- **Bảng** `iam.workspace_profiles` + `iam.workspace_profile_sections`; proto `IdentityService.GetWorkspaceProfile`,
  `UpdateWorkspaceProfile`, `GetLandingProfile` (ẩn danh). Admin Dashboard → Cấu hình → **Hồ sơ trợ lý**.
- **Trợ lý**: `ProfileRunMiddleware` thêm `profile.about` (hồ sơ dạng văn bản); prompt chuyên gia có khối "Who you are and who
  made you" — trả lời theo ngôn ngữ người dùng, kèm link, không nhận là sản phẩm của hãng khác.
- **Tri thức toàn hệ thống**: cột `instance_wide` ở `knowledge.sources`/`chunks`; `AddSource(instance_wide)` chỉ cho quản trị viên
  hệ thống; tìm kiếm `workspace_id = @ws OR instance_wide`; tab "Toàn hệ thống" ở trang Tri thức.
- **Landing**: mục "Người làm ra Copilot" (`Maker.tsx`) khi workspace main bật hiện trên trang giới thiệu.

**Kiểm chứng:** build server + kịch bản 0 cảnh báo, CodeGate 0, `buf lint`, typecheck, i18n; xem bằng Chromium (API giả lập):
trang Hồ sơ trợ lý, mục landing. Kịch bản mới `workspace_profile_saved_read_and_given_to_the_expert`,
`knowledge_instance_wide_sources_searched_everywhere` — **chạy trên CI** (cần Postgres AGE + bge-m3).

## 2026-11-29 — Chuyển phạm vi connection model (C-49)

- `TransferConnection`: hệ thống ↔ workspace ↔ cá nhân, kiểm quyền ở cả chỗ cũ và chỗ mới; key/model/usage giữ nguyên.
- Admin Dashboard → Providers & key → thẻ "Phạm vi sử dụng" (hỏi lại khi thu hẹp); Chat → Key của tôi: chia sẻ / lấy về.

**Kiểm chứng:** kịch bản `connection_transfer_between_scopes` (người lạ không chạm được key cá nhân, viewer không lấy được key
workspace, hiển thị theo chủ mới); build 0 cảnh báo, CodeGate 0, `buf lint`, typecheck, i18n.

## 2026-11-29 — Bộ đo gọi tool (C-50)

- Evals: bộ case, hội thoại trước đó, tiêu chí `NoTools` / `Args`, Decision từng kết quả; chạy theo model × số lần lặp, ghi tiến
  độ sau mỗi case. Trang Evals: chọn bộ / model / lặp, chỉ số mỗi lần chạy (đạt, quyết định đúng, bỏ sót, sai tool, gọi thừa,
  lỗi tool, bước, thời gian), ma trận so sánh case × lần chạy. Nút "Nạp bộ đo tool (30)".
- Cách đo: Admin Dashboard → Evals → Bộ case → Nạp bộ đo tool, rồi Lần chạy → chọn model, ×3 → Chạy; lặp với model khác,
  chọn hai lần chạy để so sánh.

**Kiểm chứng:** kịch bản `eval_tool_criteria_history_and_decision` (chạy tại chỗ, 23/23 kịch bản harness), build 0 cảnh
báo, CodeGate 0, `buf lint`, typecheck, i18n; xem trang Evals với dữ liệu giả lập (ma trận so sánh).

## 2026-11-29 — Truy vết model nhỏ không gọi tool; đồ thị chạy và sơ đồ trong Chat (C-51)

**Truy vết prod** (sau PR #22 chỉ thêm bộ đo, chưa đổi hành vi): qwen3:8b không gọi tool lượt nào; "chào" nạp cả 6 plugin vì
preload quét cả lịch sử (gồm câu trả lời của chính trợ lý); "ai tạo ra bạn" → "do Microsoft phát triển" + link bịa — Chat
chạy ở workspace cá nhân không có hồ sơ, hồ sơ main chỉ có tên, không có tri thức toàn hệ thống, prompt không cấm; qwen3 vẫn
suy luận (172 đoạn) vì Ollama bỏ qua `reasoning_effort`. Suy luận **không** lộ vào câu trả lời (lưu đúng là reasoning).

**Sửa:** Route (câu hỏi mới nhất, nguyên từ) → Work (tool của nhánh, temperature 0.2) → Check (trả lời không gọi tool thì hỏi
lại một lần, câu đầu không stream) → trả lời; sự kiện node → sơ đồ trong Chat (sống và sau khi tải lại) và Admin SessionFlow
(thêm bước route/check, sửa nhãn duyệt đọc nhầm `state`). Danh tính cứng trong prompt; hồ sơ main làm mặc định; `/no_think`.

**Kiểm chứng:** kịch bản `expert_route_and_required_tool_check`, `workspace_without_profile_uses_main_identity`
(24/24 kịch bản harness tại chỗ), build 0 cảnh báo, CodeGate 0, `buf lint`, typecheck, i18n; xem sơ đồ trong Chat với dữ liệu
giả lập. **Chưa:** đo lại bằng bộ `tools` trên qwen3:8b thật (cần chạy trên prod sau khi merge).


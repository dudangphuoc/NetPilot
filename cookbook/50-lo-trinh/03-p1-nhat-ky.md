# 50/03 — Nhật ký P1

> Kế hoạch đợt ở [50/01](01-lo-trinh.md). Mỗi đợt xong ghi: làm gì, kiểm chứng bằng gì, lệch gì so với thiết kế.

## Trạng thái đợt

| Đợt | Trạng thái |
|---|---|
| 1.1 Lõi | **Xong** (2026-11-25) |
| 1.2 Dữ liệu & danh tính | **Xong** (2026-11-25) |
| 1.2b Đăng nhập phiên | **Xong** (2026-11-25) |
| 1.3 Provider + BYOK + decision model | Chưa |
| 1.4 Agent & tool | Chưa |
| 1.5 Governance & run | Chưa |
| 1.6 Kênh chat proto | Một phần: `ChatService.Stream` chạy; `Resume`, `SubmitToolResult`, `Cancel`, `OpenSession` chưa |
| 1.7 MAF adapter | Chưa |
| 1.8 DevTools | Chưa |
| 1.9 Chatbox UI | Chưa (có trang thử `wwwroot/index.html`) |
| 1.10 Eval tối thiểu | Một phần: `ScriptedChatClient` + `tools/Copilot.Scenarios` |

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

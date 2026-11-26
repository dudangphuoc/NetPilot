# 20/10 — Connector tài khoản (dùng gói đăng ký thay API key) — đề xuất

Trạng thái: **đề xuất**, chờ spike S16 và quyết định C-36. Danh sách sửa đi kèm: [50/05](../50-lo-trinh/05-can-sua.md).


**Yêu cầu:** người dùng có tài khoản Antigravity, Claude, Codex (ChatGPT), GitHub Copilot… muốn kết nối vào Copilot và dùng như model LLM, không phải tạo API key.

## 1. Điều kiện của từng hãng (kiểm 2026-11-26)

Copilot là **server tự host nhiều người dùng** — với các hãng, đó là "dịch vụ bên thứ ba / hosted", không phải app chính chủ.

| Hãng | Dùng token đăng nhập gói cá nhân trong app bên thứ ba? | Đường hợp lệ | Kết luận |
|---|---|---|---|
| **GitHub Copilot** | **Được**, qua Copilot SDK chính thức với **OAuth GitHub App**: mỗi request chạy thay người dùng đã uỷ quyền, tính vào gói Copilot của chính họ (kể cả Copilot Free). | Copilot SDK (.NET: `Microsoft.Copilot.SDK`), GA 06/2026 | **Làm.** |
| **Claude (Pro/Max)** | **Không.** Điều khoản cấm dùng token OAuth gói Free/Pro/Max ngoài Claude Code / claude.ai (kể cả Agent SDK); đã chặn thực tế từ đầu 2026. | API key Console → BYOK sẵn có | Hướng dẫn tạo key, không làm connector. |
| **Antigravity (Google)** | **Không.** Dùng OAuth Antigravity qua công cụ bên thứ ba bị coi là vi phạm, đã có tài khoản bị khoá. | API key Google AI Studio / Vertex → BYOK (OpenAI-compatible) | Hướng dẫn tạo key, không làm connector. |
| **Codex / ChatGPT** | **Không cho dịch vụ hosted.** Tài liệu Codex App Server ghi xác thực app-server chưa bao giờ được phép cho dịch vụ thương mại/hosted; chỉ app local/mã nguồn mở. | API key OpenAI → BYOK | Không làm ở server. Xem lại nếu OpenAI mở chương trình "Sign in with ChatGPT" cho bên thứ ba. |

> Lấy token OAuth của CLI/IDE chính chủ rồi gọi API của hãng từ server ta là cách các công cụ như OpenCode từng làm và **đã dẫn tới khoá tài khoản người dùng**. Copilot không làm cách đó cho bất kỳ hãng nào.

Nguồn: [GitHub Docs — Copilot SDK auth](https://docs.github.com/en/copilot/how-tos/copilot-sdk/auth/authenticate) · [GitHub Docs — GitHub OAuth cho SDK](https://docs.github.com/en/copilot/how-tos/copilot-sdk/set-up-copilot-sdk/github-oauth) · [Changelog: Copilot SDK GA](https://github.blog/changelog/2026-06-02-copilot-sdk-is-now-generally-available/) · [README copilot-sdk](https://raw.githubusercontent.com/github/copilot-sdk/HEAD/README.md) · [The Register — Anthropic cấm token gói cho công cụ bên thứ ba](https://www.theregister.com/software/2026/02/20/anthropic-clarifies-ban-on-third-party-tool-access-to-claude/5014546) · [OpenAI — Codex App Server](https://developers.openai.com/codex/app-server) · [Gemini CLI — Antigravity bans](https://github.com/google-gemini/gemini-cli/discussions/20632). Phần Anthropic và Google chủ yếu từ nguồn thứ cấp: đọc lại trang điều khoản chính thức trước khi chốt (C-36).

## 2. Thiết kế đề xuất — "Connector" là một loại kết nối thuộc **người dùng**

**Mô hình dữ liệu** (mở rộng `llm.connections`, C-18):
- `type = 'github_copilot'`; **chỉ** `owner_kind = 'user'` (CHECK ở DB). Gói cá nhân không bao giờ được dùng cho workspace/instance → không ai tiêu hạn mức của người khác.
- Lưu `access_token` + `refresh_token` (token `ghu_` của GitHub App hết hạn, có refresh) mã hoá bằng `SecretBox`, AAD = id kết nối. Làm mới token trước khi gọi.
- `ConnectionResolver` giữ thứ tự `user → workspace → instance`; người dùng chọn model "GitHub Copilot · <model>" ở chip chọn model theo lượt như model BYOK.

**Đăng nhập:** OAuth **device flow** của GitHub (không cần callback công khai — hợp server tự host sau NAT). Admin instance đăng ký một GitHub App, khai `Connectors:GitHub:ClientId` (+ secret nếu dùng web flow). Chatbox → Hồ sơ → "Kết nối GitHub Copilot": hiện mã + link `github.com/login/device`, poll tới khi xong.

**Chạy model — điểm khó nhất:** Copilot SDK là **runtime agent** (tự lập kế hoạch, tự gọi tool), không phải API "chat completion". Hai cách:

| Cách | Mô tả | Được | Mất |
|---|---|---|---|
| **A. Engine riêng (như MafLoop, C-25/C-30)** | `CopilotSdkLoop`: tắt **toàn bộ** tool chính chủ (shell, sửa file…), đăng ký tool của ta làm custom tool; permission handler của SDK gọi Governance (allow/deny). | Đúng cách SDK được thiết kế; có tool. | Checkpoint/resume không qua process mới được; duyệt HITL phải giữ session sống chờ (có timeout), khác `RunSuspended` hiện nay. |
| **B. Bọc thành `IChatClient` không tool** | Mỗi lượt = một session SDK không tool, chỉ hỏi–đáp text, stream về `TextDelta`. | Dùng lại `AgentLoop` nguyên vẹn; làm nhanh. | Không có tool, không chuyên gia động. |

**Đề xuất:** làm **B trước** (chat thuần, đủ cho nhu cầu "dùng gói thay key"), sau đó spike **A**.

**Vị trí chạy:** SDK .NET nạp runtime Rust native qua C ABI — **chưa biết có sạch Native AOT không**. Spike trước (S16):
- Sạch AOT → module `Copilot.Modules.Connectors` trong host.
- Không sạch → chạy trong sidecar JIT kiểu `Copilot.MafRunner` (gRPC loopback `copilot.plugin.v1`), hoặc dùng chế độ `copilot-runtime --server` (TCP, nhiều tenant) mà SDK hỗ trợ.

**Chi phí/usage:** request tính vào gói Copilot của người dùng (premium request), không phải tiền instance → `cost_micros = 0`, Usage hiện "gói GitHub Copilot", vẫn đếm token nếu SDK trả về.

**Với Claude / Antigravity / Codex:** trang "Kết nối" vẫn hiện thẻ của hãng, nhưng nút là **"Thêm API key"** kèm link tạo key và một dòng giải thích vì sao không đăng nhập gói được — tránh người dùng tự tìm proxy rồi bị khoá tài khoản.

## 2a. Kết quả spike S16 (2026-11-27, `tools/prototypes/spike-16`)

| Câu hỏi | Kết quả |
|---|---|
| `Microsoft.Copilot.SDK` 2.0.3 trong Native AOT? | **Đạt**: publish AOT không một cảnh báo IL |
| Runtime chạy trong tiến trình? | **Đạt**: `RuntimeConnection.ForInProcess()` (thư viện Rust qua C ABI), khởi động 3,8 s, RSS 105 MB |
| Chat thuần (cách B)? | `Mode = Empty` + `Tools.AvailableTools = []` + `Events.Streaming`; `Empty` bắt buộc `Runtime.BaseDirectory` (nơi lưu phiên) |
| Token theo từng người? | `CreateSessionOptions.GitHub.Token` (ổn định). `TokenProvider` (làm mới token) còn là API thử nghiệm `MCPSDK001` |
| Tool của ta? | `Tools.Definitions` nhận `AIFunction` của MEAI → cách A dùng lại được tool hiện có |
| Kích thước | thư viện native **358 MB** (macOS) — gấp ~3 lần ảnh `node` hiện tại |
| Gọi model thật | **chưa thử**: cần token người dùng của một OAuth GitHub App (CON-03) |

**Đề xuất cho C-36:** chạy connector trong **ảnh/tiến trình riêng** (như MAF runner, gRPC loopback) thay vì nhét vào
`copilot-server`: giữ ảnh server nhỏ, runtime Copilot lỗi không kéo sập server, và chỉ node nào bật connector mới tải 358 MB.

## 3. Công việc

| Mã | Việc | Xong khi |
|---|---|---|
| **CON-01** ✅ (§2a) | Spike S16: Copilot SDK .NET trong AOT; tắt tool chính chủ; stream text; đếm token | Biết chạy in-process hay sidecar; ghi `tools/prototypes/spike-16`. |
| **CON-02** | Quyết định **C-36** vào sổ quyết định (chỉ GitHub Copilot qua SDK chính thức; hãng khác dùng BYOK) + đọc lại điều khoản chính thức | Có dòng C-36, link điều khoản. |
| **CON-03** | Migration + proto (`ConnectGitHub`, `PollDeviceCode`, `DisconnectConnector`), lưu token mã hoá, refresh | Scenario: kết nối giả (mock device flow), token mã hoá, chỉ owner `user`. |
| **CON-04** | Provider `github_copilot` (cách B) + model trong `ListMyModels` | Chat được qua chip model; lỗi hết hạn mức hiện rõ. |
| **CON-05** | UI Chatbox "Kết nối" (thẻ từng hãng, device code), i18n | i18n-check đạt; thẻ Claude/Antigravity/Codex dẫn tới thêm API key. |
| **CON-06** | (sau) Cách A: tool qua custom tool + permission handler → Governance | Scenario tool allow/deny qua Copilot SDK. |

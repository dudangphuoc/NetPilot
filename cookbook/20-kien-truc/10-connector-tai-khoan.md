# 20/10 — Connector tài khoản (dùng gói đăng ký thay API key)

Trạng thái: **đã làm** theo [C-36](../00-tong-quan/03-quyet-dinh.md): chat (§2b) và tool của ta qua SDK (§2c). Chưa thử
với GitHub thật: cần instance đăng ký GitHub App rồi bật ([60/02 §6](../60-van-hanh/02-k3s-prod.md)).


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

## 2. Thiết kế — "Connector" là một loại kết nối thuộc **người dùng**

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

## 2b. Đã làm (2026-11-27)

```
Chatbox → Key của tôi → "Kết nối GitHub Copilot"
  StartGitHubLogin ─► github.com/login/device/code ─► mã cho người dùng (llm.connector_logins, device code niêm phong)
  PollGitHubLogin  ─► github.com/login/oauth/access_token ─► llm.connections (github_copilot, owner user, token niêm phong)
                                                            + llm.models theo Connectors:GitHub:Models
Lượt chat chọn model đó ─► ByokChatClient ─► CopilotConnectorChatClient (làm mới token trước hạn 2 phút, ghi lại DB)
  ─gRPC-Web 127.0.0.1:8092─► copilot-connector (Copilot SDK in-process, Mode Empty, không tool) ─► GitHub Copilot
```

| Phần | File |
|---|---|
| Migration | `db/llm/202611271200_connectors.sql` (type `github_copilot`, CHECK chỉ user, bảng `llm.connector_logins`) |
| Đăng nhập | `Copilot.Modules.Providers/Connectors/` — `GitHubDeviceFlow`, `StartGitHubLogin`, `PollGitHubLogin`, `ListConnectors`, `GitHubTokenSource` |
| Chat | `CopilotConnectorChatClient` (lỗi sidecar → mã provider: 401/403 → `PROVIDER_KEY_INVALID`, 429 → `RATE_LIMITED`…) |
| Sidecar | `src/Hosts/Copilot.Connector` (publish JIT: ILC trên SDK mất ~6 phút, quá ngân sách CI; analyzer AOT vẫn bật) + `deploy/node/connector.Dockerfile`; proto `copilot/connector/v1/connector.proto` |
| UI | `web/apps/chat/src/Connectors.tsx` (thẻ GitHub + thẻ Claude/Antigravity/Codex dẫn sang thêm API key) |
| Kiểm | kịch bản `connector_github_device_flow_and_chat` (GitHub giả + sidecar giả: pending → connected, token niêm phong, làm mới token, CHECK chỉ user, không tạo từ key dán) |

Cấu hình server: `Connectors:GitHub:ClientId` / `ClientSecret` / `Models` (`model:tier,…`, mặc định
`gpt-5-mini:standard,gpt-4.1:cheap,claude-sonnet-4.5:reasoning`), `Connectors:Copilot:Url` (sidecar). Thiếu ClientId
hoặc Url → thẻ hiện "máy chủ chưa bật connector".

## 2c. Tool qua Copilot SDK (CON-06, cách A)

Governance, duyệt, sự kiện và trace vẫn **ở server** (`AgentLoop`); sidecar chỉ chuyển lời gọi.

```
AgentLoop ─ChatOptions.Tools─► CopilotConnectorChatClient ─tools─► sidecar: mỗi tool là ProxyTool (AIFunction) trong phiên SDK
  model gọi tool ─► ProxyTool chờ ─► sidecar gửi tool_call (call_id "<phiên>/<n>") rồi pause ─► FunctionCallContent về AgentLoop
  AgentLoop: governance (cho / chặn / chờ duyệt) ─► chạy tool ─► gọi lại client với FunctionResultContent
  client thấy kết quả của phiên đang dừng ─► continuation_id + tool_results ─► ProxyTool trả kết quả, phiên chạy tiếp
  phiên không còn (quá 10 phút, sidecar khởi động lại) ─► FAILED_PRECONDITION ─► client mở phiên mới với bản ghi hội thoại
```

- Sidecar chỉ duyệt quyền SDK cho đúng tool đã khai (`PermissionRequestCustomTool`), từ chối mọi thứ khác; tool sẵn
  có của Copilot vẫn tắt (`AvailableTools` = danh sách tool của ta).
- Server không giữ trạng thái: id phiên nằm trong `call_id`, nên node nào nhận lượt sau cũng tiếp được (nếu cùng sidecar)
  hoặc tự mở phiên mới.
- Kịch bản: `connector_tool_runs_under_agent_loop` (tool đọc, tiếp phiên),
  `connector_tool_approval_after_session_expired` (tool có side-effect chờ duyệt, phiên hết hạn → bản ghi).

## 3. Công việc

| Mã | Việc | Xong khi |
|---|---|---|
| **CON-01** ✅ (§2a) | Spike S16: Copilot SDK .NET trong AOT; tắt tool chính chủ; stream text; đếm token | Biết chạy in-process hay sidecar; ghi `tools/prototypes/spike-16`. |
| **CON-02** ✅ | Quyết định **C-36** vào sổ quyết định (chỉ GitHub Copilot qua SDK chính thức; hãng khác dùng BYOK) + đọc lại điều khoản chính thức | Có dòng C-36, link điều khoản. |
| **CON-03** ✅ | Migration + proto (`ConnectGitHub`, `PollDeviceCode`, `DisconnectConnector`), lưu token mã hoá, refresh | Scenario: kết nối giả (mock device flow), token mã hoá, chỉ owner `user`. |
| **CON-04** ✅ | Provider `github_copilot` (cách B) + model trong `ListMyModels` | Chat được qua chip model; lỗi hết hạn mức hiện rõ. |
| **CON-05** ✅ | UI Chatbox "Kết nối" (thẻ từng hãng, device code), i18n | i18n-check đạt; thẻ Claude/Antigravity/Codex dẫn tới thêm API key. |
| **CON-06** ✅ (§2c) | Cách A: tool qua custom tool + permission handler → Governance | Scenario tool allow/deny qua Copilot SDK. |

## 5. Hướng ngược — provider vào harness qua MCP (C-37)

Cách cũ: `ChatUI → harness → provider` — harness cầm token gói của người dùng để gọi model; với Claude và Antigravity
cách này **bị cấm** (§1). Đảo lại:

```
Claude Code / Claude Desktop / Antigravity / Codex ─┐
  (app chính chủ trên máy người dùng, gói của họ)    │  MCP Streamable HTTP  https://api.<d>/mcp
                                                     │  Authorization: Bearer <API key cá nhân>
Chatbox ────────────────────────────────────────────┴──► harness: tool, tri thức, agent, governance, duyệt, audit, phiên
```

**Đã chốt (người dùng, 2026-11-27):**
1. **Chỉ MCP** — app của hãng gọi vào harness; không làm bridge chạy CLI hộ người dùng.
2. **Xác thực bằng API key cá nhân** (đã có, `api.<d>`); OAuth 2.1 của MCP (đăng nhập bằng trình duyệt) là điểm cộng, làm sau.
3. **Lưu mọi lời gọi tool** thành phiên; lưu **cả nội dung chat** là điểm cộng — MCP không gửi nội dung chat, phải
   dùng hook của từng app (vd. Claude Code `UserPromptSubmit` / `Stop`) đẩy về harness.

**Thiết kế:**
- Model và vòng lặp agent chạy trong app hãng (tính vào gói của người dùng); harness **không gọi** model của hãng.
- `tools/list` = tool người dùng được dùng trong workspace của key: plugin (file, báo cáo, vision, giờ/thời tiết),
  tìm tri thức, tool MCP của workspace, agent-as-tool (`ask_agent`). Mỗi `tools/call` đi qua governance như trong
  `AgentLoop`: cho / chặn / **chờ duyệt** (hỏi ngay trong app nếu client hỗ trợ MCP elicitation, không thì thẻ duyệt
  ở Chatbox; quá hạn → trả lỗi `GOV_APPROVAL_TIMEOUT` cho model).
- Mỗi phiên MCP (`Mcp-Session-Id` + `clientInfo` như `claude-code`) là một **phiên** của harness: người dùng, app,
  các lời gọi tool (tham số, kết quả, thời gian, chi phí), hiện trong Admin Dashboard `/sessions` cạnh hội thoại Chatbox
  (FIX-16/17). Nội dung chat từ hook (nếu có) gắn vào cùng phiên.

| Mã | Việc | Xong khi |
|---|---|---|
| **MCP-01** ✅ | Endpoint `/mcp` (Streamable HTTP, AOT) xác thực bằng API key cá nhân; `tools/list` theo quyền + workspace | Claude Code `claude mcp add --transport http copilot https://api.<d>/mcp --header "Authorization: Bearer …"` thấy tool |
| **MCP-02** ✅ | `tools/call` qua governance (cho / chặn); ghi phiên + từng lời gọi | Kịch bản: tool đọc chạy, tool bị chặn trả lỗi, phiên có đủ lời gọi |
| **MCP-03** ✅ | Chờ duyệt: elicitation nếu client hỗ trợ, không thì thẻ duyệt Chatbox; hạn chờ | Kịch bản tool side-effect: duyệt → chạy, từ chối / quá hạn → lỗi |
| **MCP-04** ✅ | Tri thức + `ask_agent` (agent của workspace chạy như một tool, model BYOK/Ollama của harness) | Claude Desktop hỏi tài liệu nội bộ, trích nguồn |
| **MCP-05** ✅ | Admin Dashboard: phiên từ app hãng (biểu tượng app, người dùng, lời gọi tool) | Cùng trang với FIX-16/17 |
| **MCP-06** ✅ | (cộng) Nội dung chat: endpoint nhận lượt chat theo phiên + gói hook cho Claude Code (Codex `notify` nếu được) | Phiên Claude Code hiện cả câu hỏi / trả lời |
| **MCP-07** ✅ | (cộng) OAuth 2.1 cho MCP (metadata + đăng ký client động + đăng nhập trình duyệt) | Claude Desktop thêm connector bằng URL, đăng nhập không cần dán key |

### 5a. Đã làm MCP-01/02 (2026-11-27)

- `POST /mcp` (`src/Channels/Copilot.Channels.Connect/Mcp/`): JSON-RPC 2.0, mỗi request một response JSON;
  `initialize` (trả `Mcp-Session-Id`), `ping`, `tools/list`, `tools/call`; notification → 202; `GET` → 405;
  `DELETE` đóng phiên. Tự viết (không dùng `ModelContextProtocol.AspNetCore`) vì phiên của SDK nằm trong RAM từng node —
  ở đây **mã phiên = mã run trong DB**, node nào cũng phục vụ được; AOT sạch.
- Nghiệp vụ ở `Copilot.Modules.Runs/Mcp/McpSessions`: workspace = workspace của key (hoặc header
  `X-Copilot-Workspace`), tool = `ToolCatalog` trừ meta-tool của chuyên gia động (lọc thêm bằng `Mcp:Tools`), mỗi lời
  gọi qua tool middleware (kill switch, policy): chặn → `GOV_DENIED`, cần duyệt → `GOV_APPROVAL_REQUIRED` (MCP-03 sẽ
  chờ duyệt thật). Phiên là run `mcp:<app>` với sự kiện `ToolCall*` → hiện ngay trong Admin Dashboard Sessions.
- Gọi tool dùng chung `ToolInvoker` với `AgentLoop` (timeout, span `agent.tool_call`).
- Chatbox → Key của tôi → "Dùng Copilot từ Claude Code, Codex, Antigravity": tạo key `MCP · <app>` của workspace, hiện
  một lần kèm cấu hình chép sẵn, thu hồi.

| App | Cấu hình (key `cpk_…` tạo ở Chatbox) |
|---|---|
| Claude Code | `claude mcp add --transport http copilot https://api.copilot.example.com/mcp --header "Authorization: Bearer cpk_…"` |
| Claude Desktop | `claude_desktop_config.json` → `npx -y mcp-remote <url> --header "Authorization: Bearer cpk_…"` (Desktop chỉ nối URL trực tiếp khi có OAuth — MCP-07) |
| Codex | `~/.codex/config.toml` → `[mcp_servers.copilot]` `url` + `http_headers` |
| Antigravity | `mcp_config.json` → `serverUrl` + `headers` |

Kiểm: kịch bản `mcp_session_tools_governed_and_recorded`; thử HTTP thật trên stack local (401 có `WWW-Authenticate`,
initialize/list/call/notification 202/GET 405/DELETE, phiên ghi đủ sự kiện). Chưa thử bằng chính Claude Code/Codex.

### 5b. Đã làm MCP-03…07 (2026-11-27)

- **MCP-03 chờ duyệt:** tool cần duyệt → ghi approval + `ApprovalRequested`, phiên chuyển "Chờ duyệt", lời gọi HTTP chờ
  tối đa `Mcp:ApprovalWaitSeconds` (mặc định 110 s, dưới hạn tool của client). Duyệt ở **Chatbox** (thẻ nổi góc phải,
  `ListApprovals` với `workspace_id` rỗng = approval MCP của chính mình) hoặc Admin Dashboard → chạy (tham số sửa được dùng);
  từ chối → `GOV_REJECTED`; quá hạn → approval thành rejected, `GOV_APPROVAL_TIMEOUT`. `DecideApproval` không xếp
  hàng resume cho run `mcp:*`. Chưa làm elicitation (cần luồng SSE; endpoint hiện trả JSON).
- **MCP-04:** `knowledge_search` đã có trong `tools/list`; thêm `ask_agent {question, agent?}` — agent của workspace
  (mặc định `auto`) chạy trên model của harness, trả `{answer, tools_used}`; cần duyệt bên trong → báo lỗi, hỏi trong Chat.
- **MCP-05 / FIX-16/17:** Admin Dashboard Sessions gộp run theo hội thoại (một dòng một thread, nhãn "N lượt", nhãn
  `MCP · <app>`); `RunService.GetSession(run_id)` trả mọi run + cây tin nhắn của thread → trang run hiện cả cuộc hội
  thoại, lượt đang xem có trace đầy đủ, lượt khác mở được.
- **MCP-06:** `POST /mcp/hooks/{app}` (API key): Claude Code hook `type: http` (`UserPromptSubmit` → câu hỏi, `Stop` →
  `last_assistant_message`), Codex `notify` (`agent-turn-complete`). Mỗi phiên của app (session_id / thread-id) là một
  phiên `mcp:<app>` (thread `hook:<id>`), sự kiện `ExternalMessage`; câu hỏi đầu làm tiêu đề. Cấu hình chép sẵn ở Chatbox.
  Phiên hook và phiên tool MCP là hai dòng riêng (MCP không gửi session_id của app).
- **MCP-07 OAuth 2.1 không trạng thái:** `/.well-known/oauth-protected-resource`, `/.well-known/oauth-authorization-server`,
  `/oauth/register` (client_id = blob ký HMAC chứa tên + redirect_uris), `/oauth/authorize` → trang đồng ý
  `<d>/chat/connect` (chọn workspace) → code ký HMAC 2 phút + PKCE S256 → `/oauth/token` cấp **API key cá nhân**
  `MCP · <client> · <jti>` (tên làm code chỉ dùng một lần; thu hồi ở Key của tôi). 401 của `/mcp` có `resource_metadata`.

Kiểm: kịch bản `mcp_session_tools_governed_and_recorded` (duyệt có sửa / từ chối / quá hạn),
`mcp_ask_agent_answers_on_harness_model`, `mcp_oauth_code_becomes_one_key`, `mcp_hooks_store_app_conversation`,
`chat_second_turn_sends_history` (GetSession). Chưa thử bằng chính Claude Desktop/Claude Code/Codex.

### 5c. Ngữ cảnh qua MCP (C-56)

`/mcp` mở thêm ngữ cảnh làm việc ([20/09](09-tri-thuc.md#ngữ-cảnh-làm-việc-c-56)) để app của thành viên dùng chung một kho luật, kỹ năng, quy ước.
`initialize` khai thêm năng lực `resources` (`subscribe: false`, `listChanged: false`) và `prompts` (`listChanged: false`); `instructions` nhắc
rằng ngữ cảnh có ở resource `context://`, prompt kỹ năng và tool `context_list` / `context_get` / `context_search`.

| Phương thức | Trả | Ghi chú |
|---|---|---|
| `resources/list` | `uri` (`context://{layer}/{pack}/{path}`), `name` = tiêu đề, `description` = tóm tắt, `mimeType` `text/markdown` | Trang 100; `params.cursor` = URI cuối trang trước (phải là chuỗi, sai → `-32602`), còn thì có `nextCursor` |
| `resources/read` | `contents[0]` gồm `uri`, `mimeType`, `text` = nội dung | Thiếu `uri` → `-32602`; URI sai dạng hoặc không thấy → `-32002` (`KNOWLEDGE_CONTEXT_NOT_FOUND: …`) |
| `resources/templates/list` | Ba mẫu `context://shared/{pack}/{path}`, `context://workspace/{pack}/{path}`, `context://personal/{pack}/{path}` | |
| `prompts/list` | Mỗi item loại `skill` một prompt, tên `{layer}.{pack}.{slug}`, tham số `task` (không bắt buộc) | Tối đa 500 |
| `prompts/get` | `description` + một tin `user` chứa nội dung kỹ năng, thêm `Task: <task>` khi có | Tên lạ → `-32602` (`KNOWLEDGE_CONTEXT_NOT_FOUND: …`) |
| `tools/call` `context_list` / `context_get` / `context_search` | Như tool cho model | Có trong `tools/list` khi `Mcp:Tools` cho phép (mặc định `*`) |

- `slug` lấy từ tiêu đề item: chữ thường, ký tự ngoài `a-z0-9` thành `-`, tối đa 64 ký tự, rỗng thì `skill`. Trùng tên thì thêm `-2`, `-3`…
- Lọc theo key: workspace = workspace của key (hoặc header `X-Copilot-Workspace`), người = chủ key. Key không gắn workspace và không có header → chỉ thấy lớp `shared`.
  Lớp cá nhân chỉ chủ key thấy, trong đúng workspace đó.
- Mọi yêu cầu `/mcp` kiểm workspace trước khi xử lý; lỗi trả JSON-RPC `-32602` với thông điệp `<mã>: …`:
  - key gắn workspace khác với header → `MCP_WORKSPACE_KEY`;
  - người dùng không còn quyền `workspace.read` ở workspace của key hoặc của header → `IAM_PERMISSION_DENIED`.
- `resources/*`, `prompts/*` chỉ đọc, không cần `Mcp-Session-Id`, không qua governance và không ghi vào phiên MCP. `tools/call context_*` đi như mọi tool:
  cần `Mcp-Session-Id`, qua governance và được ghi.
- Đọc qua `resources/read`, `prompts/get`, `context_get`, `context_search` đánh dấu item đã dùng (hết stale).

### 5d. Project và task qua MCP (C-71)

App ngoài (Claude Code, Codex…) làm việc trên Projects/Tasks qua `/mcp` bằng mười tool; tool nào cũng nhận `project` = id hoặc key
(để rỗng được khi người gọi chỉ thấy đúng một project). Cách nối Claude Code: [60/04](../60-van-hanh/04-mcp-task-claude-code.md).

| Tool | Gọi | Ghi chú |
|---|---|---|
| `list_projects` | `ListTaskProjectsQuery` | Project mà chủ key là thành viên; key gắn workspace chỉ thấy project của workspace đó |
| `list_tasks` | `ListProjectItemsQuery` + bộ lọc nhanh | `status` (tên, cách dấu phẩy), `assignee` (`me`, id người, email, tên), `iteration` (`current`, id, tên), `query` (chữ trong tiêu đề/key); 200 dòng một trang, `page` từ 0. Dùng view đầu tiên không có bộ lọc lưu sẵn |
| `get_task` | `GetTaskItemQuery` / `GetTaskItemByKeyQuery`, `ListTaskCommentsV2Query`, `ITaskPrSource` | Mô tả đầy đủ, bình luận, PR đã gắn; `task` = id hoặc key (không phân biệt hoa thường) |
| `create_task` | `CreateTaskItemCommand` | `status`, `priority`, `labels`, `assignee`, `iteration`, `estimate_minutes` |
| `update_task` | `UpdateTaskItemCommand` | Rỗng = giữ nguyên; `none` xoá assignee, priority, iteration, estimate |
| `add_comment` | `AddTaskCommentCommand` | Markdown |
| `log_time` | `AddTaskWorklogCommand` | `minutes` kết thúc lúc gọi, `note` |
| `link_pr` | `LinkTaskPrCommand` (module Tasks.GitHub) | `repo` = `owner/name` của repo đã nối, `number` |
| `pull_jira_issue` | `PullJiraIssuesCommand` với `project_id` (module Tasks.Jira) | `keys` cách dấu phẩy; qua kết nối Jira gắn với project |
| `delete_tasks` | `DeleteTaskItemsCommand` | Xoá mềm (C-70); `tasks` = id/key cách dấu phẩy, tối đa 500 |

- Mỗi lời gọi chạy trong scope DI riêng, đăng nhập bằng **chủ key** (không mang quyền admin instance), workspace của phiên MCP làm `KeyWorkspaceId`,
  nên `ProjectAccess` áp như trên web: không là thành viên → `TASKS_PROJECT_NOT_FOUND`; vai trò `read` mà ghi → `TASKS_PROJECT_ROLE` / `IAM_PERMISSION_DENIED`.
- Tool ghi khai side effect → đi governance như mọi tool MCP: không có luật cho phép thì chờ duyệt (`default-side-effect`), duyệt ở Chatbox.
- Lỗi nghiệp vụ trả `{"error":"<MÃ>: …"}` trong kết quả tool; tiêu đề, mô tả, bình luận bọc thẻ nội dung không tin cậy như tool `task_*`.
- Tool `task_*` cũ (gắn một workspace project) giữ nguyên cho Chat; bộ mới dùng được từ mọi workspace, không cần header.
- Kiểm: kịch bản `tasks_mcp_http_round_trip_and_denial` gọi `/mcp` qua HTTP của host thật bằng API key (tools/list, create → update → comment → get, list, xoá;
  thành viên `read` bị từ chối ghi, key gắn workspace không thấy project khác). Host kịch bản CI dùng chung `Security:TokenPepper` với fixture để key fixture cấp hợp lệ trên host.

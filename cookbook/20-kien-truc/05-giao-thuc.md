# 20/05 — Giao thức và kênh

Quyết định nền: C-10 (proto là hợp đồng duy nhất, kể cả chat), C-19 (plugin gRPC cho MAF runner).

## 1. Bảng kênh

| Kênh | Định dạng | Ai dùng | Phase |
|---|---|---|---|
| **Connect / gRPC-Web** (`proto/copilot/v1`) | Protobuf | Chatbox, Admin Dashboard, CLI, SDK .NET | P1 |
| **Plugin gRPC** (`proto/copilot/plugin/v1`) | Protobuf | MAF runner, plugin lớn | P1 (MAF runner nếu cần) |
| **MCP client** (HTTP / stdio) | JSON-RPC (chuẩn MCP) | Tools module gọi plugin MCP | P1 (HTTP) · P2 (stdio) |
| **MCP server** `POST /mcp` | JSON-RPC (chuẩn MCP): tool, resource `context://…`, prompt theo kỹ năng (C-56) | App và agent ngoài | P2 |
| **A2A** `/a2a/{agent}` + agent card | JSON-RPC (chuẩn A2A) | Agent khác | P2 |
| AG-UI / OpenAI-compatible | JSON | Chỉ khi cần tương thích CopilotKit / công cụ OpenAI | P3, dạng adapter |

MCP và A2A là giao thức của bên ngoài nên giữ JSON theo chuẩn; mọi kênh **của ta** là proto.

## 2. Kênh chat (thay AG-UI)

```proto
service ChatService {
  // Bắt đầu hoặc tiếp tục một lượt; stream sự kiện tới khi run kết thúc hoặc dừng chờ (duyệt / tool client).
  rpc Stream(StreamRequest) returns (stream AgentEvent);
  // Nối lại stream của một run đang chạy từ sự kiện sau after_seq.
  rpc Resume(ResumeRequest) returns (stream AgentEvent);
  // Gửi kết quả tool phía client; run tiếp tục, client gọi Resume để nhận tiếp.
  rpc SubmitToolResult(SubmitToolResultRequest) returns (SubmitToolResultResponse);
  rpc Cancel(CancelRequest) returns (CancelResponse);
  rpc OpenSession(OpenSessionRequest) returns (OpenSessionResponse);   // embed key → token phiên cps_
}

message StreamRequest {
  string agent = 1;                       // "support-triage" hoặc "support-triage@3"
  string thread_id = 2;                   // rỗng = thread mới
  repeated ChatMessage messages = 3;      // thường chỉ message user mới
  repeated ClientTool client_tools = 4;   // tool phía client: name, description, json_schema
  google.protobuf.Struct state = 5;       // trạng thái dùng chung agent ↔ UI
  map<string, google.protobuf.Value> context = 6;   // ngữ cảnh app chủ (trang hiện tại…)
}
```
- `AgentEvent` (`events.proto`) là `oneof` của bảng sự kiện ở [20/04 §2](04-agent-runtime.md); mỗi sự kiện có `run_id`, `seq`, `at`.
- Stream gửi `Heartbeat` mỗi 20 s (như t-platform D-13) để Nginx/proxy không cắt.
- HITL là sự kiện chuẩn `ApprovalRequested` / `ApprovalResolved` — không cần "custom event".
- Trình duyệt: Connect-ES (`@connectrpc/connect-web`) qua gRPC-Web như web t-platform.

## 3. Service quản trị (P1)

| Service | RPC chính |
|---|---|
| `AgentService` | `ListAgents`, `GetAgent`, `CreateDraft`, `UpdateDraft`, `Publish`, `Archive`, `DiffVersions`, `ImportManifest`, `ExportManifest` (gồm cả agent `kind = maf`, chỉ đọc manifest) |
| `ProviderService` | `ListConnections`, `CreateConnection` (owner: instance/workspace/user), `RotateKey`, `TestConnection`, `ListModels`, `SetTierDefault`, `GetUsage` (theo chủ key), `TryDecision` (thử câu hỏi có kiểu với decision model) |
| `ToolService` | `ListTools`, `DescribeTool`, `InvokeTool` (thử, vẫn qua governance), `RegisterPlugin`, `ListPlugins` |
| `RunService` | `WatchRun`, `GetRun`, `ListRuns`, `GetTrace`, `CancelRun`, `ResumeRun`, `ReplayRun` |
| `ThreadService` | `ListThreads`, `GetThread`, `DeleteThread` |
| `GovernanceService` | `ListPolicies`, `SavePolicy`, `ListApprovals`, `Approve`, `Reject`, `SetKillSwitch` |
| `EvalService` | `ListEvalSets`, `SaveEvalSet`, `RunEval`, `WatchEvalRun`, `CompareEvalRuns` |
| `IdentityService` | `GetMe`, `ListApiKeys`, `CreateApiKey`, `CreateEmbedKey`, `RevokeKey` |

## 4. Plugin gRPC (`copilot.plugin.v1`)
Server ↔ plugin trên một kết nối hai chiều (plugin là server gRPC trên socket unix/loopback do host cấp, như go-plugin của aegis-kernel):

| RPC | Hướng | Mục đích |
|---|---|---|
| `Handshake` | server → plugin | Phiên bản, loại plugin (`maf_runner`, `tools`, `connector`), năng lực |
| `ListAgents` / `RunAgent` (stream `AgentEvent`) / `CancelAgent` | server → plugin | Chạy agent MAF trong runner |
| `ListTools` / `InvokeTool` | server → plugin | Tool do plugin cung cấp |
| `CallHostModel` (stream) / `CallHostTool` | plugin → server | Agent trong runner gọi model (BYOK) và tool của server — governance, quota, trace áp ở server |

## 5. MCP server (P2)
Như t-platform `McpServer`: agent `published` có cờ `exposeAsMcp` → tool MCP `ask_<agent_key>`; tool nội bộ có cờ `public` cũng có thể lộ ra. Auth bằng API key người dùng.
Đã làm: [20/10](10-connector-tai-khoan.md#5a-đã-làm-mcp-0102-2026-11-27) §5a–§5b; ngữ cảnh làm việc (`resources/*`, `prompts/*`, tool `context_*`): §5c.

## 6. Phiên bản
Proto `copilot.v1` / `copilot.plugin.v1`; đổi phá vỡ → `v2` song song. Gate `buf breaking` so với baseline `proto/baseline.binpb` (cách làm của t-platform).

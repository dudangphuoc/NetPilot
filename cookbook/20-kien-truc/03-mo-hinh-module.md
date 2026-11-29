# 20/03 — Mô hình module

Quyết định nền: C-07, C-08. Gộp ý tưởng `modules.json` (t-platform) và `platform.json` (aegis-kernel).

## 1. Ba loại phần mở rộng

| Loại | Biên dịch cùng host? | Ví dụ | Khi nào dùng |
|---|---|---|---|
| **Module** | Có (project .NET, AOT) | Providers, Agents, Governance, Memory | Năng lực lõi, cần DB, cần hiệu năng |
| **Tool pack** | Có (thư viện chỉ chứa `[AgentTool]`) | `Copilot.Tools.Http`, `Copilot.Tools.Time` | Tool đơn giản, không cần schema DB |
| **Plugin tiến trình ngoài** | Không (MCP/gRPC) | browser (Playwright), github, slack, tool viết bằng Python/Node | Thư viện nặng/không AOT, ngôn ngữ khác, thêm lúc chạy |

## 2. Hợp đồng module

```csharp
[assembly: HarnessModule(typeof(GovernanceModule))]

public sealed class GovernanceModule : IHarnessModule
{
    public static ModuleInfo Info { get; } = new("governance", Layer.Foundation, version: "0.1.0");
    public static void Register(IServiceCollection services, IConfiguration config) { … }      // DI, options (binding generator)
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) { … }                      // tuỳ chọn
}
```
- Generator của host đọc mọi `[assembly: HarnessModule]` trong assembly được tham chiếu, sinh `AddCopilotModules()` / `MapCopilotModules()` theo **thứ tầng** — không quét assembly lúc chạy.
- Module đóng góp cho runtime qua **điểm mở rộng** (đăng ký DI có kiểu):

| Điểm mở rộng | Interface | Ví dụ module cung cấp |
|---|---|---|
| Nguồn model | `IChatClientFactory` → `IChatClient` (MEAI) theo chủ key BYOK | Providers |
| Nguồn quyết định | `IDecisionClientFactory` → `IDecisionClient` (TypeSafe / System One) theo chủ key BYOK | Providers |
| Nguồn tool | `IToolSource` → `AIFunction` (MEAI) | Tools (nội bộ, MCP), Connectors |
| Nguồn agent | `IAgentSource` → agent manifest **hoặc** `AIAgent` (MAF) | Agents, Maf |
| Middleware run / model / tool | `IRunMiddleware`, `DelegatingChatClient` (MEAI), `IToolMiddleware` | Governance, Observability, Providers (quota) |
| Context provider | `IContextProvider` (trước run: thêm ngữ cảnh; sau run: ghi nhớ) — tương thích `AIContextProvider` của MAF nếu spike đạt | Memory, Knowledge |
| Store | `IRunStore`, `IThreadStore`, `IApprovalStore`, `IAgentCatalog` | Runs, Agents |
| Channel | `IChannel` (map endpoint / service proto) | Connect, Mcp, A2A |

## 3. `modules.json` (gốc repo)

```json
{
  "layers": ["Kernel", "Foundation", "Core", "Products", "Channels"],
  "modules": {
    "identity":   { "layer": "Kernel",     "schema": "iam",   "spec": "cookbook/40-module/H01-identity.md" },
    "providers":  { "layer": "Foundation", "schema": "llm",   "uses": ["identity"], "api": ["ResolveModel"] },
    "tools":      { "layer": "Foundation", "schema": "tools", "api": ["ListTools", "DescribeTool"] },
    "governance": { "layer": "Foundation", "schema": "gov",   "uses": ["tools"], "permissions": ["gov.policy.write", "gov.approve"],
                    "flags": { "audit_only": false } },
    "agents":     { "layer": "Foundation", "schema": "agents","uses": ["providers", "tools", "governance"] },
    "memory":     { "layer": "Core",       "schema": "mem",   "uses": ["providers"] },
    "runs":       { "layer": "Core",       "schema": "runs",  "uses": ["agents", "governance"] },
    "workflows":  { "layer": "Products",   "schema": "wf",    "uses": ["runs", "agents"] },
    "evals":      { "layer": "Products",   "schema": "evals", "uses": ["runs", "agents"] },
    "maf":        { "layer": "Products",   "schema": "maf",   "uses": ["agents", "tools", "runs"], "flags": { "in_process": true } },
    "connect":    { "layer": "Channels",   "uses": ["runs", "agents", "identity", "providers", "tools", "governance", "evals"] }
  }
}
```
Trường: `layer`, `schema` (schema Postgres duy nhất module được chạm), `uses` (module được gọi), `api` (method công khai), `permissions`, `flags` (mặc định, ghi đè theo môi trường), `audit` (bảng/cột cần audit, cột bí mật — từ aegis), `spec`.

**CodeGate** kiểm: phụ thuộc chỉ đi xuống tầng hoặc ngang tầng không vòng; SQL của module chỉ chạm `schema` của nó; gọi chéo chỉ qua `api`; mỗi module có file spec.

## 4. Plugin tiến trình ngoài
- Khai trong cấu hình hoặc qua API (`ToolsService.RegisterPlugin`): `{ key, transport: stdio|http, command|url, env, allowedTools, trust: builtin|reviewed|untrusted }`.
- Host (stdio) khởi chạy tiến trình, `initialize` MCP, đọc `tools/list`, đăng ký tool với tiền tố `<plugin>__`; theo dõi sức khoẻ, khởi động lại theo backoff.
- Mọi tool plugin mặc định `side_effect` (phải qua governance) trừ khi plugin khai `readOnlyHint` **và** `trust` ≥ `reviewed`.
- **Plugin gRPC** `copilot.plugin.v1` cho năng lực lớn hơn tool: `Handshake` (khai loại plugin, phiên bản, năng lực), `ListAgents` / `RunAgent` (stream `AgentEvent`), `ListTools` / `InvokeTool`, và kênh ngược `CallHostTool` để plugin gọi tool của server (qua governance). Loại đầu tiên: **MAF runner** (P1, nếu spike S3 không đạt AOT).
- P3: plugin gRPC đóng gói + ký ed25519 + hot-swap theo mẫu aegis-kernel.

## 5. Host
P1 chỉ có **một host server** (C-17). Chế độ nhúng Copilot vào app khác **không làm bây giờ**; khi cần sẽ thiết kế thêm dạng **plugin** (vd. gói client mỏng + plugin gRPC để app khác cung cấp tool/agent cho server, hoặc runner nhúng) — đường mở được giữ vì lõi Harness không phụ thuộc DB/ASP.NET.

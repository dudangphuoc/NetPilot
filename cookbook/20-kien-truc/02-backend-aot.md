# 20/02 — Backend .NET Native AOT (không EF Core)

Quyết định nền: C-01, C-02, C-04, C-06, C-09. Chuẩn gốc: [t-platform 20/02](../../../t-platform/cookbook/20-kien-truc/02-backend-dotnet-aot.md).

## 1. Ràng buộc build
Copy nguyên từ t-platform: `Directory.Build.props` (`net11.0`, C# 15, `IsAotCompatible`, `TreatWarningsAsErrors`, IL2026/IL3050/… là lỗi, `runtime-async=on`, `InvariantGlobalization`, `JsonSerializerIsReflectionEnabledByDefault=false`, `EnableConfigurationBindingGenerator`), `Directory.Packages.props` (CPM + lock file), `global.json` (SDK 11.0.100), `BannedSymbols.txt`.

Bổ sung `BannedSymbols.txt`:
- `System.Text.Json.JsonSerializer.Serialize/Deserialize` overload không `JsonTypeInfo`.
- Namespace `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore.Mvc`, `Newtonsoft.Json`.

Host (`Copilot.Server`, `Copilot.Cli`): `<PublishAot>true</PublishAot>`. Ngoại lệ duy nhất: `Copilot.MafRunner` (nếu cần) là tiến trình JIT để chạy agent MAF không AOT — nằm ngoài server, nói gRPC (C-19). CI publish AOT mọi host trên `linux-x64`, `linux-arm64`, `osx-arm64`; **một cảnh báo IL = build đỏ**.

## 2. Cấu trúc solution (đề xuất)

```
Copilot.slnx · Directory.Build.props · Directory.Packages.props · BannedSymbols.txt · global.json · modules.json
proto/copilot/v1/*.proto                         # hợp đồng API quản trị + Admin Dashboard + sự kiện (20/05)
src/
  Framework/                                     # copy từ t-platform, đổi namespace
    Copilot.Contracts/                           # mã sinh từ proto
    Copilot.Cqrs/ + .Generators/
    Copilot.Data/ + .Generators/                 # session, [SqlQuery]
    Copilot.Security/                            # SecretBox, hash token, HMAC
    Copilot.Hosting/                             # gRPC/Connect wiring, auth, health, OTel, stream broker
  Harness/                                       # LÕI — không phụ thuộc DB/ASP.NET/module; kiểu dữ liệu lấy từ MEAI/MAF (C-05, C-06)
    Copilot.Harness.Abstractions/                # AgentEvent, RunContext, IRunMiddleware/IToolMiddleware, store interfaces
                                                 # (model = IChatClient, tool = AIFunction, agent MAF = AIAgent)
    Copilot.Harness/                             # AgentLoop, pipeline, checkpoint, template renderer, policy core
    Copilot.Harness.Generators/                  # [AgentTool] → lớp con AIFunction; [HarnessModule] → đăng ký
    Copilot.Harness.Testing/                     # ScriptedChatClient (IChatClient giả lập), assert sự kiện, eval offline
  Modules/                                       # mỗi module một project (20/03)
    Copilot.Modules.Identity/ · .Providers/ · .Tools/ · .Agents/ · .Governance/ · .Memory/
    Copilot.Modules.Runs/ · .Observability/ · .Workflows/ · .Knowledge/ · .Evals/ · .Maf/ · .Connectors.*/
  Channels/
    Copilot.Channels.Connect/                    # mọi service proto: Chat, Run, Agent, Provider, Tool, Governance, Eval, Identity
    Copilot.Channels.Mcp/ · .A2A/                # P2
  Hosts/
    Copilot.Server/                              # host AOT duy nhất: ráp module + channel, background
    Copilot.MafRunner/                           # tiến trình JIT riêng (C-30): nạp plugins/*.dll có [CopilotAgent], nói copilot.plugin.v1
    Copilot.Cli/                                 # copilot db …, copilot agent push/pull, copilot eval run
  Sdk/
    Copilot.Maf.Sdk/                             # để viết agent MAF cho runner: [CopilotAgent], MafAgentContext, HostChatClient
samples/
  Copilot.MafAgents.Samples/                     # plugin mẫu cho runner (agent `briefing`); không phải module, không vào Server
sdk/
  dotnet/Copilot.Sdk/                            # (P2) client Connect cho app .NET
  js/                                            # @copilot/client (Connect-ES, proto), @copilot/react
plugins/                                         # MCP server ngoài (không buộc AOT): browser, github, wiki, slack…
web/
  apps/admin-dashboard/                                 # React SPA
  apps/chat/                                     # Chatbox UI (C-23)
  packages/client/                               # Connect-ES client: stream, nối lại, duyệt
  packages/ui/                                   # hệ thiết kế dùng chung (từ t-platform web)
tools/ Copilot.CodeGate/ · Copilot.DocGen/
db/<schema>/                                     # script migration theo module
cookbook/
```

Quy tắc phụ thuộc:
- `Harness.*` chỉ phụ thuộc `Harness.Abstractions` + BCL (+ MEAI nếu C-06 đạt).
- `Modules.*` phụ thuộc `Framework` + `Harness.Abstractions`; gọi module khác **chỉ qua API khai trong `modules.json`** hoặc hàng đợi của module đó.
- `Channels.*` phụ thuộc `Harness` + module cần thiết; không chứa nghiệp vụ.
- `Hosts` chỉ ráp.

## 3. CQRS, dữ liệu, hàng đợi
Giữ nguyên t-platform:
- Command/Query + handler `ValueTask`, generator sinh `AddGeneratedHandlers()` và dispatcher `switch`.
- **Đọc code sinh ra** (bản Debug ghi ra đĩa, `EmitCompilerGeneratedFiles` trong `Directory.Build.props`): sau `dotnet build`,
  mở `src/<project>/obj/Debug/net11.0/generated/`:
  | Generator | File | Nội dung |
  |---|---|---|
  | `CqrsGenerator` | `Copilot.Cqrs.Generators/…/Cqrs.g.cs` | `AddGeneratedHandlers()` + `GeneratedDispatcher` (một `switch` gọi `Pipeline.Run`) |
  | `SqlGenerator` | `Copilot.Data.Generators/…/<Type>.Sql.g.cs` | thân hàm `[SqlQuery]`: `NpgsqlCommand`, gán `@param`, đọc từng cột vào record |
  | `ModuleGenerator` | `Copilot.Harness.Generators/…/CopilotModules.g.cs` (project host) | `AddCopilotModules()` gọi `Register` của từng module theo tầng |
  Trong IDE: F12 vào `AddGeneratedHandlers` / một hàm `[SqlQuery]` cũng mở đúng file này. Bản Release không ghi ra đĩa.
- Pipeline: `Activity` → `Authorization` → `Validation` → `UnitOfWork` → `Audit` → handler → `Outbox`.
- `IReadSession` / `IWriteSession` (Npgsql slim), SQL trong `Sql/<Module>/*.sql` với header `-- copilot:query Name :one|:many|:exec|:scalar|:copy`.
- Optimistic concurrency `xmin`; page token `(created_at, id)`.
- Không có outbox chung: mỗi việc nền có bảng hàng đợi của module mình (`runs.queue`, `knowledge.sources`, `runs.compactions`), claim bằng `FOR UPDATE SKIP LOCKED`, đánh thức qua `IAfterCommit`. Bảng `platform.outbox` / `platform.jobs` của bản phác P0 vẫn còn trong DB nhưng **không code nào dùng** (migration không được DROP, CPMIG001) — dành cho khi có nơi tiêu thụ thật (50/05 FIX-02).
- Migration `db/<schema>/yyyyMMddHHmm_<slug>.sql` + `down/`, chạy bằng `copilot db apply` (bước triển khai, không chạy lúc khởi động server).

## 4. JSON
- Protobuf cho **mọi** kênh của ta, kể cả chat (C-10).
- STJ **source-gen** chỉ cho giao thức ngoài và dữ liệu động: A2A, MCP, payload provider LLM, tham số/kết quả tool, cột `jsonb`. Mỗi module có một `JsonSerializerContext` riêng; tool sinh `JsonTypeInfo` qua generator.

## 5. Background
`BackgroundService` + bảng việc Postgres (`SKIP LOCKED`) + Cronos (nếu spike AOT đạt, như t-platform): run nền, resume sau duyệt, dọn trace cũ, index memory, chạy eval theo lịch, giám sát plugin.

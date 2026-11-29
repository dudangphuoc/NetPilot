# 10/01 — Khảo sát t-platform (kiến trúc nền)

> Tham khảo. Nguồn: `../t-platform` (MLPlatform). Chuẩn kiến trúc của Copilot lấy từ đây.

## 1. t-platform là gì
Portal điều phối ML tự host (dữ liệu → gán nhãn → train → registry → serving). Control plane là **một binary .NET AOT** (`MLPlatform.Api`), web React, PostgreSQL, S3; tính toán chạy trên PC cắm vào qua agent. Tài liệu trong `cookbook/` theo tầng (00 tổng quan, 10 khảo sát, 20 kiến trúc, 30 UI, 40 module, 50 lộ trình).

## 2. Lấy gì cho Copilot

| Hạng mục | t-platform | Copilot dùng thế nào |
|---|---|---|
| Build | `Directory.Build.props`: `net11.0`, C# 15, `IsAotCompatible`, `TreatWarningsAsErrors`, IL2026/IL3050… là lỗi, `runtime-async=on`, CPM + lock file | **Copy nguyên** |
| Cấm API | `BannedSymbols.txt`: `DateTime.UtcNow` (dùng `IClock`), SQL thô, `Assembly.GetTypes`, `Activator.CreateInstance(Type)`, `Type.GetType(string)` | Copy + thêm `JsonSerializer` không `JsonTypeInfo` (`AIFunctionFactory` được phép — spike S2b) |
| CQRS | `MLPlatform.Cqrs` (+ Generators): `ICommand/IQuery`, behaviors, exception có kiểu, `RequiresPermission`, `RequestContext` | Copy → `Copilot.Cqrs` |
| Dữ liệu | `MLPlatform.Data` (+ Generators): `IReadSession/IWriteSession`, `[SqlQuery("X.sql")]`, `ScriptRunner`, outbox | Copy → `Copilot.Data` |
| Bảo mật | `MLPlatform.Security`: `SecretBox` AES-GCM, hash token, HMAC | Copy (mã hoá API key provider) |
| Module | `Application/modules.json`: tầng `Kernel → Foundation → Core → Products → Orchestration`, mỗi module khai `sql` (schema được chạm), `uses`, `api` công khai, `spec` | **Mô hình module của Copilot** ([20/03](../20-kien-truc/03-mo-hinh-module.md)) |
| Gate | `tools/MLPlatform.CodeGate`: luật kiến trúc (đồ thị module), SQL, độ dài method, comment, migration, workspace filter; `DocGen` sinh `index.md` | Copy, thêm luật cho tool/agent |
| AI không MAF | `Infrastructure/Ai`: `AiProviders` gọi HTTP thuần + `JsonObject` (OpenAI-compatible), `AiRuntime` chọn model theo vai trò, `AiCircuits` (circuit breaker), `AiLimiter`, `AiRecoveryLoop`, bảng `ai.connections/models/runs` | **Bằng chứng** gọi LLM sạch AOT được; là phương án dự phòng của C-06 |
| Decision server | `provider_type` `typesafe` / `systemone`: `POST /v1/systemone` (`model`, `state`, `questions`) → `answers` có `choice/score` + `confidence`; giới hạn state theo model (`jev` 32k); `AiRuntime.DecideAsync` có hạn chót 1,5 s + heuristic dự phòng; dùng trong `HermesLabelChecker` | **Mẫu cho decision model của Copilot** (C-21, C-22) — copy gần nguyên |
| LLMOps | Module M15: prompt registry có version, guardrail (PII, prompt injection), usage token/chi phí, eval theo tiêu chí | Ý tưởng cho module Evals + Guardrail |
| MCP server | `Api/Http/Mcp/McpServer.cs`: MCP Streamable HTTP, "một tool = một RPC" từ descriptor proto, cờ `ReadOnly` | Mẫu cho channel MCP server của Copilot |
| Web | React 19, Vite 8, TanStack Router/Query, Tailwind 4, Connect-ES, Radix, cmdk, echarts | Stack Admin Dashboard |
| Quy ước | UUIDv7, UTC + `IClock`, mã lỗi `<MODULE>_<REASON>`, sự kiện `{module}.{Entity}{PastTense}`, xoá mềm 30 ngày, `etag` | Copy |

## 3. Không lấy
- Fleet/agent PC, Ray, WireGuard, recipe, S3 — miền ML riêng của t-platform.


Giữ cả D-10 và D-13 của t-platform: mọi kênh của ta là proto, realtime bằng gRPC-Web server streaming, không SignalR/SSE — **kể cả kênh chat** (C-10).

## 4. Lưu ý
- Tài liệu t-platform ghi ".NET 10" nhưng mã thật đã lên **`net11.0` / SDK 11.0.100** (`global.json`). Copilot theo **mã thật**.
- Skill `csharp-15` trong `.claude/skills` của t-platform là hướng dẫn viết C# 15 — nên copy sang Copilot.

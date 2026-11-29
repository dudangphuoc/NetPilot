# Copilot

Self-hosted agent harness on .NET Native AOT: connect your team's docs and tools to every AI, over Chat and MCP.
Trang giới thiệu: **https://hexbox.vn**

**Copilot** là một Agent Harness dạng module, tự host: lõi chạy vòng lặp agent (model ↔ tool ↔ người duyệt), các năng lực
(provider LLM, tool, tri thức, governance, workflow…) là module cắm vào lõi. Người dùng làm việc trong **Chat** hoặc từ
Claude Code / Codex / Antigravity qua **MCP**; quản trị viên dựng và soi agent trong **Admin Dashboard**.

- **Native AOT 100%**: không reflection, không EF Core, không MVC; mọi cảnh báo IL là lỗi.
- **Mọi kênh là protobuf** (gRPC + gRPC-Web); SQL nằm trong file `.sql` có kiểu, sinh mã bằng source generator.
- **BYOK**: Ollama, OpenAI, Anthropic, Gemini, DeepSeek, OpenRouter…; khoá provider được niêm phong (SecretBox).
- **Tri thức**: pgvector + Apache AGE (đồ thị) trên PostgreSQL.
- **Có kiểm soát**: phân quyền theo workspace, duyệt hành động, dấu vết từng bước chạy.

## Chạy thử trên một máy

Cần Docker. Ollama CPU và sandbox file là tuỳ chọn.

```bash
deploy/local/init.sh
deploy/node/build.sh
docker compose -f compose.local.yaml up -d
```

Mở http://127.0.0.1:8090/chat/ và đăng nhập bằng `COPILOT_ADMIN_EMAIL` / `COPILOT_ADMIN_PASSWORD` trong `deploy/local/.env`.

## Phát triển

```bash
dotnet build Copilot.slnx -m:1
dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .
(cd proto && buf lint)
(cd web && npm ci && node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert)
```

Yêu cầu: .NET SDK 11 (`global.json`), Node.js 24, `buf`.

| Thư mục | Nội dung |
|---|---|
| `src/` | Lõi harness, framework (CQRS, data, security), module, kênh gRPC, host |
| `proto/` | Hợp đồng protobuf của mọi kênh |
| `db/` | Script migration (chỉ thêm) |
| `web/` | Chat, Admin Dashboard, landing (React + Vite) |
| `tools/` | CodeGate (cổng kiểm kiến trúc), CLI, kịch bản nghiệm thu, spike AOT |
| `samples/` | Agent MAF mẫu chạy trong MAF runner |
| `deploy/` | Chạy local, node + infra qua WireGuard, k3s, CI — [bản đồ](deploy/README.md) |
| `cookbook/` | Tài liệu kiến trúc, quyết định, lộ trình, vận hành — [mục lục](cookbook/README.md) |

Tài liệu viết tiếng Việt, mã và định danh tiếng Anh.

## Giấy phép

[Apache-2.0](LICENSE)

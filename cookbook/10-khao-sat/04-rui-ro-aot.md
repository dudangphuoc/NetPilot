# 10/04 — Rủi ro AOT và phương án dự phòng

> Tham khảo, là đầu vào cho spike P0 ([50/02](../50-lo-trinh/02-p0-nen-tang.md)). Mọi ô "?" phải được trả lời bằng **build publish AOT thật, 0 cảnh báo IL**, không bằng tài liệu.

| # | Thư viện / kỹ thuật | Câu hỏi | Tiêu chí đạt | Dự phòng |
|---|---|---|---|---|
| S1 | `Microsoft.Extensions.AI` — `IChatClient`, `ChatMessage`, `ChatOptions`, streaming, `DelegatingChatClient` | Dùng abstractions + client OpenAI-compatible trong binary AOT có cảnh báo không? | Publish AOT sạch; streaming chạy | Giữ kiểu MEAI, chỉ thay client bằng `IChatClient` tự viết trên HTTP thuần (mẫu `AiProviders` t-platform) |
| S2 | MEAI `FunctionInvokingChatClient` | Gọi tool là lớp con `AIFunction` do generator sinh (không `AIFunctionFactory`), JSON qua source-gen? | Tool call vòng lặp chạy, 0 cảnh báo | Vòng lặp function calling trong Harness, vẫn dùng kiểu `AIFunction` |
| S3 | `Microsoft.Agents.AI` (`AIAgent`, `ChatClientAgent`, `DelegatingAIAgent`, `AgentSession`) | Sạch AOT? Quyết định MAF adapter chạy **trong tiến trình** hay qua **MAF runner** (C-19) | Agent MAF mẫu (có tool) chạy trong host AOT, 0 cảnh báo | MAF runner: tiến trình .NET JIT, plugin gRPC |
| S4 | Client nhà cung cấp: `Microsoft.Extensions.AI.OpenAI` / OpenAI .NET SDK, Anthropic SDK | Dùng được trong AOT không (ưu tiên dùng, không viết lại)? | Stream + tool call chạy, 0 cảnh báo | HTTP thuần + STJ source-gen cài `IChatClient` |
| S5 | Connect / gRPC-Web server streaming cho chat | Stream `AgentEvent` từ host AOT tới trình duyệt qua Nginx ổn định, huỷ khi client đóng, nối lại theo `after_seq` (t-platform đã chạy `Watch*`) | Stream 10 phút không rò bộ nhớ; widget build < 120 KB gzip | — |
| S6 | MCP C# SDK (`ModelContextProtocol`) | Client stdio/HTTP + server trong AOT? | Gọi được tool của 1 MCP server thật | Tự viết JSON-RPC tối giản (t-platform đã có server) |
| S7 | A2A SDK (preview) | AOT? | Agent card + `message/send` | Tự viết theo spec |
| S8 | Npgsql slim + `pgvector` | Kiểu `vector` + index HNSW qua `.sql` generator | Truy vấn top-k chạy | Lưu `real[]` + tính cosine trong SQL |
| S9 | YAML cho policy/manifest | YamlDotNet có chế độ static (source-gen) AOT? (t-platform đã dùng YamlDotNet 18) | Đọc policy không cảnh báo | Policy/manifest dạng JSON |
| S10 | Renderer template | Tự viết đủ biến/if/each/partial | Render được toàn bộ template `Prompts/**` của agentic-assistant | — |
| S11 | Generator tool | `[AgentTool]` → schema JSON + invoker | Schema đúng chuẩn JSON Schema cho tham số record lồng nhau, enum, optional | — |
| S12 | Tokenizer | Đếm token chính xác cần thư viện (`Microsoft.ML.Tokenizers`)? | AOT sạch | Ước lượng heuristic (như `HeuristicTokenCounter`) + số token provider trả về |
| S13 | `Microsoft.AgentGovernance` 4.0 | Engine policy chạy trong AOT? | Đọc `policies/*.yaml` của agentic-assistant, chặn được tool | Engine tự viết đọc cùng định dạng YAML |
| S14 | MAF runner qua gRPC | Agent MAF ở tiến trình JIT stream sự kiện về server, tool của Copilot gọi ngược được, governance vẫn áp | Một agent MAF của agentic-assistant (vd. `DynamicPipelineAgent`) chạy qua Copilot | — |

Nguyên tắc (C-05): **ưu tiên dùng gói của hệ sinh thái**; spike không đạt thì đẩy gói đó ra **tiến trình ngoài** trước, chỉ tự viết khi cả hai không được. Kết quả ghi vào [50/02](../50-lo-trinh/02-p0-nen-tang.md) và chốt C-06 / C-12 / C-13 / C-19 trong [sổ quyết định](../00-tong-quan/03-quyet-dinh.md).

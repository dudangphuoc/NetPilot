# 50/02 — Spec P0: nền tảng & spike

> Trạng thái: **đang làm** (bắt đầu 2026-11-25). Xong: P0-1, P0-2, P0-3 (CodeGate), P0-4, P0-5 (spike S1–S13; S14 hoãn có lý do), P0-6, P0-7, P0-8. Còn: DocGen.

## 1. Việc

| # | Việc | Đầu ra | Xong khi |
|---|---|---|---|
| P0-1 | Khung repo | `Copilot.slnx`, props, `global.json`, `BannedSymbols.txt` (+ bổ sung ở [20/02 §1](../20-kien-truc/02-backend-aot.md)), `.gitignore`, `CLAUDE.md`/`AGENTS.md` trỏ về cookbook | `dotnet build -m:1` đạt |
| P0-2 | Copy Framework từ t-platform | `Copilot.Cqrs(+Generators)`, `Copilot.Data(+Generators)`, `Copilot.Security`, `Copilot.Hosting` khung | Build + publish AOT host rỗng 0 cảnh báo |
| P0-3 | Copy gate | `Copilot.CodeGate`, `Copilot.DocGen`, `gates/run.sh` | Gate chạy trên repo rỗng đạt |
| P0-4 | Mô hình module | `modules.json`, `[HarnessModule]`, generator `AddCopilotModules()`, luật gate tầng/schema/api | Hai module mẫu ghép được, gate bắt được phụ thuộc ngược |
| P0-5 | Spike S1–S14 | `tools/prototypes/spike-<n>/` mỗi cái một console AOT | Bảng §2 đủ kết luận |
| P0-6 | Hello-harness | Vòng lặp tối thiểu trên `IChatClient` + 1 tool `AIFunction` sinh bằng generator + stream `AgentEvent` qua Connect (Ollama) | Publish AOT, chạy hỏi-đáp có gọi tool trên trang HTML thử |
| P0-7 | Cập nhật ADR | C-06, C-12, C-13, C-19 → Hiệu lực hoặc sửa | Sổ quyết định cập nhật |
| P0-8 | Proto khung | `proto/copilot/v1/{common,events,chat,agent,run,provider}.proto`, `proto/copilot/plugin/v1/plugin.proto`, `buf.yaml`, baseline | `buf lint` đạt |

Lưu ý máy dev (theo quy tắc chung): build `-m:1`, publish AOT từng host một, chạy `nice -n 19`; không chạy song song nhiều spike.

## 1b. Nhật ký thực hiện
| Ngày | Việc | Kết quả |
|---|---|---|
| 2026-11-25 | P0-1 khung repo | `Copilot.slnx`, props/`global.json`/`BannedSymbols.txt`/`nuget.config` copy từ t-platform, `.gitignore`, `CLAUDE.md`. Bỏ `PackageReference` `Microsoft.Extensions.*.Abstractions` vì SDK 11 báo NU1510 (đã có sẵn trong framework) |
| 2026-11-25 | P0-2 Framework | `Copilot.Cqrs(+Generators)`, `Copilot.Data(+Generators)`, `Copilot.Security` copy, đổi `MLPlatform`→`Copilot`, mã chẩn đoán `MLP*`→`CP*`, header SQL `-- copilot:query`. `Copilot.Hosting` chưa tạo (chưa cần) |
| 2026-11-25 | P0-3 gate | `Copilot.CodeGate` copy, đổi gốc module sang `src/Modules/Copilot.Modules.<Name>` + `modules.json` ở gốc repo, luật API sang `src/Channels` + `Server/Http`. **DocGen chưa copy**: bản t-platform gắn chặt vào ControlPlane/OpenAPI, làm lại khi có Contracts |
| 2026-11-25 | P0-4 module | `Copilot.Harness.Abstractions` (`IHarnessModule`, `[HarnessModule]`, `ModuleLayer`), `Copilot.Harness.Generators` sinh `CopilotModules.AddCopilotModules()` + bảng `All` theo tầng, lỗi `CPMOD001` khi trùng key. Hai module mẫu `identity` (Kernel), `providers` (Foundation). Gate bắt được phụ thuộc ngược `identity -> providers` (CPARCH001) |
| 2026-11-25 | P0-8 proto | `proto/copilot/v1/{common,events,chat}.proto`, `proto/copilot/plugin/v1/plugin.proto`; `buf lint` (STANDARD) đạt; stream bọc `StreamResponse/ResumeResponse/RunAgentResponse { AgentEvent event }` theo luật buf; baseline `gates/proto-baseline.binpb` |
| 2026-11-25 | Spike S1–S3 (+S2b) | `tools/prototypes/spike-{1,2,2b,3}`, dùng chung `shared/` (client, `WeatherTool`, JSON source-gen); publish từng cái một, `TrimmerSingleWarn=false` để thấy cảnh báo từng gói; cả 4 đạt 0 cảnh báo IL. Chạy lại: `nice -n 19 dotnet publish tools/prototypes/spike-N -c Release -r osx-arm64 -m:1 -o tools/prototypes/out/sN` (cần Ollama có `tev1:0.8b`, đổi bằng `SPIKE_ENDPOINT`/`SPIKE_MODEL`) |
| 2026-11-25 | P0-6 hello-harness | `Copilot.Contracts` (Grpc.Tools sinh từ `proto/copilot/**`); `RunEvent` + `IAgentRunner` trong Harness.Abstractions; `AgentRunner` (stream `IChatClient` có function invocation → `RunStarted/TextDelta/ToolCallStarted/ToolCallArguments/ToolCallCompleted/RunFinished/RunFailed`); module `providers` (1 connection OpenAI-compatible từ cấu hình + middleware `ReasoningEffortChatClient`), module `tools` (`get_weather`, `get_utc_now` bằng `AIFunctionFactory.Create` + JSON source-gen), channel `connect` (`ChatService.Stream` qua gRPC + gRPC-Web). Trang thử `wwwroot/index.html` dùng mã JS sinh bởi protoc-gen-es (tạm mượn bản trong `t-platform/web/node_modules`) + Connect-ES từ esm.sh. Publish AOT **0 cảnh báo** (bật đủ warning-as-error), binary 19,5 MB. Chạy trên trình duyệt: model gọi song song 2 tool, text stream về, `RunFinished` có usage (in 857 / out 70) |
| 2026-11-25 | Bài học hello-harness | (1) Property tĩnh dùng `Default` của `JsonSerializerContext` có thể khởi tạo trước `Default` → `TypeInfoResolver` null, **chỉ lỗi lúc chạy** (lần gọi tool đầu) — compiler đã báo CS8602 nhưng bị che vì publish tắt warning-as-error. Luật: chỉ tắt warning-as-error trong spike, không bao giờ với host. Tạo options bằng `new XxxJson(new JsonSerializerOptions{…}).Options`. (2) Tool resolve qua DI ở request đầu → P1 cần kiểm DI lúc khởi động (`ValidateOnBuild`). (3) Model 0.8B đôi khi lặp gọi tool nhiều vòng rồi in cú pháp tool thô → giới hạn vòng (`MaximumIterationsPerRequest`) là bắt buộc; chất lượng cần model lớn hơn. (4) Trang thử phụ thuộc CDN esm.sh — chỉ cho dev; P1 thay bằng gói `web/` build bằng Vite |
| 2026-11-25 | Spike S4–S13 | Mỗi spike một console AOT trong `tools/prototypes/spike-N`, publish tuần tự ở `nice -n 19`; S4/S6/S7 dùng `shared/MockServer.cs` (HttpListener) để thử định dạng dây không cần key; S8 chạy một container `pgvector/pgvector:pg17` (`--cpus=1`, đã xoá sau khi thử); S5 bundle bằng rolldown của `t-platform/web/node_modules` qua symlink |
| 2026-11-25 | Publish AOT `Copilot.Server` | 0 cảnh báo IL, binary osx-arm64 9 MB, khởi động tới `/health/live` ~30 ms (lần chạy đầu ~680 ms do macOS kiểm binary mới), RSS ~23 MB |

## 2. Kết luận spike

| Spike | Câu hỏi ([10/04](../10-khao-sat/04-rui-ro-aot.md)) | Kết luận | Quyết định |
|---|---|---|---|
| S1 | MEAI `IChatClient` AOT | **Đạt.** `Microsoft.Extensions.AI` 10.9 + `.OpenAI` 10.9 (OpenAI SDK) publish osx-arm64 **0 cảnh báo IL**, binary 10 MB. Gọi thường + stream chạy với Ollama `tev1:0.8b` (stream token đầu ~23 ms). `DelegatingChatClient` làm middleware chạy được (`NoThinkingChatClient` đặt `reasoning_effort=none` qua `RawRepresentationFactory` — model tự suy luận sẽ trả text rỗng nếu không tắt) | C-06 → Hiệu lực |
| S2 | MEAI function invocation với `AIFunction` sinh mã | **Đạt.** `UseFunctionInvocation()` + lớp con `AIFunction` viết tay (mẫu output generator) **0 cảnh báo IL**; tool được gọi ở cả gọi thường và stream, thấy `FunctionCallContent`/`FunctionResultContent` trong stream. Thêm **S2b**: `AIFunctionFactory.Create(lambda, serializerOptions: <source-gen>)` cũng **0 cảnh báo** và chạy đúng. Lưu ý: JSON kết quả mặc định escape tiếng Việt (`\u0110…`) — đặt encoder khi làm thật | C-09 sửa |
| S3 | `Microsoft.Agents.AI` AOT | **Đạt.** `Microsoft.Agents.AI` 1.19: `AsAIAgent(...)` với tool, `DelegatingAIAgent` (thấy đủ 3 lượt), `RunStreamingAsync`, `SerializeSessionAsync`/`DeserializeSessionAsync` (1,7 KB) — **0 cảnh báo IL**, binary 12 MB. Model 0.8B quá nhỏ để đánh giá chất lượng nhớ hội thoại; chỉ kết luận về AOT | C-19 → MAF **chạy trong tiến trình** |
| S4 | Client provider của hệ sinh thái trong AOT | **OpenAI: đạt** (S1). **Anthropic SDK chính thức 12.42 (`AsIChatClient`): không đạt** — 2 715 cảnh báo IL (IL2026/IL3050) và **hỏng lúc chạy** ("Reflection-based serialization has been disabled") ngay lần gọi đầu, thử với mock server cục bộ. `Microsoft.Agents.AI.Anthropic` dựa trên SDK này nên cũng loại | Anthropic: tự viết `IChatClient` trên HTTP + STJ source-gen (Messages API, SSE) |
| S5 | Connect server streaming cho chat + kích thước widget | **Đạt.** Host AOT phát `AgentEvent` qua gRPC-Web (HTTP/1.1, chế độ text như trình duyệt) **3 phút, 15 170 sự kiện, 0 lệch thứ tự**, RSS 29→35 MB ổn định; client huỷ sau 2 s → server nhận huỷ ngay, không còn stream treo. Bundle client (Connect-ES + protobuf-es + mã sinh, rolldown minify) **33,9 KB gzip / 29,3 KB brotli**. Chưa thử qua Nginx/TLS (chưa có reverse proxy) | C-10, C-14 giữ |
| S6 | MCP C# SDK AOT | **Đạt.** `ModelContextProtocol.Core` 2.2: cùng một binary AOT làm **server** stdio (`McpServerTool.Create` + serializer source-gen, cờ `ReadOnly` lên `readOnlyHint`) và **client** (`StdioClientTransport` khởi chạy chính nó). Tool MCP là `AIFunction` → đưa thẳng vào `ChatOptions.Tools`, model gọi được. 0 cảnh báo IL | C-08: dùng SDK MCP cho cả client và server |
| S7 | A2A SDK AOT | **Đạt (client).** `A2A` 1.0.0-preview2 có `A2AJsonUtilities` source-gen: `AgentCard` serialize, `A2AClient.SendMessageAsync` (JSON-RPC `SendMessage`) với mock server, 0 cảnh báo IL. **Phía server** (`A2A.AspNetCore` 1.0) chưa thử — trong cache chỉ có bản 0.3.1 | Dùng SDK A2A (P2); thử server khi làm H16 |
| S8 | Npgsql slim + pgvector qua generator | **Đạt.** Generator `.sql` của Copilot + Npgsql slim với Postgres 17 + pgvector 0.8.7 (container `pgvector/pgvector:pg17`): bảng `vector(3)` + index HNSW `vector_cosine_ops`, insert và top-k cosine đúng thứ tự, 0 cảnh báo IL. **Không cần gói `Pgvector`**: truyền `float[]`, ép `@x::real[]::vector` trong SQL, đọc lại bằng `embedding::real[]` | C-11 giữ |
| S9 | YamlDotNet static | **Đạt (cách khác).** Không cần static generator: đọc bằng **mô hình node** `YamlStream` (không reflection) → `JsonNode` → STJ source-gen. Đọc đúng `maestro.enforce.yaml` của agentic-assistant (6 luật). 0 cảnh báo IL. Ngược lại `Deserializer` reflection của YamlDotNet **hỏng** trong AOT (xem S13) | Manifest/policy YAML đọc theo cách này |
| S10 | Renderer template tự viết | **Handlebars.Net 2.1.6: không đạt** — 49 cảnh báo IL, và khi chạy AOT **bỏ trống biến** `{{task.description}}` dù dữ liệu là dictionary (21/23 template render không lỗi nhưng sai nội dung; 2 lỗi do thiếu partial `domain/*` trong phép thử). Chưa viết renderer thay thế (để P1) | C-12 → tự viết renderer cú pháp con Handlebars |
| S11 | Generator `[AgentTool]` → JSON Schema | **Không cần generator cho schema.** `AIFunctionFactory.Create` + serializer source-gen sinh đúng schema cho record lồng, enum (`enum` list), nullable (`["integer","null"]`), mảng, `[Description]` ở tham số và thuộc tính; tham số không có giá trị mặc định là bắt buộc (cần `= null` cho tham số tuỳ chọn). Gọi với args `JsonElement` đúng. 0 cảnh báo IL | C-09 giữ: generator chỉ để thêm metadata |
| S12 | Tokenizer AOT | **Đạt.** `Microsoft.ML.Tokenizers` 2.0 + `Data.O200kBase`: nạp 63 ms, đếm token 0 cảnh báo IL. **Tiếng Việt ≈ 2,65 ký tự/token** (tiếng Anh 3,5; JSON 2,9) — ước lượng "ký tự/3" của t-platform **thấp hơn thực tế ~13 %** với tiếng Việt. Cảnh báo NU1903: gói kéo `Microsoft.Bcl.Memory` 9.0.4 có lỗ hổng mức cao → ghim bản vá khi dùng | Dùng cho ước lượng token (chi phí, giới hạn state TypeSafe) |
| S13 | `Microsoft.AgentGovernance` AOT | **Không đạt.** 4.0: 33 cảnh báo IL và **hỏng ngay khi khởi tạo kernel** — `Policy.FromYaml` dùng `Deserializer` reflection của YamlDotNet ("No parameterless constructor … PolicyDocument") | C-13 → engine tự viết, đọc cùng định dạng YAML (cách S9) |
| S14 | MAF runner qua gRPC (`CallHostModel/CallHostTool`) | **Hoãn, không làm ở P0.** S3 cho thấy MAF chạy được trong tiến trình AOT, nên runner chỉ cần khi chạy nguyên trạng agent cũ dùng gói không AOT. Hợp đồng `copilot.plugin.v1` đã có trong proto; dựng runner khi có agent cụ thể cần nó | C-19 giữ |

## 3. Câu hỏi đã chốt (2026-11-25)
| Câu hỏi | Trả lời | ADR |
|---|---|---|
| Tên gói/namespace | `Copilot.*` | C-16 |
| Chế độ nhúng | Chưa cần; sau này thiết kế thêm dạng plugin | C-17 |
| Kênh chat | Proto (Connect / gRPC-Web), không AG-UI | C-10 |
| Provider | LLM chat + decision model TypeSafe (`jev`) bắt buộc; BYOK thiết kế sẵn | C-18, C-21, C-22 |
| Đích nhúng widget | Chưa nhúng, chỉ chuẩn bị sẵn | C-20 |
| MAF | Giữ làm adapter; dùng hệ sinh thái, không làm lại bánh xe | C-05, C-19 |

## 4. Còn mở
1. Đối chiếu giao thức System One trong t-platform với tài liệu chính thức của TypeSafe: nghĩa của `noul`, giới hạn state của `jev`, mã lỗi, rate limit. **Không chặn P0** — làm đầu đợt P1 1.3. Chi tiết từng điểm, thiết kế chịu được khi chưa rõ và bảng ánh xạ lỗi tạm: [20/04 §11.4](../20-kien-truc/04-agent-runtime.md). Cần người dùng cung cấp tài liệu nếu nằm sau đăng nhập `console.typesafe.ai`.

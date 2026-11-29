# Rà soát MAF adapter so với tài liệu Microsoft Agent Framework (C#) — 2026-11-26

Nguồn: learn.microsoft.com/en-us/agent-framework (pivot C#): overview, agents, running-agents, tools, tool-approval,
middleware, conversations (session, storage, context-providers), agent-pipeline, hosting/self-hosting, observability,
workflows. Gói đang dùng `Microsoft.Agents.AI` 1.28.0 — bản mới nhất trên NuGet lúc rà soát.

| Chủ đề | Tài liệu khuyến nghị | Copilot hiện tại | Đánh giá |
|---|---|---|---|
| Tạo agent | `AIAgent`; `ChatClientAgent` / `chatClient.AsAIAgent(instructions, name, tools)` | Factory của SDK gọi `ctx.ChatClient.AsAIAgent(…, tools: ctx.Tools)` | Khớp |
| Chạy | `RunAsync` / `RunStreamingAsync` + `AgentSession`; tuỳ chọn riêng qua `ChatClientAgentRunOptions(chatOptions)` | `RunStreamingAsync` với session dựng lại mỗi lượt | Khớp (cách dựng session lệch, xem dưới) |
| Duyệt tool | `ApprovalRequiredAIFunction` → `ToolApprovalRequestContent` → `CreateResponse(bool)` gửi như tin user **cùng session** | Đúng chuỗi này; governance của Copilot quyết định thay người (C-25) | Khớp |
| Session / lịch sử | `ChatHistoryProvider` (`ProvideChatHistoryAsync`/`StoreChatHistoryAsync`) + `ProviderSessionState<T>`; lưu bằng `SerializeSession` / `DeserializeSessionAsync` hoặc `AgentSessionStore` | Dựng JSON `stateBag` bằng tay với khoá nội bộ `InMemoryChatHistoryProvider` và `_pendingApprovalRequests` (`MafSessionState`) | **Lệch** — phụ thuộc cấu trúc không có trong tài liệu; kịch bản `maf_*` là lưới an toàn duy nhất |
| Middleware | `chatClient.AsBuilder().Use(…)`; agent run middleware; function-calling middleware (`FunctionInvocationContext`) | `DelegatingChatClient` (`ScopedChatClient`), `DelegatingAIFunction` (`ScopedFunction`), governance qua approval | Đúng tinh thần (IChatClient middleware); chưa dùng function middleware |
| Context provider | `AIContextProvider` → `AIContext { Instructions, Messages, Tools }`; `ChatClientAgentOptions.AIContextProviders` | Không dùng; chuyên gia động (C-28) chỉ ở AgentLoop | Cơ hội: đưa plugin/tool đã nạp vào agent MAF qua `AIContext.Tools` |
| Quan sát | `UseOpenTelemetry(sourceName)` trên chat client **hoặc** agent (không cả hai — trùng span) | Không có OTel nào được đấu (chỉ có gói trong `Directory.Packages.props`) | **Thiếu** — trace hiện dựa vào log sự kiện (S-15) |
| Hosting | `AddAIAgent`, `MapOpenAIResponses`, `AgentSessionStore` (prerelease) | Run model + kênh proto riêng (C-10) | Lệch có chủ ý; gói hosting còn prerelease |
| Template prompt | Không có trang C# cho Handlebars/Liquid/YAML | Renderer Handlebars riêng (C-12) | Giữ — MAF C# không cung cấp |
| Workflow | `WorkflowBuilder`, executor/edge, checkpoint theo superstep, `AsAIAgent()` | Chưa dùng (P2) | Đúng lộ trình |

## Khuyến nghị (theo thứ tự)
1. **Session theo đường có tài liệu:** đổi SDK để Copilot dựng agent với `ChatClientAgentOptions` của nó — `ChatHistoryProvider` riêng
   đọc/ghi lịch sử từ checkpoint (`ProviderSessionState<T>` cho phần theo session) — thay cho JSON `stateBag` tự dựng. Phần
   `_pendingApprovalRequests` vẫn là trạng thái nội bộ của MAF: cần thử lại với `SerializeSession` khi MAF sửa lỗi AOT
   (`AgentRequestMessageSourceAttribution` không có metadata JSON) rồi bỏ hẳn `MafSessionState`. Việc này đổi API SDK
   (`AddCopilotMafAgent`) — làm cùng MAF runner (S14).
2. **OpenTelemetry:** đấu `AddOpenTelemetry().WithTracing(…AddSource("Copilot.*"))` + `UseOpenTelemetry` trên `IChatClient` dùng chung
   (một chỗ, tránh trùng span) khi có collector OTLP trên infra.
3. **Chuyên gia động cho agent MAF:** một `AIContextProvider` trả `AIContext.Tools` = tool đã nạp, để agent MAF cũng dùng plugin.
4. Theo dõi `Microsoft.Agents.AI.Hosting` khi ra bản ổn định: `AgentSessionStore` có thể thay checkpoint cho agent MAF.

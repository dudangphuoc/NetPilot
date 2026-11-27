# 00/02 — Thuật ngữ

| Thuật ngữ | Nghĩa trong Copilot | Tương ứng MAF / agentic-assistant |
|---|---|---|
| **Harness** | Lõi chạy agent: vòng lặp model ↔ tool, pipeline middleware, luồng sự kiện, lưu run | `AIAgent` + `ChatClientAgent` + function invocation |
| **Agent manifest** | Định nghĩa agent dạng dữ liệu: key, version, prompt template, tool binding, model binding, retrieval policy, policy pack. Bất biến theo `(key, version)` | `AgentDefinitionRecord` / `IAgentDefinition` |
| **Hydrate** | Dựng một agent tạm thời từ manifest cho một run (render prompt, chọn model, gắn tool, bọc governance) | `ManifestHydrator` |
| **Run** | Một lượt chạy agent cho một yêu cầu; gồm nhiều **step** (model call, tool call, approval) | `AgentRunContext`, `AgentResponse` |
| **Thread / Session** | Chuỗi hội thoại giữ lịch sử qua nhiều run | `AgentSession` / `ChatSession` |
| **Tool** | Hàm agent được gọi; có schema JSON, nhãn `read_only` hoặc `side_effect` | `AITool` / `AIFunction` |
| **Tool provider** | Nguồn tool: trong code (generator), MCP server, tool phía client (Chatbox) | `IAgentToolProvider` |
| **Middleware** | Bước bọc quanh run, model call hoặc tool call (trace, quota, governance, retry, HITL) | `DelegatingAIAgent`, `DelegatingChatClient`, function middleware |
| **Provider / Connection** | Kết nối tới một nhà cung cấp LLM (endpoint, key mã hoá, giới hạn) | `ProviderConfig` |
| **Capability tier** | Bậc năng lực model: `cheap`, `standard`, `reasoning` — manifest chọn tier, router chọn model cụ thể | `CapabilityTier`, `IModelRouter` |
| **Memory L1/L2/L3** | L1 ngữ cảnh nóng của thread · L2 đồ thị quan hệ · L3 vector dài hạn; cắm vào run như **context provider** | `IShortTermMemory` / `IKnowledgeGraph` / `IVectorMemory` |
| **Governance policy** | Luật `allow / deny / require_approval / warn / log` theo tool, tham số, agent | `Microsoft.AgentGovernance` YAML |
| **HITL** | Human-in-the-loop: run dừng ở trạng thái `awaiting_approval` cho tới khi người duyệt | `PendingAction` |
| **Kill-switch** | Chặn tức thì một agent / mọi agent | `MaestroKillSwitch` |
| **Workflow** | Nhiều agent/bước nối thành đồ thị có trạng thái | MAF Workflows (chưa port) |
| **Channel** | Cổng giao tiếp ra ngoài: Chat/Admin (proto qua Connect), A2A, MCP server | `MapAGUI`, `MapA2A` |
| **Chat stream** | `ChatService.Stream` — server streaming proto mang `AgentEvent`; thay AG-UI (C-10) | `Microsoft.Agents.AI.Hosting.AGUI` |
| **Decision model** | Model trả lời **câu hỏi có kiểu** (`choice`/`score`) trên một `state`, kèm confidence — TypeSafe (`jev`), giao thức System One | t-platform `AiProviders.DecideAsync` |
| **Heuristic dự phòng** | Luật đơn giản thay decision model khi quá hạn chót, lỗi hoặc confidence thấp; trace ghi `decided_by` | t-platform `AiRuntime.DecideAsync(heuristic)` |
| **BYOK** | Bring Your Own Key: key LLM thuộc người dùng hoặc workspace, phân giải `user → workspace → instance` | `ProviderConfig` |
| **MAF adapter** | Module cho phép một `AIAgent` viết sẵn bằng MAF chạy như agent Copilot (trong tiến trình hoặc qua MAF runner) | — |
| **MAF runner** | Plugin tiến trình .NET (JIT) chứa agent MAF không chạy được AOT, nói gRPC với server | — |
| **A2A** | Agent2Agent — agent gọi agent qua HTTP, có agent card | gói `A2A` |
| **MCP** | Model Context Protocol — Copilot vừa là **client** (dùng tool ngoài) vừa là **server** (cho Claude/Cursor dùng) | t-platform `McpServer` |
| **Embed key** | Khoá công khai cho widget nhúng (P3), gắn origin + agent + hạn mức | — |
| **Chatbox UI** | App chat cho người dùng cuối, kiểu ChatGPT/Gemini (C-23) | — |
| **Session** | Một hội thoại (thread) cùng các run của nó; Admin Dashboard xem, dừng, duyệt, chạy tiếp | `AgentSession` |
| **Môi trường** | `dev` / `staging` / `prod` của workspace: ghim version agent, policy, connection, giới hạn | — |
| **Module** | Đơn vị năng lực có `module.json`, schema DB riêng, đăng ký bằng generator | t-platform `modules.json` |
| **Plugin (tiến trình ngoài)** | Tiến trình riêng nói MCP/gRPC để thêm tool/connector mà không build lại host | aegis-kernel go-plugin |
| **Trace** | Cây span OTel của một run, lưu để Admin Dashboard xem lại | `ActivityLog`, `AgentActivitySource` |

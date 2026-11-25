# 50/01 — Lộ trình P0–P3

> Kế hoạch, chưa code. Mỗi phase có **cổng nghiệm thu** — chưa qua cổng không sang phase sau (theo cách làm t-platform). Ước lượng tính theo 1 dev full-time, chỉ để sắp thứ tự.

## Tổng quan

| Phase | Mục tiêu | Kết quả thấy được | Ước lượng |
|---|---|---|---|
| **P0** Nền tảng & spike | Chốt phần hệ sinh thái MEAI/MAF dùng được trong AOT; dựng khung repo | Repo build AOT 0 cảnh báo; 14 spike có kết luận; chốt MAF adapter chạy trong tiến trình hay qua runner | 2–3 tuần |
| **P1** Harness MVP + DevTools + widget chuẩn bị sẵn | Agent thật (manifest **và** MAF) chạy end-to-end với BYOK, tool, duyệt, trace | Dựng agent trong DevTools → thử → publish → chat trên trang demo widget, duyệt tool; agent MAF có sẵn chạy qua Copilot | 9–11 tuần |
| **P2** Mở rộng năng lực | Memory, workflow (MAF Workflows), MCP/A2A, eval nâng cao | Agent nhớ dài hạn có trích nguồn; workflow nhiều agent; Claude dùng agent qua MCP | 8 tuần |
| **P3** Hệ sinh thái & vận hành | Connector, plugin đóng gói, chế độ nhúng dạng plugin, HA | Slack/Jira connector; plugin ký số hot-swap; nhúng widget vào app thật; chạy 2 instance | mở |

## P0 — Nền tảng & spike
Chi tiết: [50/02](02-p0-nen-tang.md).
1. Khung repo `Copilot.*`: copy `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `BannedSymbols.txt`, `Framework/{Cqrs,Data,Security}` (+ generators), `tools/{CodeGate,DocGen}` từ t-platform; đổi namespace `MLPlatform` → `Copilot`.
2. `modules.json` + generator `[HarnessModule]` + luật CodeGate cho module.
3. 14 spike AOT ([10/04](../10-khao-sat/04-rui-ro-aot.md)) — mỗi spike là một console AOT nhỏ trong `tools/prototypes/`.
4. Hello-harness: vòng lặp tối thiểu trên `IChatClient` + 1 tool `AIFunction` sinh bằng generator + stream `AgentEvent` qua Connect tới một trang HTML thử, chạy với Ollama local.

**Cổng P0:** publish AOT `Copilot.Server` + hello-harness **0 cảnh báo IL**; mọi spike có kết luận; C-06/C-12/C-13/C-19 chốt.

## P1 — Harness MVP + DevTools + widget chuẩn bị sẵn

| Đợt | Nội dung | Module |
|---|---|---|
| 1.1 Lõi | Vòng lặp đầy đủ trên MEAI, pipeline 3 lớp middleware, union sự kiện ↔ `AgentEvent` proto, checkpoint/resume, generator `AIFunction` hoàn chỉnh, renderer template, `ScriptedChatClient` | H00 |
| 1.2 Dữ liệu & danh tính | Schema `platform`, `iam`; user, workspace, API key, embed key; `Copilot.Channels.Connect` khung | H01, H13 |
| 1.3 Provider + BYOK | Connection có chủ (user/workspace/instance) + SecretBox, phân giải key, xoay/kiểm key, model/tier, router + fallback + escalation, quota, circuit, usage theo chủ key; **LLM chat** (OpenAI-compat + Anthropic) và **decision model** (bước đầu: đối chiếu tài liệu TypeSafe theo [20/04 §11.4](../20-kien-truc/04-agent-runtime.md); rồi TypeSafe `jev`, `IDecisionClient`, hạn chót + heuristic, tool `decide`) | H03 |
| 1.4 Agent & tool | Manifest có version, template DB, catalog tool, MCP client HTTP, thử tool | H06, H04 |
| 1.5 Governance & run | Policy pack (AgentGovernance hoặc engine cùng định dạng), require_approval mặc định, approval sửa args, kill-switch, audit; lưu thread/run/step/span, hàng đợi run nền, replay | H05, H07, H02 |
| 1.6 Kênh chat proto | `ChatService.Stream/Resume/SubmitToolResult/Cancel/OpenSession`, heartbeat 20 s | H13 |
| 1.7 MAF adapter | `IAgentSource` cho `AIAgent`; trong tiến trình hoặc `Copilot.MafRunner` + `copilot.plugin.v1` (`CallHostModel/CallHostTool`); `Copilot.Maf.Sdk` | H14 |
| 1.8 DevTools | S-01…S-08 (+ S-07b Key của tôi), S-13, S-14; S-09 cơ bản; S-10 tối thiểu | — |
| 1.9 Widget chuẩn bị sẵn | `@copilot/client`, `<copilot-chat>`, `@copilot/react`, trang demo `/demo/chat`, tài liệu nhúng | — |
| 1.10 Eval tối thiểu | Bộ case + tiêu chí xác định, chạy trong CI bằng `ScriptedChatClient` | H09 |

**Cổng P1 (hành trình thật, như t-platform D-52):**
1. Admin thêm connection instance (model local); người dùng A tự thêm **key OpenAI-compatible của mình** ở S-07b; test kết nối đạt; usage hiện đúng chủ key.
2. Thêm connection **TypeSafe** bằng key của A; Decision playground (S-07c) trả `choice` + confidence; ngắt mạng tới TypeSafe → lượt kế trả bằng heuristic, trace ghi `decided_by=heuristic`.
3. Builder tạo agent `demo-assistant` trong DevTools, gắn 1 tool nội bộ side-effect + 1 tool MCP + tool client `navigate`; thử trong Playground, trace đủ prompt/token/chi phí/connection.
4. Viết 10 case eval, chạy đạt ≥ 8; publish v1.
5. Tạo embed key; mở **trang demo widget**; người dùng A chat → model chạy bằng **key của A**; yêu cầu hành động side-effect → thẻ duyệt hiện trong widget → duyệt → tool chạy thật.
6. Đăng ký một **agent MAF có sẵn** (lấy từ agentic-assistant) → chạy từ widget và Playground; trace có model call + tool call; tool side-effect của agent MAF bị chặn chờ duyệt.
7. Thu hồi key của A giữa chừng → lượt kế báo `PROVIDER_KEY_INVALID` (hoặc rơi về key workspace nếu policy cho phép), trace ghi lý do.
8. Khởi động lại server khi run đang chờ duyệt → duyệt sau khi lên lại → run tiếp tục đúng; widget nối lại bằng `Resume`.
9. `Copilot.Server` publish AOT 0 cảnh báo, khởi động < 300 ms.

## P2 — Mở rộng năng lực
- H08 Memory: L1 tóm tắt cuộn, L3 pgvector + trích nguồn; S-12.
- H10 Workflows: ưu tiên **MAF Workflows qua adapter**; đồ thị có node agent/tool/người duyệt/điều kiện; mẫu pipeline phần mềm; S-11.
- H11 Knowledge: ingest tài liệu (file, URL, Git) → chunk → embedding (embedding theo BYOK).
- H15 MCP server, H16 A2A; MCP client stdio.
- H09 Evals: LLM-as-judge, phản hồi 👍/👎 từ widget thành case.
- Router ngữ nghĩa chọn agent/tool; agent-as-tool.
- Release agent theo môi trường (dev/staging/prod); OIDC tuỳ chọn.
- Widget: đính kèm file, generative UI, gợi ý câu hỏi.

**Cổng P2:** agent hỏi đáp tài liệu nội bộ trích đúng nguồn ≥ 90% trên bộ eval; workflow 5 bước chạy hết với 1 chốt duyệt; Claude Desktop gọi agent Copilot qua MCP.

## P3 — Hệ sinh thái & vận hành
- H12 Connectors (Slack, Jira, GitHub) dạng plugin — clone ingestion + triage → Incident của agentic-assistant.
- Plugin gRPC đóng gói + ký ed25519 + hot-swap (aegis-kernel).
- **Chế độ nhúng Copilot vào app khác, thiết kế dạng plugin** (C-17).
- **Nhúng widget vào app thật** (ứng viên: web t-platform).
- L2 graph memory; H17 adapter AG-UI / OpenAI-compatible nếu cần.
- HA: nhiều instance (pub/sub cho stream sự kiện — Postgres `LISTEN` hoặc Redis), sao lưu/khôi phục.

## Phụ thuộc giữa đợt P1
```
1.1 Lõi ──┬─► 1.3 Provider/BYOK ─┐
          ├─► 1.4 Agent/Tool ────┼─► 1.5 Governance/Run ─► 1.6 Chat proto ─► 1.9 Widget
1.2 Dữ liệu┘                     │                      └─► 1.7 MAF adapter
                                 └──────────────────────────► 1.8 DevTools ◄─ 1.10 Eval
```

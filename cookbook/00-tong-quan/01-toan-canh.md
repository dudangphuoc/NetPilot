# 00/01 — Toàn cảnh Copilot

> Đọc trang này trước. Lý do của từng lựa chọn nằm ở [sổ quyết định](03-quyet-dinh.md).

## 1. Copilot là gì
Một **Agent Harness** tự host: bộ khung chạy agent LLM (vòng lặp suy nghĩ → gọi tool → xin duyệt → hành động → ghi nhớ) đóng gói thành **binary .NET Native AOT**, **không EF Core** (C-01, C-02). Đứng trên hệ sinh thái **Microsoft Agent Framework / `Microsoft.Extensions.AI`** — dùng lại kiểu dữ liệu và agent của hệ sinh thái, chỉ tự viết phần còn thiếu hoặc không chạy được AOT (C-05).

Ba sản phẩm trên cùng một lõi:

| Sản phẩm | Cho ai | Làm gì |
|---|---|---|
| **Harness server** (`Copilot.*`) | Dev backend, admin | Định nghĩa agent bằng manifest hoặc mang agent MAF có sẵn vào; tool viết bằng attribute hoặc cắm MCP; BYOK; governance; lưu trữ run/trace |
| **Admin Dashboard** (web) | Người vận hành, dev dựng agent | **Cấu hình môi trường vận hành** (dev/staging/prod, provider & key, agent, tool, policy, thành viên), **kiểm soát session** (xem trực tiếp, dừng, duyệt, chạy tiếp, kill-switch), Playground, trace, eval |
| **Chatbox UI** (web) | Người dùng cuối | App chat kiểu ChatGPT/Gemini: danh sách hội thoại, stream, markdown/code, đính kèm, tạo lại, sửa câu hỏi, thẻ duyệt HITL; nói **proto qua Connect** (C-23). Widget nhúng để P3 |

## 2. "Dạng module" nghĩa là gì
- **Lõi (Kernel + Harness)** chỉ biết: chạy vòng lặp agent, pipeline middleware, sự kiện, lưu trữ, bảo mật.
- Mọi năng lực khác là **module**: Providers (LLM, BYOK), Tools, Agents, Governance/HITL, Runs, Memory, Workflows, Evals, adapter MAF, Channels (Chat proto, MCP, A2A).
- Module **biên dịch cùng** host (AOT không nạp assembly động), ghép bằng **source generator** + `modules.json` (theo t-platform).
- Mở rộng lúc chạy đi qua **plugin tiến trình ngoài** (MCP hoặc gRPC): tool nặng, connector, **MAF runner** khi agent MAF không chạy được AOT, và chế độ nhúng vào app khác khi cần sau này (C-08, C-17, C-19). Xem [20/03](../20-kien-truc/03-mo-hinh-module.md).

## 3. Sơ đồ
```
 Chatbox UI ─────────────┐
 Admin Dashboard (React) ───────┼─ Connect / gRPC-Web (proto) ─┐
 CLI / SDK .NET ─────────┘                              │      ┌──────────── COPILOT SERVER (AOT) ─────────────┐
 Agent khác ──────────────── A2A (P2) ──────────────────┼────► │ Channels: Chat/Admin (proto) · MCP · A2A      │
 Claude/Cursor… ──────────── MCP server (P2) ───────────┘      │ Runtime: vòng lặp agent (MEAI/MAF types)      │
                                                               │ Modules: Providers(BYOK) · Agents · Tools     │
                                                               │   Governance/HITL · Runs · Memory · Evals · Maf│
                                                               │ Kernel: CQRS sinh mã · Data (.sql) · Outbox   │
                                                               └──────┬────────────┬──────────────┬────────────┘
                                                                      │            │              │
                                                        PostgreSQL+pgvector  LLM providers   Plugin tiến trình ngoài
                                                                             (key của user/   MCP server · MAF runner
                                                                              workspace)      (gRPC) · connector
```

## 4. Một vòng đời agent
| # | Việc | Ai | Module |
|---|---|---|---|
| 1 | Khai key LLM và key decision model (TypeSafe) của mình hoặc của workspace (BYOK), gán model cho tier | Người dùng / Admin | Providers |
| 2 | Viết tool trong code (`[AgentTool]`) hoặc cắm MCP server | Dev | Tools |
| 3 | Tạo agent bằng manifest **hoặc** đăng ký agent MAF viết sẵn | Dev | Agents, Maf |
| 4 | Thử trong Playground, xem trace, sửa, so sánh version | Dev | Admin Dashboard, Runs |
| 5 | Viết bộ eval, chạy chấm điểm trước khi publish | Dev | Evals |
| 6 | Publish version vào môi trường `prod` | Admin | Agents |
| 7 | Người dùng chat; tool đổi trạng thái dừng chờ duyệt | Người dùng cuối | Channels, Governance/HITL |
| 8 | Audit, chi phí token theo chủ key, sự cố → kill-switch | Admin | Observability, Governance |

## 5. Không làm (ít nhất tới P2)
- Không train/fine-tune model (đó là việc của t-platform).
- Không chế độ nhúng harness vào app khác (C-17) — để sau, dưới dạng plugin.
- Không làm widget nhúng ở P1 (C-23) — chỉ Chatbox UI.
- Không AG-UI/SSE (C-10); không giao diện kéo-thả workflow ở P1.
- Không thu phí; token/chi phí chỉ để quan sát.

## 6. Rủi ro chính
| Rủi ro | Giảm thiểu |
|---|---|
| Gói MAF/MEAI/MCP SDK/A2A không sạch AOT | **Spike AOT ở P0** từng gói ([10/04](../10-khao-sat/04-rui-ro-aot.md)); phần không đạt chạy trong **plugin tiến trình ngoài** (MAF runner), không viết lại |
| AOT cấm nạp module động | Module biên dịch cùng + generator; mở rộng động qua plugin |
| Tool sinh schema JSON bằng reflection | Generator sinh lớp con `AIFunction` |
| UI nói proto qua Connect: kích thước gói, tương thích trình duyệt (spike S5: client 34 KB gzip) | Connect-ES đã chạy ở web t-platform; đo kích thước ở P0 |
| Agent gọi tool phá hoại | Governance + HITL + kill-switch, mặc định bật cho tool `side_effect` |
| Lộ key BYOK | Mã hoá at-rest, chỉ giải mã trong bộ nhớ, không bao giờ vào DTO/log/trace; audit mỗi lần dùng key |

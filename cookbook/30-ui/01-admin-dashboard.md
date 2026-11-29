# 30/01 — Admin Dashboard

Web cho người **vận hành và dựng agent**: cấu hình môi trường chạy (provider, key, agent, tool, policy, thành viên), **kiểm soát session** đang chạy (xem, dừng, duyệt, chạy lại), soi trace và chấm điểm. Người dùng cuối không vào đây — họ dùng [Chatbox](02-chatbox.md). Stack và hệ thiết kế dùng lại từ `t-platform/web` (C-14), theo tinh thần t-platform D-42 (mọi thứ trực quan) và D-51 (không chữ giải thích thừa). Quyết định: C-23.

## 1. Điều hướng

```
Admin Dashboard  [workspace: demo ▾]  [môi trường: dev ▾]                      🔔 3 chờ duyệt   👤
├─ Vận hành        Tổng quan · Sessions · Duyệt · Sự cố & kill-switch
├─ Cấu hình        Môi trường · Providers & key · Agents · Tools & plugin · Policies · Thành viên & key
├─ Dựng & thử      Playground · Evals · Decision playground
└─ Quan sát        Runs & trace · Usage & chi phí · Audit
```

## 2. Vận hành — kiểm soát session

| Mã | Màn hình | Nội dung | Phase |
|---|---|---|---|
| S-01 | **Tổng quan** | Session đang chạy, đang chờ duyệt, lỗi 1 giờ qua, token/chi phí hôm nay, provider nào đang mở circuit | P1 |
| S-02 | **Sessions** | Bảng thread/run **trực tiếp** (stream, không polling): người dùng, agent@version, kênh (Chatbox/API/MCP), trạng thái (`running`, `awaiting_approval`, `awaiting_client`, `interrupted`, `completed`, `failed`), số bước, token, thời lượng. Lọc, tìm theo id/người dùng. Hành động: **xem trực tiếp**, **dừng**, **chạy tiếp** run `interrupted`, mở trace | P1 |
| S-03 | **Xem session** | Hội thoại như người dùng thấy + dòng thời gian step bên phải cập nhật realtime; quản trị có thể **dừng** hoặc **duyệt thay** (ghi audit); không gửi tin thay người dùng | P1 |
| S-04 | **Duyệt** | Hàng chờ mọi approval của workspace: tool, tham số (sửa được), luật khớp, agent, người yêu cầu, thời hạn; duyệt/từ chối từng cái hoặc hàng loạt; lọc theo quyền `gov.approve` | P1 |
| S-05 | **Sự cố & kill-switch** | Bật/tắt kill-switch theo agent, theo tool, toàn workspace; lịch sử bật/tắt; danh sách run bị chặn bởi kill-switch | P1 |

## 3. Cấu hình môi trường vận hành

| Mã | Màn hình | Nội dung | Phase |
|---|---|---|---|
| S-06 | **Môi trường** | Các môi trường của workspace (`dev`, `staging`, `prod`): mỗi môi trường ghim **version agent**, **policy pack**, **connection mặc định theo tier**, giới hạn (max steps, timeout, ngân sách/ngày), cờ tính năng; so sánh hai môi trường; **thăng cấp** dev → staging → prod có xác nhận | P1 (dev + prod) · P2 (release đầy đủ) |
| S-07 | **Providers & key** | Connection của instance/workspace (chỉ `key_hint`), giao thức `chat`/`decision`, test kết nối, xoay key, model + tier + giá, mặc định theo tier, chính sách BYOK (cho phép người dùng dùng key riêng / rơi về key workspace) | P1 |
| S-08 | **Agents** | Danh sách agent, version đang dùng ở từng môi trường, số run 24 h, lỗi, chi phí; **editor** form + YAML song song, prompt đã render với biến mẫu, diff giữa version, publish (chặn nếu eval bắt buộc chưa đạt); agent MAF hiện nhãn MAF, chỉ xem | P1 |
| S-09 | **Tools & plugin** | Catalog tool (nội bộ, MCP plugin, client), schema, đánh dấu side-effect, timeout; **thử tool** bằng form sinh từ JSON Schema (vẫn qua governance); trạng thái plugin MCP (sống/chết, khởi động lại) | P1 |
| S-10 | **Policies** | Policy pack theo định dạng YAML (C-13): editor, **thử luật** với một tool call mẫu, xem luật nào khớp | P1 cơ bản · P2 |
| S-11 | **Thành viên & key** | Thành viên và vai trò, API key (tạo — hiện một lần, thu hồi), embed key (để P3) | P1 |

## 4. Dựng & thử

| Mã | Màn hình | Nội dung | Phase |
|---|---|---|---|
| S-12 | **Playground** | Chat với agent ở bản nháp hoặc version bất kỳ, trong môi trường chọn; đổi tạm model/tier/temperature; giả lập tool client; dòng thời gian step bên phải | P1 |
| S-13 | **Evals** | Bộ case (input, kỳ vọng: contains/regex/JSON schema/decision/LLM-judge), chạy, so sánh hai version theo từng case; case tạo từ 👍/👎 của Chatbox | P1 tối thiểu · P2 |
| S-14 | **Decision playground** | State + câu hỏi có kiểu, chọn connection/model (vd. `jev`), xem đáp án, confidence, latency; lưu thành case eval | P1 |

## 5. Quan sát

| Mã | Màn hình | Nội dung | Phase |
|---|---|---|---|
| S-15 | **Runs & trace** | Cây span: hydrate → model call (prompt đầy đủ, response, token, latency, chi phí, connection) → tool call (args, kết quả, policy khớp) → approval; **Replay** từ step bất kỳ với model/prompt khác | P1 |
| S-16 | **Usage & chi phí** | Token/chi phí theo agent, người dùng, **chủ key**, model; theo ngày | P1 |
| S-17 | **Audit** | Mọi thao tác quản trị, approval, tool side-effect, bật kill-switch, xem bí mật | P1 |

## 6. Nguyên tắc
- Mọi số liệu và trạng thái **realtime** qua server stream (`WatchRuns`, `WatchRun`) — không polling.
- Mọi thao tác ảnh hưởng session của người khác (dừng, duyệt thay, kill-switch) cần quyền riêng và **ghi audit**.
- Bí mật luôn che; "hiện" chỉ cho owner và có audit.
- Bảng lệnh (Ctrl/⌘+K): nhảy tới session/run theo id, mở agent, bật kill-switch.
- Chỉ chạy trên host server (C-17); không có bản nhúng.

## 7. Backend cần có

| Năng lực | Ở đâu | Đợt |
|---|---|---|
| Lưu thread/run/step/span; trạng thái `interrupted` khi server khởi động lại | Runs (H07), Observability (H02) | 1.5 |
| `RunService.WatchRuns` (danh sách trực tiếp), `WatchRun`, `CancelRun`, `ResumeRun`, `ReplayRun`, `GetTrace` | Channel Connect | 1.5–1.6 |
| `GovernanceService`: approvals, kill-switch, policy, audit | Governance (H05) | 1.5 |
| Môi trường: bảng `agents.environments` (ghim version agent / template / policy, model theo tier, giới hạn, ngân sách/ngày, cờ), `GetEnvironments` / `SaveEnvironment` / `PromoteEnvironment` — **đã có (C-33)** | Agents (H06) | 1.8 |
| `ProviderService`, `AgentService`, `ToolService`, `EvalService` | các module tương ứng | 1.3, 1.4, 1.10 |
| Đăng nhập phiên (cookie) cho cả Admin Dashboard và Chatbox | Identity (H01) | 1.2b |

## 8. Kỹ thuật
`web/apps/admin-dashboard` dùng chung `web/packages/ui` và `web/packages/client` với Chatbox; phục vụ tại `/admin-dashboard`.

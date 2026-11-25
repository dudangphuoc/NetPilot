# 30/01 — DevTools

Web cho người dựng agent: **dựng → chạy thử → soi → sửa → chấm điểm → publish**. Stack và hệ thiết kế dùng lại từ `t-platform/web` (C-14): React 19, Vite, TanStack Router/Query, Tailwind 4, Radix, cmdk, echarts, Connect-ES. Theo tinh thần t-platform D-42 (mọi thứ phải trực quan hoá) và D-51 (không chữ giải thích thừa).

## 1. Sơ đồ màn hình

| Mã | Màn hình | Nội dung chính | Phase |
|---|---|---|---|
| S-01 | **Agents** | Danh sách agent, version publish, số run 24h, lỗi, chi phí | P1 |
| S-02 | **Agent editor** | Form + YAML song song cho manifest; chọn tool từ catalog; xem prompt đã render với biến mẫu; diff giữa version; nút Publish (chặn nếu eval bắt buộc chưa đạt) | P1 |
| S-03 | **Playground** | Chat với agent (bản nháp hoặc version bất kỳ); khung phải: dòng thời gian step (model ↔ tool ↔ approval) cập nhật realtime; đổi model/tier/temperature tạm thời; giả lập tool client | P1 |
| S-04 | **Run detail / Trace** | Cây span: hydrate → model call (prompt đầy đủ, response, token, latency, chi phí) → tool call (args, kết quả, policy khớp) → approval; nút **Replay** (chạy lại từ step bất kỳ với model/prompt khác) | P1 |
| S-05 | **Runs** | Lọc theo agent, trạng thái, người dùng, kênh (widget/API/MCP), khoảng thời gian; biểu đồ token/chi phí/latency | P1 |
| S-06 | **Tools** | Catalog tool (nội bộ, plugin, client); schema; form **thử tool** sinh từ JSON Schema; trạng thái plugin | P1 |
| S-07 | **Providers** | Connection của instance / workspace (key ẩn, chỉ `key_hint`), test kết nối, xoay key, model + tier + giá, mặc định theo tier, chính sách BYOK của workspace, usage theo chủ key | P1 |
| S-07b | **Key của tôi** | Người dùng tự thêm key LLM riêng (BYOK), chọn model mặc định, xem usage của chính mình | P1 |
| S-07c | **Decision playground** | Nhập state + câu hỏi có kiểu, chọn connection/model (vd. `jev`), xem đáp án, confidence, xác suất, latency; lưu thành case eval | P1 |
| S-08 | **Approvals** | Hàng chờ duyệt: tool, args (sửa được), agent, run, người yêu cầu; duyệt/từ chối hàng loạt | P1 |
| S-09 | **Policies** | Editor policy pack, thử luật với một tool call mẫu, kill-switch | P1 (đọc/sửa cơ bản) · P2 |
| S-10 | **Evals** | Bộ test (input, kỳ vọng: contains/regex/JSON schema/LLM-judge), chạy, so sánh hai version agent theo từng case | P1 tối thiểu · P2 judge |
| S-11 | **Workflows** | Đồ thị workflow (xem), trạng thái node khi chạy | P2 |
| S-12 | **Memory** | Collection, tài liệu, thử truy hồi top-k | P2 |
| S-13 | **Embed** | Tạo embed key, origin cho phép, cấu hình giao diện widget, **xem trước widget** (trang demo) và đoạn mã nhúng sẵn sàng | P1 |
| S-14 | **Settings** | Workspace, thành viên, API key, giữ trace bao lâu | P1 |

## 2. Nguyên tắc
- Mọi thứ realtime qua `WatchRun` (server stream) — không polling.
- Mọi số liệu (token, chi phí, latency) có thể bấm xuống tới span gốc.
- Nội dung bí mật luôn che; nút "hiện" chỉ cho owner và có audit.
- Phím tắt + bảng lệnh (cmdk): mở agent, nhảy tới run theo id, chạy lại.

## 3. Agent MAF trong DevTools
Agent `kind = maf` hiện cùng danh sách S-01 với nhãn MAF; S-02 chỉ xem (manifest sinh từ code), không sửa; S-03/S-04/S-10 dùng như agent manifest — trace có đủ model call / tool call vì chúng đi qua middleware của Copilot ([20/04 §10](../20-kien-truc/04-agent-runtime.md)).

DevTools chỉ chạy trên host server (C-17); không có bản nhúng.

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

## 9. Tri thức
Trang **Tri thức** có sáu tab: Nguồn · Tìm thử · Đồ thị · **Connector** · **Ngữ cảnh** · Hạ tầng. Nghiệp vụ: [20/09](../20-kien-truc/09-tri-thuc.md).

- **Nguồn**: bảng nguồn có cột **Nguồn**: tên connector + `external_id` (cắt ngắn, rê chuột xem đủ) với tài liệu đồng bộ, "Connector đã gỡ"
  với tài liệu được giữ lại khi xoá connector, hoặc "Tải lên". Dưới 768 px cột này hiện dưới tên tài liệu.
- **Connector** (C-55, [20/09](../20-kien-truc/09-tri-thuc.md#connector-nguồn-c-55)):
  - Danh sách: tên, kind, phạm vi, nguồn, lịch, lần chạy kế, trạng thái + bộ đếm lần chạy cuối, số tài liệu; nút **Đồng bộ ngay**, **Kiểm tra**,
    **Sửa**, **Lịch sử**, **Xoá**. Connector `push` chỉ có **Cách đẩy tài liệu**, **Sửa**, **Xoá**.
  - Sau **Đồng bộ ngay** connector hiện "Đang chờ chạy"; danh sách tự làm mới mỗi 3 s khi có connector đang chạy, hoặc tới 60 s sau khi bấm.
  - Form theo kind (S3, Git, Web, Push), có nút **Kiểm tra** trước khi lưu (trừ Push). Ô bí mật dạng password; khi sửa để trống = giữ bí mật cũ
    (gợi ý hiện 4 ký tự cuối). Đổi host của nguồn thì phải nhập lại bí mật.
  - Lịch: ô cron + mẫu nhanh (Thủ công = rỗng, Mỗi giờ `0 * * * *`, Hằng ngày 2:00 `0 2 * * *`), múi giờ (mặc định múi giờ của người dùng trong phiên,
    không có thì `Asia/Ho_Chi_Minh`), xem trước 3 lần chạy kế (cập nhật sau khi ngừng gõ 400 ms).
  - Push: hiện id connector, tên RPC và cách tạo API key gắn workspace.
  - Phạm vi chỉ hiện lựa chọn người dùng được phép: `workspace` khi có `knowledge.manage`, `private` khi có `workspace.read`, `instance` khi là
    quản trị hệ thống (server còn đòi `knowledge.manage`).
  - Xoá: hộp xác nhận có ô "Giữ tài liệu thành nguồn thường". Lịch sử: 20 lần chạy gần nhất, tự làm mới mỗi 3 s khi có lần đang chạy.
  - Màn 390 px không cuộn ngang.
  - Form có ô **Đích**: Nguồn tri thức hoặc Context pack (chỉ hiện pack có lớp khớp phạm vi); khoá khi sửa. Danh sách hiện "→ <tên pack>" với đích context.
- **Ngữ cảnh** (C-56, [20/09](../20-kien-truc/09-tri-thuc.md#ngữ-cảnh-làm-việc-c-56)):
  - Pack nhóm theo lớp **Chung** / **Workspace** / **Cá nhân**. Mỗi pack hiện tiêu đề, tên, số item, số item "lâu không dùng" (stale), thời điểm
    cập nhật, nhãn **Tự nạp**, `MCP · <server>` và số connector đổ vào. Nút **Thêm pack**: lớp Chung chỉ quản trị hệ thống, lớp Workspace cần
    `knowledge.manage`, lớp Cá nhân ai cũng có. **Sửa** / **Xoá** chỉ hiện khi server báo pack sửa được.
  - Bảng item (bấm **Mở** ở pack): cột **Item** (tiêu đề, path, tóm tắt, nhãn **Lâu không dùng**, nhãn **Connector**), **Loại**, **Token**
    (token của tóm tắt), **Nhúng** (trạng thái nhúng, lỗi nếu có), **Cập nhật**. Lọc theo loại; ô tìm theo đường dẫn hoặc tiêu đề.
    Bảng tự làm mới mỗi 3 s khi còn item đang chờ hoặc đang nhúng.
  - Trình sửa item: **Đường dẫn**, **Loại** (rỗng = tự động theo đường dẫn), **Tiêu đề** (rỗng = tự động), **Tóm tắt** (rỗng = `description`
    của frontmatter hoặc đoạn đầu), **Nội dung** (ô chữ font mono, hiện token ước lượng và số byte trên trần 262 144). **Lịch sử phiên bản**:
    **Xem** từng bản, **Khôi phục bản này**.
  - Thẻ **Ngân sách ngữ cảnh**: bảy số cấu hình, chỉ quản trị hệ thống sửa.
  - Thẻ **Xem trước**: nhập câu hỏi và tên các MCP server (tuỳ chọn, cách nhau bằng dấu phẩy hoặc khoảng trắng), xem khối văn bản sẽ ghép vào
    lượt chạy cùng số token ước lượng. Xem trước tính là một lần dùng item.
  - Màn 390 px không cuộn ngang.

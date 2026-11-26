# 20/07 — Quy ước chung

Theo [t-platform 20/07](../../../t-platform/cookbook/20-kien-truc/07-quy-uoc-chung.md), khác ở các điểm dưới.

## 1. Định danh
| Loại | Quy ước | Ví dụ |
|---|---|---|
| ID | UUIDv7 | `0193a1c2-…` |
| Key agent / tool | agent: slug `^[a-z0-9-]{1,64}$`; tool: `<namespace>_<name>` khớp `^[a-zA-Z0-9_-]{1,64}$` (OpenAI không nhận dấu chấm trong tên function); tool plugin: `<plugin>__<tool>`; glob `<namespace>_*` | `support-triage`, `ticket_update`, `github__create_issue` |
| Version agent | số nguyên tăng dần, bất biến | `support-triage@3` |
| Tên tài nguyên RPC | `workspaces/{ws}/agents/{key}` | |
| Token | tiền tố + 40 hex: `cpk_` API key, `cpe_` embed key, `cps_` phiên đăng nhập (chỉ trong cookie), `cpp_` plugin | |

## 2. Thời gian
UTC; nguồn duy nhất `IClock` (cấm `DateTime.UtcNow`); proto `google.protobuf.Timestamp`.

## 3. Mã lỗi
`<MODULE>_<REASON>`; tiền tố: `IAM`, `PROVIDER`, `TOOL`, `AGENT`, `GOV`, `RUN`, `MEM`, `WF`, `EVAL`, `MAF`, `PLUGIN`, `CHANNEL`; mã provider: `PROVIDER_KEY_INVALID`, `PROVIDER_STATE_TOO_LARGE`, `PROVIDER_MODEL_NOT_FOUND`, `PROVIDER_UNAVAILABLE`, `PROVIDER_BAD_RESPONSE`, `PROVIDER_BAD_REQUEST` (provider từ chối request sai, 400/422), `PROVIDER_NO_ELIGIBLE_MODEL`; chung: `CONCURRENCY_CONFLICT`, `VALIDATION_FAILED`, `RATE_LIMITED`. Lỗi tool trả cho model dạng `{ "error": { "code", "message" } }`, không ném xuyên run.

## 4. Sự kiện outbox
`{module}.{Entity}{PastTense}` (`gov.ApprovalGranted`, `agents.AgentPublished`), idempotent theo `event_id`. Khác với **sự kiện run** (proto `AgentEvent`) — sự kiện run không đi outbox mà ghi `runs.steps`.

## 5. Mã và tài liệu
- Mã tiếng Anh; tài liệu `cookbook/` tiếng Việt; mỗi thư mục mã có `index.md` (DocGen sinh phần build).
- Một type một file (CPCODE002); method ≤ 40 dòng (CPCODE004) và comment ≤ 2 dòng × 120 ký tự, không comment trong thân hàm (CPCODE003, CPCODE001) — các luật này **chặn gate**; quá dài thì tách hàm.
- Không unit test kiểu mock tràn lan; nghiệm thu bằng build + gate + kịch bản tích hợp + **eval có model kịch bản** (`ScriptedChatClient`) chạy trong CI.
- Dùng kiểu của MEAI/MAF khi đã có (`ChatMessage`, `AIFunction`, `AIAgent`…); không định nghĩa kiểu song song cùng nghĩa (C-05).

## 6. Phi chức năng (P1)
| Hạng mục | Mục tiêu |
|---|---|
| Khởi động server | < 300 ms tới `ready` (AOT) |
| Bộ nhớ nhàn rỗi | < 80 MB |
| Overhead harness mỗi step (ngoài thời gian model/tool) | p95 < 15 ms |
| Sự kiện tới Chatbox | < 100 ms sau khi nhận từ provider |
| Run đồng thời | ≥ 500 trên 4 vCPU (bị chặn bởi provider, không bởi harness) |
| Kích thước binary | < 60 MB |

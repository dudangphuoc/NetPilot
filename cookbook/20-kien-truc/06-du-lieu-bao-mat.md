# 20/06 — Dữ liệu và bảo mật

Quyết định nền: C-02, C-11, C-13.

## 1. Schema theo module (PostgreSQL 17 + `pgvector`)

| Schema | Bảng chính | Module |
|---|---|---|
| `platform` | `migrations`, `outbox`, `jobs` (hàng đợi nền) | Kernel |
| `iam` | `users`, `workspaces`, `members`, `api_keys` (hash), `embed_keys` (origin, agent, hạn mức) | Identity |
| `llm` | `connections` (protocol `chat`/`decision`, provider_type `openai-compatible`/`anthropic`/`typesafe`/`systemone`…, owner_kind `instance/workspace/user`, owner_id, endpoint, `secret` mã hoá, key_hint 4 ký tự cuối, rotated_at, state), `models` (tier, giá/1k token, ngữ cảnh, `max_state_tokens` cho decision model, `rpm_limit`/`tpm_limit`, state `available/unavailable`), `tier_defaults` (theo chủ), `byok_policy` (workspace cho phép rơi về key instance hay không, ai được tạo key), `usage` (theo phút, theo connection) | Providers |
| `maf` | `runners` (plugin MAF runner, phiên bản, trạng thái), `agents` (agent MAF đã khai: key, version, assembly, runner) | Maf |
| `tools` | `plugins`, `tool_overrides` (bật/tắt, timeout, mô tả sửa) | Tools |
| `agents` | `definitions` (key, version, spec jsonb, state), `templates` (prompt có version) | Agents |
| `gov` | `policies` (pack, version, rules jsonb), `approvals`, `kill_switches`, `audit` | Governance |
| `runs` | `threads`, `messages`, `runs`, `steps` (checkpoint + sự kiện), `spans` (trace) | Runs, Observability |
| `mem` | `collections`, `chunks` (embedding `vector(n)`, source_id, metadata jsonb) | Memory |
| `wf` | `workflows`, `workflow_runs`, `node_runs` | Workflows |
| `evals` | `sets`, `cases`, `eval_runs`, `case_results` | Evals |

- Mọi bảng có `workspace_id` lọc bắt buộc (gate như `MLPSQL010`).
- `runs.steps` / `runs.spans` có thể rất lớn → phân vùng theo tháng (TimescaleDB tuỳ chọn), giữ mặc định 30 ngày, cấu hình được.

## 2. Bí mật và BYOK (C-18)
- API key provider mã hoá `SecretBox` (AES-256-GCM, associated data = id connection; khoá chủ `Security:SecretKeys` = `1:base64;2:base64` — version cao nhất mã hoá, mọi version liệt kê đều giải được; cột `key_version` để xoay khoá chủ), giải mã trong bộ nhớ khi gọi, **không bao giờ** trả ra API, log, trace, sự kiện; API chỉ trả `key_hint`.
- Key của **người dùng** chỉ người đó dùng được (kể cả admin không đọc được, chỉ thu hồi được); key của **workspace** chỉ thành viên workspace; key **instance** do Instance Admin quản lý.
- Mỗi lần dùng key ghi usage (connection, run, token, chi phí); `TestConnection` gọi một request nhỏ nhất để kiểm key.
- Thu hồi/xoay key có hiệu lực ngay ở lần gọi kế tiếp (cache client theo `connection_id + rotated_at`).
- MAF runner không bao giờ nhận key: model call của agent trong runner đi ngược về server (`CallHostModel`).
- Trace/sự kiện **che** tham số tool khai `[Secret]` và giá trị khớp mẫu bí mật (token, key) trước khi lưu.
- Token theo tiền tố + 40 hex (như t-platform): `cpk_` API key người dùng, `cpe_` embed key (công khai), `cps_` phiên đăng nhập trình duyệt (chỉ trong cookie), `cpp_` token plugin.

## 3. Xác thực & quyền
| Bên gọi | Cách |
|---|---|
| Chatbox, Admin Dashboard (người dùng) | Email + mật khẩu (PBKDF2, khoá 15 phút sau 5 lần sai) → cookie `copilot_session` (`HttpOnly`, `SameSite=Strict`, `Secure` khi HTTPS; rảnh 12 giờ / tuyệt đối 7 ngày); cookie bị bỏ qua nếu `Origin` khác host; OIDC/Zitadel tuỳ chọn ở P2 |
| SDK / CLI / server-to-server | `Authorization: Bearer cpk_…` |
| Widget nhúng (P3) | `cpe_…` (công khai, gắn **origin** + **agent** + rate limit) đổi lấy token phiên ngắn hạn; app chủ có thể ký **user token** (HMAC/JWT) để gắn danh tính người dùng cuối |
| Plugin gọi ngược | `cpp_…` theo plugin |

### Vai trò & quyền (C-42)
Một người thuộc nhiều workspace, mỗi nơi một vai trò; Chat chọn workspace ở chip thanh bên (hoặc theo địa chỉ, C-40).
Ma trận vai trò → quyền nằm trong `iam.roles` / `iam.role_permissions` (cache `RoleMatrix` 30 s); quản trị hệ thống sửa ở
Admin Dashboard → **Vai trò & quyền** và thêm vai trò mới. Ai cũng luôn thấy dữ liệu **của chính mình**; quyền mở rộng phạm vi:

| Quyền | owner | admin | developer | member |
|---|---|---|---|---|
| `workspace.read` (Chat, của mình) | ✓ | ✓ | ✓ | ✓ |
| `dashboard.open` | ✓ | ✓ | ✓ | |
| `run.read` (mọi hội thoại) · `usage.read` (usage cả ws) | ✓ | ✓ | | |
| `run.read.dev` (run môi trường dev) | ✓ | ✓ | ✓ | |
| `agent.write` · `tool.write` · `knowledge.manage` | ✓ | ✓ | ✓ | |
| `provider.write` · `gov.write` · `gov.approve` · `workspace.manage` · `member.manage` · `embed.manage` | ✓ | ✓ | | |
| `workspace.admin` (đổi tên/slug) | ✓ | | | |

- Thiếu `run.read`: Sessions chỉ có run của mình (+ run dev nếu có `run.read.dev`); Usage chỉ của mình (`GetUsage.workspace_wide`).
- Vai trò owner: chỉ owner (hoặc quản trị hệ thống) gán / đổi / gỡ; workspace luôn còn ít nhất một owner.
- Vào Admin Dashboard = quản trị hệ thống, hoặc cờ tài khoản `admin_dashboard` **và** vai trò có `dashboard.open`; menu và trang
  lọc theo quyền của workspace đang chọn. Quản trị hệ thống thấy mọi workspace (người dùng chốt).
- **Mã mời** (`iam.invites`, `member.manage`): link `<domain>/chat/?invite=CODE`; đăng ký kèm mã → vào workspace đó với vai trò
  của mã (không tạo workspace cá nhân); người đã đăng nhập mở link → tham gia thêm workspace. Không mã → workspace cá nhân.
- Vai trò cũ đổi: builder → developer, approver/viewer → member.

## 4. An toàn agent
- Prompt injection: guardrail đầu vào (mẫu tiếng Anh + Việt như M15 t-platform), tách rõ nội dung tool trả về khỏi chỉ dẫn hệ thống (đánh dấu nguồn).
- PII: `off | redact | block` theo agent.
- Tool mạng: allowlist host; chặn IP nội bộ (chống SSRF) mặc định.
- Plugin `untrusted`: chạy với env tối thiểu, không nhận token người dùng.
- Mọi thao tác quản trị + mọi approval + mọi tool side-effect → `gov.audit`.

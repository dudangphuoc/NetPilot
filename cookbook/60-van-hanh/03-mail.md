# 60/03 — Mail (Cloudflare Email, C-44)

Từ 2026-11-27 mail của `hexbox.vn` do Cloudflare đảm nhận; Stalwart trên `rvs` (C-43) đã gỡ.

## Nhận: Email Routing
- Cloudflare → Email Service → **Email Routing** → `hexbox.vn`. Trạng thái Enabled, DNS Locked.
- Quy tắc: `admin@hexbox.vn`, `postmaster@hexbox.vn` → `dudphuoc@gmail.com` (địa chỉ đích đã xác minh). Catch-all: tắt (Drop).
  Thêm địa chỉ mới = thêm routing rule; địa chỉ đích mới phải bấm link xác minh trong thư Cloudflare gửi.
- Không có hộp thư: thư được chuyển tiếp, trả lời từ Gmail sẽ mang địa chỉ Gmail.

## Gửi: Email Sending (beta)
- Cloudflare → Email Service → **Email Sending** → `hexbox.vn` đã onboard (gửi được từ `…@hexbox.vn`, bounce qua `cf-bounce`).
- REST: `POST https://api.cloudflare.com/client/v4/accounts/{account_id}/email/sending/send`, `Authorization: Bearer <token>`,
  body `{ "to", "from", "subject", "html", "text" }`. SMTP: `smtp.mx.cloudflare.net:465` (TLS ngầm), user `api_token`,
  mật khẩu = API token. Token cần quyền **Email Sending: Edit**; lưu trong secret, không commit.
- **Giới hạn gói Workers Free**: chỉ gửi tới *địa chỉ đích đã xác minh* (REST 403 / SMTP 550 với người nhận khác). Gửi cho
  người dùng bất kỳ (mail đăng ký, quên mật khẩu) cần **Workers Paid** ($5/tháng, 3.000 thư/tháng, sau đó $0,35/1.000).
  Hạn mức ngày cho tài khoản mới không công bố; vượt → 429 / 451.

## DNS (Cloudflare quản lý)
| Tên | Bản ghi | Của |
|---|---|---|
| `hexbox.vn` | MX `route1/2/3.mx.cloudflare.net` · TXT `v=spf1 include:_spf.mx.cloudflare.net ~all` | Routing (khoá) |
| `cf2024-1._domainkey` | DKIM | Routing (khoá) |
| `cf-bounce` | MX route1/2/3 · SPF · `cf-bounce._domainkey` DKIM | Sending |
| `_dmarc` | `v=DMARC1; p=none; rua=mailto:postmaster@hexbox.vn` | giữ từ trước; siết `p=quarantine` khi gửi ổn định |

Bản ghi của Stalwart (A `mail`, MX `mail.hexbox.vn`, SPF `ip4:45.119.212.162`, DKIM `v1-*-20261127`) đã xoá.

## Đã gỡ (2026-11-27)
- `rvs`: dịch vụ `stalwart`, binary, user, `/etc/stalwart`, `/var/lib/stalwart`; cổng 25/465/587/993/18080 không còn ai nghe.
  Sao lưu: `/root/backups/stalwart-20261127231002.tgz` trên `rvs` (xoá khi chắc không cần).
- gitops `apps/copilot`: `mailWeb`, `templates/mail-web.yaml`, CA origin-pull; secret `mail-web-tls`, `mail-admin-tls`.
- Cloudflare: Access app `mail-admin` + policy, Configuration Rule SSL cho `mail-admin`, Authenticated Origin Pulls (tắt).

## Còn phải làm
1. Copilot gửi mail qua Email Sending (REST, token trong secret `copilot-env`) — quyết định nâng Workers Paid trước khi gửi
   cho người dùng thật.
2. Đăng nhập Google (cần OAuth client của Google).

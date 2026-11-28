# 60/03 — Mail server (Postfix + Dovecot + Roundcube trên rvs, C-45)

Mail của `hexbox.vn` tự vận hành bằng phần mềm mã nguồn mở, miễn phí, có giao diện; chạy systemd trên VPS `rvs`
(45.119.212.162), ngoài k3s để mail vẫn chạy khi cenos sập. Không dùng Stalwart (C-43, đã gỡ) hay dịch vụ trả phí
(Cloudflare Email, C-44, đã tắt).

| Thành phần | Vai trò | Nguồn |
|---|---|---|
| Postfix 3.6 | SMTP nhận (25) + gửi có xác thực (587 STARTTLS, 465 TLS) | Ubuntu 22.04 |
| Dovecot 2.3 | IMAP (993), giao thư (LMTP), Sieve (chuyển spam vào Junk), xác thực cho Postfix | Ubuntu 22.04 |
| Rspamd + Redis | lọc spam, ký DKIM (selector `mail`) | `rspamd.com/apt-stable` |
| Roundcube 1.6 LTS | **webmail** cho người dùng: đọc/gửi thư, đổi mật khẩu, lọc thư | GitHub release |
| PostfixAdmin 4 | **trang quản trị**: domain, hộp thư, alias | GitHub release |

Dữ liệu cấu hình (domain/hộp thư/alias) trong SQLite `/var/lib/postfixadmin/postfixadmin.db`; thư ở `/var/vmail/<domain>/<user>/Maildir`.
RAM cả bộ ~410 MB (máy còn ~1 GB trống, CrowdSec chiếm 1,8 GB).

## Cài / nâng cấp
`deploy/mail/install.sh` (chạy lại được; đổi `ROUNDCUBE` / `POSTFIXADMIN` trong script để nâng cấp). Script sinh mật khẩu
vào `/root/mail-credentials` (0600, không in ra): `ADMIN_*` (quản trị + hộp thư `admin@`), `NOREPLY_*` (hộp thư
`no-reply@` cho Copilot gửi mail). Xem: `ssh 45.119.212.162-vps cat /root/mail-credentials`.

## Dùng
- **Webmail**: https://mail.hexbox.vn — đăng nhập bằng địa chỉ đầy đủ (vd. `admin@hexbox.vn`) hoặc chỉ phần trước `@`.
  Cài đặt → Mật khẩu để tự đổi mật khẩu; Cài đặt → Bộ lọc (Sieve).
- **Quản trị**: https://mail.hexbox.vn/postfixadmin/ — đăng nhập `admin@hexbox.vn`; thêm hộp thư ở Virtual List → Add Mailbox,
  alias ở Add Alias. Alias mặc định `abuse@ hostmaster@ postmaster@ webmaster@` → `admin@`.
- **Ứng dụng mail** (Thunderbird, Apple Mail, điện thoại): IMAP `mail.hexbox.vn:993` SSL/TLS; SMTP `mail.hexbox.vn:465` SSL/TLS
  (hoặc 587 STARTTLS); tên đăng nhập = địa chỉ đầy đủ.
- **Copilot gửi mail**: SMTP `mail.hexbox.vn:587` STARTTLS, user `no-reply@hexbox.vn` (Postfix chặn gửi bằng địa chỉ khác
  với tài khoản đăng nhập).

## Web qua Traefik
Cổng 80/443 của IP thuộc Traefik (k3s trên cenos). gitops `apps/copilot` (`mailWeb`, `templates/mail-web.yaml`): Traefik →
pod nginx `mail-web-proxy` → WireGuard `10.8.0.1:18080` → nginx + PHP-FPM trên rvs. Cổng 80 cho
`/.well-known/acme-challenge/` đi thẳng (certbot trên rvs), còn lại chuyển HTTPS; HTTPS dùng chứng chỉ cert-manager `mail-web-tls`.

## TLS cổng mail
certbot (webroot `/var/www/letsencrypt`, khoá ECDSA, đăng ký không email) cấp `/etc/letsencrypt/live/mail.hexbox.vn/`;
`certbot.timer` tự gia hạn, hook `renewal-hooks/deploy/mail-reload` reload Postfix + Dovecot.

## DNS (Cloudflare, DNS only)
| Tên | Bản ghi |
|---|---|
| `mail.hexbox.vn` | A `45.119.212.162` (**DNS only** — không proxy, SMTP/IMAP không qua được Cloudflare) |
| `hexbox.vn` | MX `10 mail.hexbox.vn` · TXT `v=spf1 mx ~all` |
| `mail._domainkey` | DKIM RSA 2048 (`/var/lib/rspamd/dkim/hexbox.vn.mail.txt`) |
| `_dmarc` | `v=DMARC1; p=none; rua=mailto:postmaster@hexbox.vn` (siết `quarantine` khi gửi ổn định) |

## Đã kiểm (2026-11-27)
- Cổng 25 từ Internet: check-host 5/6 điểm vào được; 465/587/993 chứng chỉ Let's Encrypt `mail.hexbox.vn`.
- Giao nội bộ vào `admin@`; gửi qua 587 có xác thực bằng `no-reply@` → thư có `DKIM-Signature d=hexbox.vn s=mail`.
- IMAP xác thực được; thư mục Drafts/Sent/Junk/Trash/Archive tự tạo. Roundcube và PostfixAdmin mở được qua HTTPS.

## Lưu ý
- `127.0.0.1:6379` trên rvs bị DNAT sang hostPort của một pod k3s (Redis có mật khẩu) → Redis của mail chạy cổng **6390**;
  để 6379 thì Rspamd lỗi NOAUTH và mỗi thư trễ ~25 s (đã sửa 2026-11-27, còn ~4 s).
- Gmail → `admin@` vào INBOX (SPF/DKIM/DMARC của Gmail pass). Thư từ server sang Gmail đang vào **Spam**: thiếu PTR là
  nguyên nhân chính (IP/domain còn mới cũng góp phần) — PTR đã có từ 2026-11-28.
- Mọi khách web tới nginx trên rvs cùng IP `10.8.0.2` (IP thật mất ở svclb) → không chặn brute-force theo IP được; đặt mật khẩu dài.
- Bản cũ Stalwart: sao lưu `/root/backups/stalwart-20261127231002.tgz` trên rvs (xoá khi chắc không cần).

## Còn phải làm
1. ~~PTR~~ ✅ Long Vân đã đặt 2026-11-28: `45.119.212.162 → mail.hexbox.vn`, khớp A và HELO (FCrDNS).
2. ~~Copilot gửi mail~~ → C-46 (quên mật khẩu, xác minh, lời mời qua `no-reply@`); còn đăng nhập Google.
3. Sao lưu `/var/vmail`, `/var/lib/postfixadmin`, `/var/lib/roundcube`, `/var/lib/rspamd/dkim` định kỳ sang cenos.

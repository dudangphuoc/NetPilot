# 60/03 — Mail server (Postfix + Dovecot + Roundcube trên mail-vps, C-45)

Mail của `example.com` tự vận hành bằng phần mềm mã nguồn mở, miễn phí, có giao diện; chạy systemd trên VPS `mail-vps`
(<public-ip>), ngoài k3s để mail vẫn chạy khi prod sập. Không dùng Stalwart (C-43, đã gỡ) hay dịch vụ trả phí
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
`no-reply@` cho Copilot gửi mail). Xem: `ssh <mail-ssh> cat /root/mail-credentials`.

## Dùng
- **Webmail**: https://mail.example.com — đăng nhập bằng địa chỉ đầy đủ (vd. `admin@example.com`) hoặc chỉ phần trước `@`.
  Cài đặt → Mật khẩu để tự đổi mật khẩu; Cài đặt → Bộ lọc (Sieve).
- **Quản trị**: https://mail.example.com/postfixadmin/ — đăng nhập `admin@example.com`; thêm hộp thư ở Virtual List → Add Mailbox,
  alias ở Add Alias. Alias mặc định `abuse@ hostmaster@ postmaster@ webmaster@` → `admin@`.
- **Ứng dụng mail** (Thunderbird, Apple Mail, điện thoại): IMAP `mail.example.com:993` SSL/TLS; SMTP `mail.example.com:465` SSL/TLS
  (hoặc 587 STARTTLS); tên đăng nhập = địa chỉ đầy đủ.
- **Copilot gửi mail**: SMTP `mail.example.com:587` STARTTLS, user `no-reply@example.com` (Postfix chặn gửi bằng địa chỉ khác
  với tài khoản đăng nhập).

## Web qua Traefik
Cổng 80/443 của IP thuộc Traefik (k3s trên prod). gitops `apps/copilot` (`mailWeb`, `templates/mail-web.yaml`): Traefik →
pod nginx `mail-web-proxy` → WireGuard `10.8.0.1:18080` → nginx + PHP-FPM trên mail-vps. Cổng 80 cho
`/.well-known/acme-challenge/` đi thẳng (certbot trên mail-vps), còn lại chuyển HTTPS; HTTPS dùng chứng chỉ cert-manager `mail-web-tls`.

## TLS cổng mail
certbot (webroot `/var/www/letsencrypt`, khoá ECDSA, đăng ký không email) cấp `/etc/letsencrypt/live/mail.example.com/`;
`certbot.timer` tự gia hạn, hook `renewal-hooks/deploy/mail-reload` reload Postfix + Dovecot.

## DNS (Cloudflare, DNS only)
| Tên | Bản ghi |
|---|---|
| `mail.example.com` | A `<public-ip>` (**DNS only** — không proxy, SMTP/IMAP không qua được Cloudflare) |
| `example.com` | MX `10 mail.example.com` · TXT `v=spf1 mx ~all` |
| `mail._domainkey` | DKIM RSA 2048 (`/var/lib/rspamd/dkim/example.com.mail.txt`) |
| `_dmarc` | `v=DMARC1; p=none; rua=mailto:postmaster@example.com` (siết `quarantine` khi gửi ổn định) |

## Đã kiểm (2026-11-27)
- Cổng 25 từ Internet: check-host 5/6 điểm vào được; 465/587/993 chứng chỉ Let's Encrypt `mail.example.com`.
- Giao nội bộ vào `admin@`; gửi qua 587 có xác thực bằng `no-reply@` → thư có `DKIM-Signature d=example.com s=mail`.
- IMAP xác thực được; thư mục Drafts/Sent/Junk/Trash/Archive tự tạo. Roundcube và PostfixAdmin mở được qua HTTPS.

## Lưu ý
- System.Net.Mail (Copilot) không đặt `Message-ID` — Gmail coi là dấu hiệu spam. `local_header_rewrite_clients` có
  `permit_sasl_authenticated` để Postfix tự thêm `Message-ID`/`Date` cho thư gửi qua 587/465 (2026-11-28).
- `127.0.0.1:6379` trên mail-vps bị DNAT sang hostPort của một pod k3s (Redis có mật khẩu) → Redis của mail chạy cổng **6390**;
  để 6379 thì Rspamd lỗi NOAUTH và mỗi thư trễ ~25 s (đã sửa 2026-11-27, còn ~4 s).
- Gmail → `admin@` vào INBOX (SPF/DKIM/DMARC của Gmail pass). Thư từ server sang Gmail đang vào **Spam**: thiếu PTR là
  nguyên nhân chính (IP/domain còn mới cũng góp phần) — PTR đã có từ 2026-11-28.
- Mọi khách web tới nginx trên mail-vps cùng IP `10.8.0.2` (IP thật mất ở svclb) → không chặn brute-force theo IP được; đặt mật khẩu dài.
- Bản cũ Stalwart: sao lưu `/root/backups/stalwart-20261127231002.tgz` trên mail-vps (xoá khi chắc không cần).

## Còn phải làm
1. ~~PTR~~ ✅ nhà cung cấp VPS đã đặt 2026-11-28: `<public-ip> → mail.example.com`, khớp A và HELO (FCrDNS).
2. ~~Copilot gửi mail~~ → C-46 (quên mật khẩu, xác minh, lời mời qua `no-reply@`); còn đăng nhập Google.
3. Sao lưu `/var/vmail`, `/var/lib/postfixadmin`, `/var/lib/roundcube`, `/var/lib/rspamd/dkim` định kỳ sang prod.

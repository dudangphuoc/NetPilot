# 60/03 — Mail server (Stalwart trên rvs, C-43)

## Vì sao ở đây
- cenos (control plane k3s duy nhất) ở mạng nhà Viettel: IP ra `116.108.94.149` là IP dân dụng, không có PTR → Gmail/Outlook
  chấm spam hoặc từ chối. Không gửi mail trực tiếp từ cenos.
- `rvs` (VPS Long Vân, Ubuntu 22.04, IP cố định `45.119.212.162`, worker k3s nối cenos qua WireGuard `10.8.0.0/24`): ra cổng 25
  được, có thể xin PTR. Mail chạy **ngoài k3s** (systemd) để cenos sập / khởi động lại không kéo mail theo (k3s agent không
  khởi động pod khi thiếu control plane).

## Cài đặt
- `deploy/mail/install.sh` (chạy lại được; đổi `VERSION` để nâng cấp): Stalwart `v1.1.0` từ GitHub release, user `stalwart`,
  `/etc/stalwart` (config.json + `stalwart.env`), dữ liệu RocksDB `/var/lib/stalwart`, log `/var/log/stalwart`, unit
  `stalwart.service` có `MemoryHigh=500M`/`MemoryMax=700M` (rvs chỉ 4 GB, k3s agent + frps chiếm phần lớn).
- Cổng 8080 trên rvs là của CrowdSec → trang khởi tạo/khôi phục ở `18080` (`STALWART_RECOVERY_MODE_PORT`).
- Mật khẩu admin khởi tạo / khôi phục: `STALWART_RECOVERY_ADMIN` trong `/etc/stalwart/stalwart.env` (root:stalwart 0640) —
  `ssh 45.119.212.162-vps "grep STALWART_RECOVERY_ADMIN /etc/stalwart/stalwart.env"`. Tài khoản `admin@hexbox.vn` do trình
  cài đặt tạo, mật khẩu chỉ hiện một lần.

## Listener (sửa trong WebUI → Settings → Network → Listeners, cần khởi động lại)
| Listener | Bind | TLS |
|---|---|---|
| smtp | `[::]:25` | STARTTLS |
| submission | `[::]:587` | STARTTLS — Copilot gửi qua đây (`10.8.0.1:587` từ cenos) |
| submissions | `[::]:465` | ngầm định |
| imaps | `[::]:993` | ngầm định |
| http (web + quản trị) | `127.0.0.1:18080`, `10.8.0.1:18080` | không — qua Traefik (WireGuard) hoặc SSH tunnel |

Không mở 80/443 (thuộc Traefik qua svclb), 143/110/995/4190. Tường lửa rvs giữ nguyên (người dùng chốt).

Vào trang quản trị: **https://mail-admin.hexbox.vn** (Cloudflare Access, xem dưới). Ở chế độ thường WebUI chỉ nhận đăng nhập từ
`STALWART_PUBLIC_URL`; mở qua SSH tunnel `127.0.0.1` sẽ báo "Unknown client id".
Khôi phục (khi web hỏng): thêm `STALWART_RECOVERY_MODE=true` vào env, `systemctl restart stalwart` (chỉ chạy WebUI, **mail
ngưng**), `ssh -f -N -L 18080:127.0.0.1:18080 45.119.212.162-vps`, mở `http://127.0.0.1:18080/admin` bằng recovery admin;
sửa xong xoá dòng, restart, đóng tunnel.

## Web: https://mail.hexbox.vn
- Cổng 80/443 của `45.119.212.162` thuộc Traefik (k3s trên cenos), nên web của Stalwart đi:
  Traefik → Service `mail-web` → pod nginx `mail-web-proxy` (namespace `copilot`) → WireGuard `10.8.0.1:18080` → Stalwart.
  Cấu hình trong gitops `apps/copilot` (`mailWeb` trong values, `templates/mail-web.yaml`); chứng chỉ Let's Encrypt
  `mail-web-tls` do cert-manager (DNS-01 Cloudflare) cấp và tự gia hạn.
- Dùng pod nginx thay vì Service không selector + EndpointSlice vì ArgoCD loại trừ Endpoints/EndpointSlice (argocd-cm).
- Công khai: `/account` (cổng tài khoản: đổi mật khẩu, thiết bị…), JMAP (`/.well-known/jmap`), OAuth discovery. **Không**
  định tuyến `/admin` (404) — quản trị chỉ qua SSH tunnel. HTTP tự chuyển HTTPS. `STALWART_PUBLIC_URL=https://mail.hexbox.vn`.
- Stalwart v1.1.0 không kèm webmail (`/webmail/` 404 ngay trên Stalwart); đọc thư bằng ứng dụng mail (IMAP 993 / SMTP 465).
- Web phụ thuộc cenos (Traefik); gửi/nhận thư thì không.
- Mọi khách web tới Stalwart cùng một IP `10.8.0.2` (IP thật mất ở svclb). Bot quét `*.php` từng làm Stalwart tự cấm IP này
  (`security.scan-ban`, 2026-11-27) → web 502. Đã gỡ và thêm `10.8.0.2` vào Settings → Security → **Allowed IPs**; đổi lại web
  không còn tự cấm theo IP (đăng nhập vẫn có giới hạn của Stalwart).

## Quản trị: https://mail-admin.hexbox.vn
- Cloudflare (proxy cam, wildcard) → Access app `mail-admin` (policy `mail-admin owners`: email tài khoản Cloudflare +
  `admin@hexbox.vn`) → Traefik IngressRoute `mail-admin` → `mail-web` → Stalwart; `/` chuyển `/admin/`.
- Chặn vòng qua Cloudflare bằng IP: TLSOption `cloudflare-origin-pull` bắt chứng chỉ client ký bởi CA origin-pull của
  Cloudflare (`apps/copilot/files/cloudflare-origin-pull-ca.pem`, hết hạn 2029). Cloudflare: SSL/TLS → Origin Server →
  Authenticated Origin Pulls **Global** bật; Configuration Rule `mail-admin: SSL Full (strict)` cho riêng host này (zone vẫn
  Flexible). Gọi thẳng `--resolve mail-admin.hexbox.vn:443:45.119.212.162` → hỏng TLS (đã kiểm).

## Đã kiểm (2026-11-27)
- mail-admin: Access 302 → đăng nhập Cloudflare; vào thẳng IP bị chặn; `mail.hexbox.vn/admin` 404.
- RAM ~110 MB; banner `220 mail.hexbox.vn Stalwart ESMTP`; 465/993 TLS (đang là chứng chỉ tự ký).
- Cổng 25 từ Internet: check-host.net 4/5 điểm vào được. Mạng Viettel nhà (cenos, máy dev) không tới được cổng 25 của VPS —
  do nhà mạng, không ảnh hưởng mail server khác gửi tới.

## Còn phải làm
1. **PTR** `45.119.212.162 → mail.hexbox.vn` (ticket Long Vân) và xác nhận không chặn 25 ra.
2. ~~DNS~~ ✅ đã thêm 2026-11-27 theo `deploy/mail/dns-hexbox.vn.txt` (A mail DNS only, MX, SPF, 2 DKIM, DMARC p=none).
3. **TLS cho SMTP/IMAP** (465/587/993 vẫn chứng chỉ tự ký; web đã có Let's Encrypt qua cert-manager): ACME DNS-01 trong
   Stalwart với Cloudflare API token (WebUI → TLS → ACME Providers + DNS provider) — HTTP-01/TLS-ALPN-01 không dùng được.
4. Copilot gửi mail (SMTP 587 + tài khoản riêng, ví dụ `no-reply@hexbox.vn`), đăng nhập Google — việc kế tiếp.
5. Sao lưu `/var/lib/stalwart` + `/etc/stalwart` định kỳ sang cenos.

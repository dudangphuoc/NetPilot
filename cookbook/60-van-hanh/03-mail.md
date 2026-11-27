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
| http (quản trị) | `127.0.0.1:18080`, `10.8.0.1:18080` | không — chỉ qua SSH tunnel / WireGuard |

Không mở 80/443 (thuộc Traefik qua svclb), 143/110/995/4190. Tường lửa rvs giữ nguyên (người dùng chốt).

Vào trang quản trị: `ssh -f -N -L 127.0.0.1:18081:127.0.0.1:18080 45.119.212.162-vps` rồi mở `http://127.0.0.1:18081/admin`.
Khôi phục: thêm `STALWART_RECOVERY_MODE=true` vào env, `systemctl restart stalwart`, sửa xong thì xoá dòng và restart.

## Đã kiểm (2026-11-27)
- RAM ~110 MB; banner `220 mail.hexbox.vn Stalwart ESMTP`; 465/993 TLS (đang là chứng chỉ tự ký).
- Cổng 25 từ Internet: check-host.net 4/5 điểm vào được. Mạng Viettel nhà (cenos, máy dev) không tới được cổng 25 của VPS —
  do nhà mạng, không ảnh hưởng mail server khác gửi tới.

## Còn phải làm
1. **PTR** `45.119.212.162 → mail.hexbox.vn` (ticket Long Vân) và xác nhận không chặn 25 ra.
2. **DNS** trong Cloudflare theo `deploy/mail/dns-hexbox.vn.txt` (MX, SPF sửa include hỏng, DKIM ed25519 + RSA, DMARC p=none).
3. **TLS**: ACME DNS-01 với Cloudflare API token (WebUI → TLS → ACME Providers + DNS provider) — HTTP-01/TLS-ALPN-01 không
   dùng được vì 80/443 trên rvs thuộc Traefik.
4. Copilot gửi mail (SMTP 587 + tài khoản riêng, ví dụ `no-reply@hexbox.vn`), đăng nhập Google — việc kế tiếp.
5. Sao lưu `/var/lib/stalwart` + `/etc/stalwart` định kỳ sang cenos.

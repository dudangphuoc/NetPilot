# 60/01 — Infra + node WireGuard (C-27, đường chạy chính)

Bản đồ thư mục `deploy/`: [deploy/README.md](../../deploy/README.md).

```
PC bất kỳ ──(WireGuard UDP 51830, qua frp 45.119.212.162 nếu ở ngoài LAN)──▶ wg-hub 10.90.0.1
copilot/node 10.90.0.x                                                          │ NAT
                                                       172.31.90.10 Postgres ◀──┤
                                                       172.31.90.20 Ollama   ◀──┘
```

## Dựng infra (một lần, máy 192.168.1.85)
```bash
deploy/infra/up.sh      # copy compose + .env, build ảnh hub, compose up, pull qwen3:8b + bge-m3, in public key hub
```
Không động vào container của dự án khác trên máy đó. Docker Desktop qua SSH: script dùng `DOCKER_CONFIG` riêng và `DOCKER_BUILDKIT=0`.

## Ra ngoài LAN
frp trên 45.119.212.162 đã chuyển **UDP 51830** về `192.168.1.85:51830`. Node ngoài LAN: đặt
`COPILOT_WG_HUB_ENDPOINT=45.119.212.162:51830` trong `deploy/node/.env` (hoặc export trước khi chạy `init.sh`).

## Chạy một node
```bash
deploy/node/init.sh 10.90.0.10                       # .env (mật khẩu DB, pepper, khoá bí mật), sinh key, thêm peer vào hub
deploy/node/build.sh                                  # build web + AOT linux-arm64 trên máy này (2 CPU)
docker compose up -d                                  # compose.yaml ở gốc → http://127.0.0.1:8088
```
Mỗi node một địa chỉ overlay khác nhau. Mẫu biến: `deploy/node/.env.example`.

## Tài khoản admin
`init.sh` ghi vào `deploy/node/.env` (chmod 600) `COPILOT_ADMIN_EMAIL` (mặc định `admin@copilot.local`) và
`COPILOT_ADMIN_PASSWORD` ngẫu nhiên. Node tạo admin **một lần** khi khởi động (đã có admin thì bỏ qua); API key in ra lúc
tạo bị lọc khỏi log — tạo key mới trong Admin Dashboard → Thành viên & key. Đổi mật khẩu sau lần đăng nhập đầu.

## Dọn sạch và chạy lại từ đầu
```bash
deploy/reset.sh --yes                  # xoá DB, peer của hub, key node, .env → dựng lại infra + node + admin mới
deploy/reset.sh --yes --keep-models    # giữ volume Ollama (khỏi tải lại ~6,5 GB)
deploy/reset.sh --yes --no-start       # chỉ dọn
```
Chỉ xoá container/volume `copilot-*`; node ở PC khác phải chạy lại `init.sh`. Trạng thái: Admin Dashboard → **Hạ tầng**.

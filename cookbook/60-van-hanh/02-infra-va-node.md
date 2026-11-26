# Infra Windows + node WireGuard (C-27)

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
Cấu hình frp trên 45.119.212.162 chuyển **UDP 51830** về `192.168.1.85:51830`; node ngoài LAN đặt
`COPILOT_WG_HUB_ENDPOINT=45.119.212.162:51830` trong `deploy/node/.env`.

## Chạy một node
```bash
deploy/node/init.sh 10.90.0.10                       # .env (mật khẩu DB, pepper, khoá bí mật), sinh key, thêm peer vào hub
deploy/node/build.sh                                  # build web + AOT linux-arm64 trên máy này (2 CPU)
docker compose up -d                                  # compose.yaml ở gốc → http://127.0.0.1:8088
```
Mỗi node một địa chỉ overlay khác nhau. Lần đầu tạo admin (mật khẩu đọc từ biến môi trường, không qua tham số):
```bash
docker compose exec -e COPILOT_ADMIN_PASSWORD node \
  /app/copilot admin bootstrap --email admin@… --name "Quản trị" --workspace main
```
Trạng thái: DevTools → **Hạ tầng**.

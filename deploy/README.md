# deploy/ — chạy Copilot ở đâu, bằng gì

Người mới chỉ cần đọc mục **1** và **2**. Chi tiết: [cookbook 60/01](../cookbook/60-van-hanh/01-infra-va-node.md).

```
                         ┌──────────── máy infra (<infra-host>) ─────────────┐
 PC của bạn              │  deploy/infra                                      │
 deploy/node             │   wg-hub   10.90.0.1  (WireGuard, UDP 51830)       │
 ┌──────────────────┐    │   postgres 172.31.90.10 (pgvector + Apache AGE)   │
 │ copilot-node     │◀──▶│   ollama   172.31.90.20 (qwen3:8b, bge-m3, vl)    │
 │ copilot-maf-runner│ WG │   sandbox  172.31.91.30 (file, không ra Internet) │
 └──────────────────┘    └────────────────────────────────────────────────────┘
  http://127.0.0.1:8088/chat/ · /admin-dashboard/
```

## 1. Thư mục

| Thư mục | Chạy ở đâu | Dùng khi nào | Nội dung |
|---|---|---|---|
| [`infra/`](infra) | máy infra | Một lần, hoặc khi đổi Postgres/Ollama/sandbox | `up.sh` (dựng/cập nhật qua SSH), `compose.yaml`, `add-peer.sh`, ảnh `postgres/`, `sandbox/`, `wg-hub/`; runner CI `runner/` + `runner.sh` |
| [`node/`](node) | PC dev của bạn | Hằng ngày | `init.sh` (một lần), `build.sh` (build ảnh), `compose.yaml`, `node.Dockerfile` + `node-entry.sh`, `runner.Dockerfile`, `connector.Dockerfile` (C-36, tuỳ chọn: `COPILOT_BUILD_CONNECTOR=1 build.sh`, `--profile connector`) |
| [`local/`](local) | laptop, **không cần máy infra** | Người mới, làm offline | `compose.local.yaml` ở gốc + `local/init.sh`; Postgres AGE + node trên máy; Ollama CPU (`--profile llm`), sandbox (`--profile files`) tuỳ chọn |
| [`reset.sh`](reset.sh) | PC dev | Khi muốn xoá sạch DB + key và dựng lại | **Xoá dữ liệu** — hỏi trước khi chạy |
| [`ci/`](ci) | runner CI `netpilot-infra` | GitHub Actions gọi | `gates.sh`, `web.sh`, `scenarios.sh`, `images.sh` (mỗi job một script, chung `common.sh`), `Dockerfile` (toolbox), `release.sh` (ghi tag vào gitops-org) |
| [`k3s/`](k3s) | **prod** trên cụm k3s `prod` | Thiết lập một lần; triển khai thì chỉ merge vào `main` | `bootstrap.sh` (secret + peer), `move-db.sh`, `tunnel.sh` — [cookbook 60/02](../cookbook/60-van-hanh/02-k3s-prod.md) |
| [`mail/`](mail) | **mail** `mail.example.com` (Postfix, Dovecot, Rspamd, Roundcube, PostfixAdmin) trên VPS `mail-vps`, ngoài k3s (C-45) | Chạy lại `install.sh` để cập nhật / nâng cấp | `install.sh` — [cookbook 60/03](../cookbook/60-van-hanh/03-mail.md) |

`compose.yaml` ở gốc repo chỉ `include` `deploy/node/compose.yaml` + `deploy/node/.env`.

## 2. Lần đầu trên một PC

```bash
deploy/node/init.sh 10.90.0.10   # tạo deploy/node/.env, key WireGuard, đăng ký peer với hub (mỗi PC một IP)
deploy/node/build.sh             # build copilot/node + copilot/maf-runner (2 CPU, nice) — vài phút
docker compose up -d             # http://127.0.0.1:8088/chat/ · /admin-dashboard/
```

Đăng nhập: `COPILOT_ADMIN_EMAIL` / `COPILOT_ADMIN_PASSWORD` trong `deploy/node/.env`.
Ngoài LAN: đặt `COPILOT_WG_HUB_ENDPOINT=<public-ip>:51830` (frp) trong `deploy/node/.env`.

Hằng ngày: sửa mã → `deploy/node/build.sh` → `docker compose up -d`. Xem log: `docker compose logs -f`. Dừng: `docker compose down`.

## 3. Bí mật

| File | Ai tạo | Chứa |
|---|---|---|
| `infra/.env` | `infra/up.sh` | mật khẩu Postgres |
| `node/.env` | `node/init.sh` | mật khẩu DB, pepper, khoá SecretBox, token runner, admin |

Cả hai đều gitignored, chmod 600. Mẫu biến: `node/.env.example`. Không commit, không dán vào chat/issue.

## 4. Chạy một mình trên laptop (không máy infra)

```bash
deploy/local/init.sh                          # một lần: deploy/local/.env (secret ngẫu nhiên + admin)
deploy/node/build.sh                          # nếu chưa có ảnh copilot/node + copilot/maf-runner
docker compose -f compose.local.yaml up -d    # lần đầu build Postgres + AGE vài phút → http://127.0.0.1:8090/chat/
```
Model: thêm key BYOK trong Admin Dashboard → Providers, hoặc chạy Ollama CPU
(`docker compose -f compose.local.yaml --profile llm up -d` rồi `docker compose -f compose.local.yaml exec ollama ollama pull qwen3:1.7b`).
Đọc file: `--profile files`. Dừng: `docker compose -f compose.local.yaml down` (thêm `-v` để xoá dữ liệu).

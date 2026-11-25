# 60/01 — Vận hành local: docker compose + public subdomain

Quyết định: C-24 ([sổ quyết định](../00-tong-quan/03-quyet-dinh.md)). Mẫu lấy từ t-platform (`deploy/compose`, `deploy/docker/net`, `deploy/k8s/mlp-routes.yaml`).

## 1. Sơ đồ

```
 Internet ──TLS──► Traefik (k8s, node hub) ──overlay 10.88/16──► wireguard spoke 10.88.255.2 ┐ (chung netns)
   copilot.<d> · admin.copilot.<d> · api.copilot.<d>                                        edge nginx :8088
                                                                                              │ theo Host
 Máy local: http://copilot.localhost:8088 (và admin./api.) ──────────────────────────────────►┘
                                                                                              ▼
                                         postgres (pgvector) ◄── migrate (copilot db apply) ── server :8080 (AOT)
```

| Service | Image | Ghi chú |
|---|---|---|
| `postgres` | `pgvector/pgvector:pg17` | volume `pg`, 1 CPU |
| `migrate` | `copilot/server` (entrypoint CLI `/app/copilot`) | chạy một lần, idempotent; server chỉ lên khi xong |
| `server` | `copilot/server` (`deploy/docker/server.Dockerfile`, runtime-deps chiseled, user `app`) | `Urls=http://0.0.0.0:8080`, không publish port |
| `edge` | `nginx:1.29-alpine` + `deploy/docker/edge.conf.template` | 3 host, `proxy_buffering off` cho stream |
| `wireguard` (chỉ khi tunnel) | `copilot/net` (script `copilot-net`, chép từ `mlp-net`) | spoke, `NET_ADMIN`, khoá riêng trong volume `wg-state` |

## 2. Chạy local

```bash
cp deploy/compose/.env.example deploy/compose/.env     # điền COPILOT_DB_PASSWORD, COPILOT_TOKEN_PEPPER (openssl rand -hex 32)
COMPOSE_BAKE=false COMPOSE_PARALLEL_LIMIT=1 docker compose -f deploy/compose/compose.yaml build server
docker compose -f deploy/compose/compose.yaml up -d
# tạo admin + API key (mật khẩu qua env, không vào lịch sử shell)
docker compose -f deploy/compose/compose.yaml run --rm -e COPILOT_ADMIN_PASSWORD --entrypoint /app/copilot migrate \
  admin bootstrap --email admin@example.com --name Admin --workspace demo
```
Mở `http://copilot.localhost:8088` (Chatbox), `http://admin.copilot.localhost:8088` (DevTools), `http://api.copilot.localhost:8088` (API). Trình duyệt tự phân giải `*.localhost` về 127.0.0.1; `curl` cần `-H 'Host: …'` hoặc `--resolve`.

LLM mặc định là Ollama trên máy host (`host.docker.internal:11434`). Dừng: `docker compose -f deploy/compose/compose.yaml stop`.

## 3. Public subdomain (overlay như t-platform)

1. Build image net và lấy public key của spoke:
   `docker compose -f deploy/compose/compose.yaml -f deploy/compose/compose.tunnel.yaml run --rm wireguard keygen`
   (chạy với `COPILOT_WG_HUB_PUB`/`COPILOT_WG_ENDPOINT` đã điền trong `.env`).
2. Trên hub (t-platform `deploy/k8s/mlp-net-hub.yaml`): thêm `"<copilot pub> 10.88.255.2"` vào `STATIC_PEERS` (phân cách `;`), apply lại.
3. DNS: `copilot.<d>`, `admin.copilot.<d>`, `api.copilot.<d>` trỏ về IP ingress của cluster (hoặc wildcard `*.copilot.<d>`).
4. `deploy/k8s/apply-routes.sh copilot.<d>` — Service + EndpointSlice về `10.88.255.2:8088`, Certificate (cert-manager, DNS-01) cho 3 host, Ingress Traefik.
5. `.env`: `COPILOT_DOMAIN=copilot.<d>`, rồi
   `docker compose -f deploy/compose/compose.yaml -f deploy/compose/compose.tunnel.yaml up -d`.
   Port local 8088 vẫn dùng được (publish trên `wireguard`).
6. Kiểm: `docker compose … exec wireguard copilot-net check` (ping hub 10.88.0.1), rồi `curl https://copilot.<d>/health/live`.

Wildcard `*.mlp.<d>` của t-platform **không** phủ `admin.copilot.<d>` (hai cấp) → Copilot có Certificate riêng.

## 4. Bảo mật khi public

- UI gọi API **trên chính host của nó** (`copilot.<d>/copilot.v1.*`, `admin.copilot.<d>/copilot.v1.*`): cookie phiên `SameSite=Strict` và server bỏ qua cookie khi `Origin` khác `Host`. `api.<d>` dành cho client dùng API key (CLI, SDK, agent khác).
- `Proxy__TrustForwardedHeaders=true` → server tin `X-Forwarded-Proto` từ edge, cookie có `Secure` sau TLS. Chỉ bật khi server **không** nhận kết nối trực tiếp từ ngoài (trong compose server không publish port).
- Chưa có: giới hạn tần suất theo IP ở edge, tách quyền admin theo host (DevTools hiện cùng server với Chatbox — tách khi 1.8 có SPA riêng).

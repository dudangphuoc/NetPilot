# 60/02 — Prod trên k3s `cenos` (C-35)

Dev hằng ngày vẫn chạy **infra + node** ([60/01](01-infra-va-node.md)). Prod chạy trên cụm k3s `cenos`, namespace
`copilot`, được triển khai **chỉ qua CI/CD**: không build hay `kubectl apply` bằng tay.

```
 git push main ─► GitHub Actions (runner ARC netpilot-cenos, trên cenos)
                   gate → kịch bản → ảnh ghcr.io/dudangphuoc/netpilot/{node,maf-runner,sandbox,postgres}:<sha>
                   → sửa tag trong gitops-org/apps/copilot/values.yaml ─► ArgoCD (app copilot) đồng bộ

 Internet ─TLS─► Traefik ─► svc copilot ─► pod copilot ┬ server (AOT, migrations) ──► svc db ─► StatefulSet db (pgvector + AGE)
 copilot.hexbox.vn · admin. · api.                      ├ maf-runner (127.0.0.1:8091)    └─► svc sandbox (không ra ngoài)
                                                         └ wg0 10.90.0.100 ─► hub 192.168.1.85:51830 ─► Ollama 172.31.90.20 (GPU ở nhà)
```

## 1. Ở đâu

| Thứ | Nơi |
|---|---|
| Workflow | `.github/workflows/ci.yml` → script `deploy/ci/{gates,scenarios,images,release}.sh` (chạy được cả ở máy dev) |
| Manifest prod | repo `dudangphuoc/gitops-org`, `apps/copilot` (Helm chart) + `copilot.yaml` (Application ArgoCD) |
| Runner | ARC scale set `netpilot-cenos` (`deploy/k3s/runner-values.yaml`, cài bằng `deploy/k3s/runner.sh`) |
| Secret | Trên cenos: `copilot/copilot-env` (db-password, token-pepper, secret-keys, plugin-token, admin-password), `copilot/copilot-wg` (key WireGuard), `arc-systems/netpilot-runner-secret`. Repo NetPilot: secret Actions `CI_TOKEN`. Không secret nào nằm trong git. |
| Sao lưu DB | `/root/backups/copilot-*.dump` trên cenos (bản chuyển DB) |

## 2. Thiết lập một lần

1. **Secret prod + peer WireGuard:** `deploy/k3s/bootstrap.sh` (ngoài LAN thêm
   `INFRA_SSH=admin@45.119.212.162 INFRA_SSH_OPTS="-p 2224 -o HostKeyAlias=192.168.1.85"`). Sinh secret ngay trên cenos,
   không in ra; đăng ký peer `10.90.0.100` với hub.
2. **Token GitHub** (người dùng tự tạo, fine-grained PAT, chủ `dudangphuoc`):
   - Repo NetPilot: *Administration: read & write* (ARC đăng ký runner).
   - Repo agentic-assistant: *Contents: read* (prompt cho kịch bản).
   - Repo gitops-org: *Contents: read & write* (CD ghi tag).

   Một token cho cả ba được. Đặt vào hai chỗ (tự gõ, không dán vào chat):
   ```bash
   ssh cenos 'read -rs T && kubectl -n arc-systems create secret generic netpilot-runner-secret --from-literal=github_token="$T"'
   ```
   ```bash
   gh secret set CI_TOKEN -R dudangphuoc/NetPilot
   ```
3. **Runner:** `deploy/k3s/runner.sh`.
4. **ArgoCD:** đẩy `apps/copilot` + `copilot.yaml` lên gitops-org (root app `gitops-root-app` tự tạo Application `copilot`).

## 3. Chuyển DB từ bản k3s cũ (một lần)

1. `apps/copilot/values.yaml`: `serverReplicas: 0`, đẩy lên → ArgoCD tạo `db`, `sandbox`, tắt server cũ.
2. `deploy/k3s/move-db.sh --yes` → dump `postgres-0` (pgvector) vào `/root/backups`, restore vào `db-0`, so số user/run.
3. `serverReplicas: 1` → server mới chạy migrations còn thiếu (gồm AGE) rồi lên.
4. Kiểm xong: `kubectl -n copilot delete statefulset postgres service postgres` (PVC `data-postgres-0` giữ thêm vài ngày rồi xoá).

## 4. Vận hành

| Việc | Cách |
|---|---|
| Triển khai | Merge vào `main`. Xem tiến độ: tab Actions của NetPilot, rồi ArgoCD app `copilot`. |
| Quay lại bản trước | Revert commit `🚀 deploy(copilot)` trong gitops-org (ArgoCD đồng bộ lại tag cũ). |
| Log | `ssh cenos kubectl -n copilot logs deploy/copilot -c server -f` |
| DB từ máy dev | `deploy/k3s/tunnel.sh` + `export PGPASSWORD="$(deploy/k3s/tunnel.sh --password)"` → 127.0.0.1:55432 |
| Kiểm WireGuard | `ssh cenos kubectl -n copilot exec deploy/copilot -c server -- cat /tmp/wg-status` (thời điểm bắt tay gần nhất) |

**Phụ thuộc máy ở nhà:** chat mặc định (`qwen3:8b`), embedding (`bge-m3`) và vision đi qua WireGuard về Ollama GPU ở
`192.168.1.85`. Máy đó tắt → chat với model BYOK vẫn chạy; tri thức (RAG) và đọc ảnh lỗi cho tới khi máy lên lại.

## 5. Bảo mật
- Pod chỉ tới được hub (`10.90.0.1`) và Ollama (`172.31.90.20`) qua overlay, không tới Postgres dev.
- `sandbox` bị NetworkPolicy chặn mọi kết nối ra; chỉ pod server vào được cổng 8090.
- Cookie phiên `SameSite=Strict`, server bỏ cookie khi `Origin` khác `Host`; `api.<d>` dành cho API key.
  `Proxy__TrustForwardedHeaders=true` vì chỉ Traefik nói chuyện với server. Đăng ký tự do tắt (`Identity__AllowSignup=false`).
- Runner chỉ phục vụ repo private NetPilot; build trong dind giới hạn 2 CPU vì cùng máy với prod.

# 60/02 — Prod trên k3s `cenos` (C-35)

Dev hằng ngày vẫn chạy **infra + node** ([60/01](01-infra-va-node.md)). Prod chạy trên cụm k3s `cenos`, namespace
`copilot`, được triển khai **chỉ qua CI/CD**: không build hay `kubectl apply` bằng tay.

```
 git push main ─► GitHub Actions (runner netpilot-infra: i7 ở máy infra, ≤ 5 phút)
                   web + AOT ‖ build + CodeGate + kịch bản → ảnh ghcr.io/dudangphuoc/netpilot/{node,maf-runner,connector,sandbox,postgres}:<sha>
                   → sửa tag trong gitops-org/apps/copilot/values.yaml ─► ArgoCD (app copilot) đồng bộ

 Internet ─TLS─► Traefik ─► svc copilot ─► pod copilot ┬ server (AOT, migrations) ──► svc db ─► StatefulSet db (pgvector + AGE)
 hexbox.vn (landing) · copilot.hexbox.vn · admin. · api. ├ maf-runner (127.0.0.1:8091)    └─► svc sandbox (không ra ngoài)
                                                         └ wg0 10.90.0.100 ─► frp 45.119.212.162:51830 ─► hub ─► Ollama 172.31.90.20 (GPU ở nhà)
```

## 1. Ở đâu

| Thứ | Nơi |
|---|---|
| Workflow | `.github/workflows/ci.yml` → `deploy/ci/pipeline.sh` (toolbox `deploy/ci/Dockerfile`) + `release.sh` |
| Manifest prod | repo `dudangphuoc/gitops-org`, `apps/copilot` (Helm chart) + `copilot.yaml` (Application ArgoCD) |
| Runner | `infra-i7` (label `netpilot-infra`) trên máy infra: `deploy/infra/runner/` (runner + dind riêng, volume cache), cài bằng `deploy/infra/runner.sh` |
| Secret | Trên cenos: `copilot/copilot-env` (db-password, token-pepper, secret-keys, plugin-token, admin-password, mail-smtp-password — mật khẩu `no-reply@hexbox.vn`, C-46; khi bật connector thêm github-client-id, github-client-secret), `copilot/copilot-wg` (key WireGuard). Repo NetPilot: secret Actions `CI_TOKEN`. Không secret nào nằm trong git. |
| Sao lưu DB | `/root/backups/copilot-*.dump` trên cenos (bản chuyển DB) |

## 2. Thiết lập một lần

1. **Secret prod + peer WireGuard:** `deploy/k3s/bootstrap.sh` (ngoài LAN thêm
   `INFRA_SSH=admin@45.119.212.162 INFRA_SSH_OPTS="-p 2224 -o HostKeyAlias=192.168.1.85"`). Sinh secret ngay trên cenos,
   không in ra; đăng ký peer `10.90.0.100` với hub.
2. **Token GitHub** (người dùng tự tạo, fine-grained PAT, chủ `dudangphuoc`):
   - Repo agentic-assistant: *Contents: read* (prompt cho kịch bản).
   - Repo gitops-org: *Contents: read & write* (CD ghi tag).

   Đặt làm secret Actions (tự gõ, không dán vào chat):
   ```bash
   gh secret set CI_TOKEN -R dudangphuoc/NetPilot
   ```
3. **Runner:** `deploy/infra/runner.sh` (lấy token đăng ký 1 giờ bằng `gh` của máy dev; ngoài LAN thêm `INFRA_SSH`/`INFRA_SSH_OPTS` như bước 1).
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
- Runner chỉ phục vụ repo private NetPilot; job chạy trong dind riêng (12 CPU, 24 GB), không thấy container khác của máy infra.

## 6. Bật connector GitHub Copilot (C-36)

Mặc định tắt (`connector.enabled: false`): thẻ "GitHub Copilot" trong Chatbox báo máy chủ chưa bật.

1. **GitHub App** (người dùng tự tạo trên github.com → Settings → Developer settings → GitHub Apps → New):
   bật **Device flow**; không cần callback/webhook; quyền repository/organization để trống (Copilot SDK chỉ cần
   token người dùng). Ghi **Client ID**; tạo **client secret** (cần để làm mới token hết hạn sau 8 giờ).
2. **Secret trên cenos** (tự gõ, không dán vào chat):
   ```bash
   ssh -t cenos 'read -rp "Client ID: " id; read -rsp "Client secret: " sec; echo; kubectl -n copilot patch secret copilot-env -p "{\"stringData\":{\"github-client-id\":\"$id\",\"github-client-secret\":\"$sec\"}}"'
   ```
3. **Bật** trong gitops-org: `apps/copilot/values.yaml` → `connector.enabled: true`, đẩy lên. ArgoCD thêm container
   `connector` (127.0.0.1:8092) vào pod `copilot` và biến `Connectors__*` cho server.
4. **Kiểm:** Chatbox → Tài khoản → Key của tôi → "Kết nối GitHub Copilot" → nhập mã ở github.com/login/device →
   chọn model `gpt-5-mini` ở chip model → chat. Log: `kubectl -n copilot logs deploy/copilot -c connector`.

Ảnh `connector` nặng ~400 MB (runtime Copilot) nhưng lớp native chỉ đổi khi nâng `Microsoft.Copilot.SDK`.

## 5. Landing ở `hexbox.vn` (C-47)

Server đã hỗ trợ; bật bằng gitops (`apps/copilot`):

1. Ingress `copilot`: thêm host `hexbox.vn` (cùng service, mọi path) và đưa `hexbox.vn` vào `tls.hosts` của chứng chỉ
   (cert-manager DNS-01 như `copilot.hexbox.vn`). DNS `hexbox.vn` đã trỏ Cloudflare → cenos (đang trả 404 vì chưa có Ingress).
2. Env server: `Web__LandingHost=hexbox.vn`.

Sau đó: `copilot.hexbox.vn/` và `/guide` → `https://hexbox.vn/...`; `<slug>.copilot.hexbox.vn/` → `/chat/` của workspace đó;
`hexbox.vn/chat/...`, `/admin-dashboard/...` → `https://copilot.hexbox.vn/...`. API công khai (trạng thái) vẫn gọi được trên
`hexbox.vn`. Kiểm: `curl -sI https://copilot.hexbox.vn/ | grep -i location` → `https://hexbox.vn/`.

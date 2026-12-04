# 60/02 — Prod trên k3s `prod` (C-35)

Dev hằng ngày vẫn chạy **infra + node** ([60/01](01-infra-va-node.md)). Prod chạy trên cụm k3s `prod`, namespace
`copilot`, được triển khai **chỉ qua CI/CD**: không build hay `kubectl apply` bằng tay.

```
 git push main ─► GitHub Actions (runner netpilot-infra: i7 ở máy infra, ≤ 5 phút)
                   web + AOT ‖ build + CodeGate + kịch bản → ảnh ghcr.io/dudangphuoc/netpilot/{node,maf-runner,connector,sandbox,postgres}:<sha>
                   → sửa tag trong gitops-org/apps/copilot/values.yaml ─► ArgoCD (app copilot) đồng bộ

 Internet ─TLS─► Traefik ─► svc copilot ─► pod copilot ┬ server (AOT, migrations) ──► svc db ─► StatefulSet db (pgvector + AGE)
 example.com (landing) · copilot.example.com · admin. · api. ├ maf-runner (127.0.0.1:8091)    └─► svc sandbox (không ra ngoài)
                                                         └ wg0 10.90.0.100 ─► frp <public-ip>:51830 ─► hub ─► Ollama 172.31.90.20 (GPU ở nhà)
```

## 1. Ở đâu

| Thứ | Nơi |
|---|---|
| Workflow | `.github/workflows/ci.yml` → job `gates`, `web` (song song) → `images` (cần `gates` + `web`) → `deploy` (cần `images`); `scenarios` chỉ chạy ở pull request hoặc khi dispatch bật `scenarios`, không chặn deploy, mỗi job một script `deploy/ci/<job>.sh` (chung `common.sh`, toolbox `deploy/ci/Dockerfile`), `deploy` gọi `release.sh` |
| Manifest prod | repo `dudangphuoc/gitops-org`, `apps/copilot` (Helm chart) + `copilot.yaml` (Application ArgoCD) |
| Runner | `infra-i7` (label `netpilot-infra`) trên máy infra: `deploy/infra/runner/` (runner + dind riêng, volume cache), cài bằng `deploy/infra/runner.sh` |
| Secret | Trên prod: `copilot/copilot-env` (db-password, token-pepper, secret-keys, plugin-token, admin-password, mail-smtp-password — mật khẩu `no-reply@example.com`, C-46; khi bật connector thêm github-client-id, github-client-secret), `copilot/copilot-wg` (key WireGuard). Repo NetPilot: secret Actions `CI_TOKEN`. Không secret nào nằm trong git. |
| Sao lưu DB | `/root/backups/copilot-*.dump` trên prod (bản chuyển DB) |

## 2. Thiết lập một lần

1. **Secret prod + peer WireGuard:** `deploy/k3s/bootstrap.sh` (ngoài LAN thêm
   `INFRA_SSH=admin@<public-ip> INFRA_SSH_OPTS="-p 2224 -o HostKeyAlias=<infra-host>"`). Sinh secret ngay trên prod,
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
| Log | `ssh prod kubectl -n copilot logs deploy/copilot -c server -f` |
| DB từ máy dev | `deploy/k3s/tunnel.sh` + `export PGPASSWORD="$(deploy/k3s/tunnel.sh --password)"` → 127.0.0.1:55432 |
| Kiểm WireGuard | `ssh prod kubectl -n copilot exec deploy/copilot -c server -- cat /tmp/wg-status` (thời điểm bắt tay gần nhất) |

**Phụ thuộc máy ở nhà:** chat mặc định (`qwen3:8b`), embedding (`bge-m3`) và vision đi qua WireGuard về Ollama GPU ở
`<infra-host>`. Máy đó tắt → chat với model BYOK vẫn chạy; tri thức (RAG) và đọc ảnh lỗi cho tới khi máy lên lại.

## 5. Bảo mật
- Pod chỉ tới được hub (`10.90.0.1`) và Ollama (`172.31.90.20`) qua overlay, không tới Postgres dev.
- `sandbox` bị NetworkPolicy chặn mọi kết nối ra; chỉ pod server vào được cổng 8090.
- Cookie phiên `SameSite=Strict`, server bỏ cookie khi `Origin` khác `Host`; `api.<d>` dành cho API key.
  `Proxy__TrustForwardedHeaders=true` vì chỉ Traefik nói chuyện với server. `Proxy__KnownNetworks` (CIDR, cách nhau dấu phẩy) giới hạn nguồn được tin `X-Forwarded-*`; để trống là tin mọi nguồn — chỉ an toàn khi server không lộ ra ngoài trừ qua proxy. Đăng ký tự do tắt (`Identity__AllowSignup=false`).
- Runner chỉ phục vụ repo private NetPilot; job chạy trong dind riêng (12 CPU, 24 GB), không thấy container khác của máy infra.

## 6. Bật connector GitHub Copilot (C-36)

Mặc định tắt (`connector.enabled: false`): thẻ "GitHub Copilot" trong Chatbox báo máy chủ chưa bật.

1. **GitHub App** (người dùng tự tạo trên github.com → Settings → Developer settings → GitHub Apps → New):
   bật **Device flow**; không cần callback/webhook; quyền repository/organization để trống (Copilot SDK chỉ cần
   token người dùng). Ghi **Client ID**; tạo **client secret** (cần để làm mới token hết hạn sau 8 giờ).
2. **Secret trên prod** (tự gõ, không dán vào chat):
   ```bash
   ssh -t prod 'read -rp "Client ID: " id; read -rsp "Client secret: " sec; echo; kubectl -n copilot patch secret copilot-env -p "{\"stringData\":{\"github-client-id\":\"$id\",\"github-client-secret\":\"$sec\"}}"'
   ```
3. **Bật** trong gitops-org: `apps/copilot/values.yaml` → `connector.enabled: true`, đẩy lên. ArgoCD thêm container
   `connector` (127.0.0.1:8092) vào pod `copilot` và biến `Connectors__*` cho server.
4. **Kiểm:** Chatbox → Tài khoản → Key của tôi → "Kết nối GitHub Copilot" → nhập mã ở github.com/login/device →
   chọn model `gpt-5-mini` ở chip model → chat. Log: `kubectl -n copilot logs deploy/copilot -c connector`.

Ảnh `connector` nặng ~400 MB (runtime Copilot) nhưng lớp native chỉ đổi khi nâng `Microsoft.Copilot.SDK`.

## 7. Nối GitHub cho quản lý task (C-60, C-63)

Khác App của connector Copilot ở §6: phần này đọc PR, nhận webhook, đăng review và merge. **Mọi cấu hình nằm trên web**
(không env, không gitops), theo từng project: `https://copilot.<domain>/projects/p/<project>/settings/integrations`, chỉ
`owner`/`admin` của project. Bí mật lưu bằng `SecretBox`, chỉ ghi, API không trả lại. Không còn GitHub App cấp máy chủ ở Admin
Dashboard. Server chỉ còn cấu hình mặc định `TasksGitHub:ApiUrl` (`https://api.github.com/`), `BaseUrl` (`https://github.com/`),
`PollMinutes` (2, chỉ cho workspace chưa gắn kết nối; kết nối toàn cục có `poll_minutes` 1–60 riêng, webhook secret tuỳ chọn) — GitHub chạy hoàn toàn bằng polling (ETag), webhook chỉ để cập nhật tức thì. Env `TasksGitHub__AppId/ClientId` cũ: bỏ khỏi gitops và `.env`.

Mỗi project chọn một trong hai chế độ ở mục **Jira và GitHub** của Settings project; chưa chọn = App.

**Chế độ token** (không cần GitHub App, không device flow):
1. Trên GitHub tạo personal access token: fine-grained `github_pat_…` (khuyên dùng; chủ sở hữu là tổ chức, chỉ chọn repo cần
   gắn; quyền Pull requests đọc/ghi, Contents đọc/ghi, Checks chỉ đọc, Metadata chỉ đọc) hoặc classic `ghp_…` có scope `repo`.
2. Settings project → Jira và GitHub: chọn **Personal access token**, dán token và một webhook secret ngẫu nhiên ≥ 16 ký tự,
   **Lưu** (server gọi `GET /user`, ghi chủ token), rồi **Thử kết nối** (`GET /user` + quyền ghi của từng repo đã gắn).
3. Cùng trang: gắn từng `owner/repo` (token phải đọc được repo, sai thì `TASKS_GITHUB_TOKEN_CANNOT_READ_REPO`).
4. Ở mỗi repo trên GitHub: Settings → Webhooks → Add, URL `https://copilot.<domain>/hooks/github?workspace=<id workspace ẩn của project>`
   (hướng dẫn webhook trên trang hiện sẵn URL để chép), content type `application/json`, cùng webhook secret; sự kiện Pull
   requests, Pull request reviews, Check suites. Webhook này chỉ vào đúng project đó.
5. Merge và review đăng lên GitHub chạy dưới tài khoản chủ token (`merged_by` = chủ token); dòng thời gian ghi người bấm.

**Chế độ GitHub App** (merge nhân danh từng người qua device flow; mỗi project một App):
1. **Tạo App** (github.com → Settings → Developer settings → GitHub Apps → New, của tổ chức hoặc cá nhân):
   - Webhook: Active, URL `https://copilot.<domain>/api/webhooks/github/app/{workspaceId}` (`workspaceId` = workspace ẩn của
     project; trang Settings hiện sẵn đường dẫn `webhook_path`), secret ngẫu nhiên ≥ 16 ký tự.
   - Quyền repository: Pull requests đọc/ghi, Contents đọc/ghi, Checks chỉ đọc, Metadata chỉ đọc.
   - Sự kiện: Pull request, Pull request review, Check suite. Bật **Enable Device Flow**.
   - Ghi **App ID**, **Client ID**; sinh **private key (.pem)**; tạo **client secret** (làm mới token người dùng).
2. Settings project → Jira và GitHub → **GitHub App**: nhập App ID, Client ID, chọn file `.pem`, webhook secret, client secret,
   **Lưu**. Lần sau để trống ô bí mật là giữ giá trị cũ. Webhook chỉ nhận chữ ký bằng webhook secret của App project đó.
3. **Install App** vào tổ chức, chọn repo được phép. Ở cùng trang: chọn chế độ **GitHub App**, nối GitHub (device flow theo
   project), chọn installation, gắn từng `owner/repo`. **Thử kết nối** tạo JWT và gọi `GET /app`.

Route App toàn máy `POST /hooks/github` đã bỏ: App cũ còn trỏ về đó phải đổi URL webhook sang đường dẫn của project.

**Kiểm** (cả hai chế độ): mở một PR ở repo đã gắn → trang PR của project (`/projects/p/<project>/prs`) hiện PR trong vài giây
(webhook) hoặc ≤ 5 phút (đồng bộ định kỳ).
Log: `kubectl -n copilot logs deploy/copilot -c copilot | grep -i github`.

## 5. Landing ở `example.com` (C-47)

Server đã hỗ trợ; bật bằng gitops (`apps/copilot`):

1. Ingress `copilot`: thêm host `example.com` (cùng service, mọi path) và đưa `example.com` vào `tls.hosts` của chứng chỉ
   (cert-manager DNS-01 như `copilot.example.com`). DNS `example.com` đã trỏ Cloudflare → prod (đang trả 404 vì chưa có Ingress).
2. Env server: `Web__LandingHost=example.com`.

Sau đó: `copilot.example.com/` và `/guide` → `https://example.com/...`; `<slug>.copilot.example.com/` → `/chat/` của workspace đó;
`example.com/chat/...`, `/admin-dashboard/...` → `https://copilot.example.com/...`. API công khai (trạng thái) vẫn gọi được trên
`example.com`. Kiểm: `curl -sI https://copilot.example.com/ | grep -i location` → `https://example.com/`.

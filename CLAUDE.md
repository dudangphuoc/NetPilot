# Copilot — Agent Harness (.NET Native AOT)

Đọc trước: `cookbook/README.md` → `cookbook/00-tong-quan/01-toan-canh.md` → `cookbook/00-tong-quan/03-quyet-dinh.md`.
Thêm tính năng: `cookbook/00-tong-quan/04-them-tinh-nang.md` (proto → SQL → handler → gRPC → React, lỗi gate hay gặp).
Chat chạy chuyên gia động `auto` + plugin (C-28): `cookbook/20-kien-truc/08-chuyen-gia-va-plugin.md`.
Trạng thái hiện tại: `cookbook/50-lo-trinh/02-p0-nen-tang.md`.

## Luật
- AOT 100%: mọi cảnh báo IL là lỗi; không reflection, không EF Core, không MVC (C-01, C-02).
- Dùng kiểu MEAI/MAF khi có; chỉ tự viết phần hệ sinh thái thiếu hoặc không AOT (C-05).
- Mọi kênh của ta là proto (C-10). SQL trong file `.sql` với header `-- copilot:query`.
- Module = project `src/Modules/Copilot.Modules.<Name>` + `[assembly: HarnessModule]` + dòng trong `modules.json`.
- Quyết định mới → thêm dòng vào sổ quyết định và sửa tài liệu liên quan cùng lần.
- Mã tiếng Anh, tài liệu tiếng Việt. Mã không có comment (C-52; gác: CodeGate CPCODE001, `strip-comments.mjs --assert`); kiến thức ghi vào `cookbook/`.
- Repo tham chiếu (`../t-platform`, `../agentic-assistant`, `../tetheron`, `../aegis-kernel`) chỉ đọc.

## Lệnh (máy dev: giữ CPU thấp)
```bash
nice -n 19 dotnet build Copilot.slnx -m:1
nice -n 19 dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .
(cd proto && buf lint)
(cd web && node scripts/i18n-check.mjs)   # mọi t("…") có bản EN; chuỗi UI mới viết tiếng Việt trong t()
(cd web && node scripts/strip-comments.mjs --assert)   # TS/TSX không có comment (C# do CodeGate CPCODE001)
nice -n 19 dotnet publish src/Hosts/Copilot.Server -c Release -r osx-arm64 -m:1 -o artifacts/publish/server
```

## Chạy thử hello-harness
Cần Ollama có model trong `src/Hosts/Copilot.Server/appsettings.json` (`Providers:Default`). Publish như trên rồi:
```bash
cd artifacts/publish/server && ./copilot-server   # http://127.0.0.1:5199
```
Không bao giờ publish host với `-p:TreatWarningsAsErrors=false` (chỉ dùng trong `tools/prototypes`).

## Kịch bản nghiệm thu
```bash
nice -n 19 dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll ../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts
```
Phải đạt toàn bộ trước khi sang bước kế. Tiến độ P1: `cookbook/50-lo-trinh/03-p1-nhat-ky.md`.

## Chạy một mình trên laptop (FIX-10)
```bash
deploy/local/init.sh && docker compose -f compose.local.yaml up -d   # Postgres AGE + node, http://127.0.0.1:8090
```

## Hạ tầng (C-27): infra Docker trên một máy có GPU, node chạy ở PC bất kỳ qua WireGuard
Infra (`deploy/infra`, project `copilot-infra`): `wg-hub` 10.90.0.1 (UDP 51830), Postgres pgvector 172.31.90.10,
Ollama GPU 172.31.90.20 (`qwen3:8b`, `bge-m3`, `qwen2.5vl:7b`), sandbox file 172.31.91.30 (mạng internal, C-28);
Postgres là ảnh `copilot/postgres:age` (pgvector + Apache AGE, graph `kgraph`, C-31). Địa chỉ, SSH và key của môi trường
thật nằm trong `deploy/ops.env` (gitignored, mẫu `deploy/ops.env.example`) và `CLAUDE.local.md`. Không động vào container dự án khác.
```bash
deploy/infra/up.sh                    # dựng/cập nhật infra, pull model
deploy/node/init.sh 10.90.0.10        # một lần mỗi PC: deploy/node/.env + key node → hub (mỗi PC một IP overlay)
deploy/node/build.sh                  # build copilot/node trên PC này (2 CPU, nice)
docker compose up -d                  # compose.yaml ở gốc → http://127.0.0.1:8088 (chat/, admin-dashboard/)
docker compose logs -f                # theo dõi; docker compose down để dừng
deploy/reset.sh --yes [--keep-models]  # XOÁ DB + key, dựng lại từ đầu (hỏi người dùng trước khi chạy)
```
Node gồm 2 container: `copilot-node` (AOT) + `copilot-maf-runner` (JIT, agent MAF từ `samples/`/plugin `[CopilotAgent]`, C-30; chung mạng với node).
Admin seed từ `deploy/node/.env` (`COPILOT_ADMIN_EMAIL` / `_PASSWORD`). Postgres/Ollama chỉ vào được qua overlay (từ trong container node). Docker trên máy dev **chỉ** dùng cho node và build node;
kiểm xong thì dọn container/image mình tạo. Bản đồ: `deploy/README.md`; chi tiết: `cookbook/60-van-hanh/01-infra-va-node.md`.
Prod (C-35): cụm k3s, chỉ triển khai qua CI (`.github/workflows/ci.yml` → GHCR → gitops-org → ArgoCD); runbook `cookbook/60-van-hanh/02-k3s-prod.md`. Việc cần sửa: `cookbook/50-lo-trinh/05-can-sua.md`.
Gốc repo chỉ giữ cấu hình build; báo cáo/ghi chú đặt trong `cookbook/`, file tạm đặt ngoài repo.

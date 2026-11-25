# Copilot — Agent Harness (.NET Native AOT)

Đọc trước: `cookbook/README.md` → `cookbook/00-tong-quan/01-toan-canh.md` → `cookbook/00-tong-quan/03-quyet-dinh.md`.
Trạng thái hiện tại: `cookbook/50-lo-trinh/02-p0-nen-tang.md`.

## Luật
- AOT 100%: mọi cảnh báo IL là lỗi; không reflection, không EF Core, không MVC (C-01, C-02).
- Dùng kiểu MEAI/MAF khi có; chỉ tự viết phần hệ sinh thái thiếu hoặc không AOT (C-05).
- Mọi kênh của ta là proto (C-10). SQL trong file `.sql` với header `-- copilot:query`.
- Module = project `src/Modules/Copilot.Modules.<Name>` + `[assembly: HarnessModule]` + dòng trong `modules.json`.
- Quyết định mới → thêm dòng vào sổ quyết định và sửa tài liệu liên quan cùng lần.
- Mã tiếng Anh, tài liệu tiếng Việt.
- Repo tham chiếu (`../t-platform`, `../agentic-assistant`, `../tetheron`, `../aegis-kernel`) chỉ đọc.

## Lệnh (máy dev: giữ CPU thấp)
```bash
nice -n 19 dotnet build Copilot.slnx -m:1
nice -n 19 dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .
(cd proto && buf lint)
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

## Database dev
```bash
docker compose -f deploy/dev/docker-compose.yml up -d          # Postgres 17 + pgvector, 127.0.0.1:55432
export COPILOT_DB="Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=copilot"
nice -n 19 dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll db apply
COPILOT_TOKEN_PEPPER=<giống Security:TokenPepper> nice -n 19 dotnet tools/Copilot.Cli/bin/Debug/net11.0/copilot.dll admin bootstrap --email … --name … --workspace demo
```
Kịch bản có DB: thêm `--pg "Host=127.0.0.1;Port=55432;Username=copilot;Password=copilot-dev;Database=postgres"`; có server đang chạy: thêm `--server http://127.0.0.1:5199 --api-key cpk_…`. Xong việc thì `docker compose -f deploy/dev/docker-compose.yml stop`.

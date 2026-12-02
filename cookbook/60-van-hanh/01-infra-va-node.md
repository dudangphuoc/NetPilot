# 60/01 — Infra + node WireGuard (C-27, đường chạy chính)

Bản đồ thư mục `deploy/`: [deploy/README.md](../../deploy/README.md).

```
PC bất kỳ ──(WireGuard UDP 51830, qua frp <public-ip> nếu ở ngoài LAN)──▶ wg-hub 10.90.0.1
copilot/node 10.90.0.x                                                          │ NAT
                                                       172.31.90.10 Postgres ◀──┤
                                                       172.31.90.20 Ollama   ◀──┘
```

## Dựng infra (một lần, máy <infra-host>)
```bash
deploy/infra/up.sh      # copy compose + .env, build ảnh hub, compose up, pull qwen3:8b + bge-m3, in public key hub
```
Không động vào container của dự án khác trên máy đó. Docker Desktop qua SSH: script dùng `DOCKER_CONFIG` riêng và `DOCKER_BUILDKIT=0`.

## Ra ngoài LAN
frp trên <public-ip> đã chuyển **UDP 51830** về `<infra-host>:51830`. Node ngoài LAN: đặt
`COPILOT_WG_HUB_ENDPOINT=<public-ip>:51830` trong `deploy/node/.env` (hoặc export trước khi chạy `init.sh`).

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

## Store vector ngoài
Mặc định tri thức nằm trong Postgres của infra. Muốn đặt vector của workspace ở hạ tầng khác (C-54): Admin Dashboard → **Tri thức**
→ tab **Hạ tầng** → Thêm store, bấm Kiểm tra kết nối, rồi "Dùng cho workspace này" (dữ liệu được chuyển, không nhúng lại).
Quyền, gói chunk và các bước chuyển: [20/09](../20-kien-truc/09-tri-thuc.md#store-vector-c-54).

| Kind | Trường cần điền | Yêu cầu phía máy chủ |
|---|---|---|
| Qdrant | URL **gRPC** (cổng 6334, ví dụ `https://qdrant.example.com:6334`), API key, collection (mặc định `copilot_knowledge`) | Bật API key; node tự tạo collection |
| Postgres ngoài | Connection string, schema (mặc định `copilot_knowledge`) | pgvector ≥ 0.7 (`halfvec`), nên ≥ 0.8; user được tạo extension `vector` (hoặc đã tạo sẵn) và schema; không phải DB chính của node |

- TLS cho Postgres ngoài của workspace: node kết nối thẳng tới IP đã kiểm, nên `SslMode=VerifyFull` không dùng được; đặt `SslMode=Require` hoặc `VerifyCA`.
- Store của workspace không trỏ được tới địa chỉ nội bộ (loopback, mạng private, link-local, metadata, CGNAT `100.64.0.0/10`…; danh sách đủ ở
  [20/09](../20-kien-truc/09-tri-thuc.md#store-vector-c-54)). Overlay WireGuard nằm trong dải private nên cũng bị chặn. Máy dev hoặc
  store đặt trong mạng nội bộ thì đặt `Knowledge:AllowPrivateStoreHosts=true` (biến môi trường `Knowledge__AllowPrivateStoreHosts=true`) cho node.
  Store dùng chung do quản trị hệ thống khai báo không bị chặn.
- Sửa store: node khác có thể dùng cấu hình cũ tới 30 s.

## Connector tri thức
Connector đồng bộ tài liệu từ S3/MinIO, Git, trang web hoặc API đẩy vào tri thức (C-55). Tạo ở Admin Dashboard → **Tri thức** → tab **Connector**;
cách hoạt động, quyền và mã lỗi: [20/09](../20-kien-truc/09-tri-thuc.md#connector-nguồn-c-55).

| Khoá (`Knowledge:…`) | Mặc định | Ý nghĩa |
|---|---|---|
| `AllowPrivateConnectorHosts` | `false` | Cho connector `workspace`/`private` trỏ tới địa chỉ nội bộ (Development: `true`) |
| `ConnectorWorkers` | 2 | Số vòng chạy connector song song trên mỗi node |
| `ConnectorWorkspaceConcurrency` | 1 | Số connector của một workspace chạy cùng lúc (toàn cụm) |
| `ConnectorMinIntervalMinutes` | 5 | Khoảng cách tối thiểu giữa hai lần chạy theo cron |
| `ConnectorRunTimeoutMinutes` | 30 | Hạn một lần chạy; quá hạn thì lần chạy `failed`, không xoá gì |
| `ConnectorMaxDocuments` | 1000 | Trần tài liệu mới + đổi mỗi lần chạy (`max_documents` của connector không vượt được) |
| `ConnectorMaxListed` | 50000 | Số tài liệu tối đa liệt kê mỗi lần |
| `ConnectorMaxArchiveMb` | 100 | Tarball Git nén tối đa (MB) |
| `ConnectorMaxExpandedMb` | 1024 | Tổng giải nén tối đa (MB) |
| `ConnectorMaxArchiveEntries` | 20000 | Số entry tối đa trong tarball |
| `ConnectorMaxPages` | 500 | Số trang tối đa của connector web (`max_pages` lớn hơn bị kẹp về giá trị này) |

- Biến môi trường dùng `__`, ví dụ `Knowledge__AllowPrivateConnectorHosts=true`. Cờ này **tách** khỏi `Knowledge:AllowPrivateStoreHosts`:
  bật một cờ không mở cờ kia. Nguồn S3/Git nội bộ (MinIO, Gitea trong LAN hoặc overlay) cần bật cờ, hoặc để quản trị hệ thống tạo connector `instance`.
- Giá trị số không hợp lệ hoặc ≤ 0 thì dùng mặc định. Kích thước một file vẫn theo giới hạn của Files (25 MB).
- Lịch cron đọc múi giờ IANA của hệ điều hành (`/usr/share/zoneinfo`): ảnh node (`deploy/node/node.Dockerfile`) cài `tzdata`. Ảnh tự dựng
  không có `tzdata` thì lưu hay kiểm connector với múi giờ khác `UTC` bị từ chối `KNOWLEDGE_CONNECTOR_CRON` (`unknown time zone`), còn connector
  đã lưu với múi giờ đó chạy nốt lần đã hẹn rồi ngừng chạy theo lịch (log node ghi cảnh báo; **Đồng bộ ngay** vẫn chạy được).
- Connector cần node ra được Internet (hoặc tới nguồn nội bộ); HTTP của connector không đi qua proxy.

## Ngữ cảnh làm việc
Context pack (C-56) dùng chung DB chính và embedding với tri thức; không cần dịch vụ mới. Cách dùng: [20/09](../20-kien-truc/09-tri-thuc.md#ngữ-cảnh-làm-việc-c-56).

| Khoá (`Knowledge:…`) | Mặc định | Ý nghĩa |
|---|---|---|
| `ContextWorkers` | 1 | Số vòng nhúng item ngữ cảnh song song trên mỗi node (không hợp lệ hoặc ≤ 0 thì dùng 1) |
| `EmbeddingEndpoint` | `Providers:Default:Endpoint` | Endpoint embedding (`/v1`), dùng chung cho tài liệu và ngữ cảnh |

- Ngân sách token, độ dài tóm tắt, số ngày stale, số phiên bản giữ **không** nằm trong `appsettings`: chúng ở bảng `knowledge.context_settings`
  và sửa ở Admin Dashboard → Tri thức → Ngữ cảnh. Node đọc lại sau tối đa 60 s.
- Mỗi vòng nhúng hỏi việc mới mỗi 3 s. Ngoài ra mỗi node có một vòng đánh dấu item stale, chạy lúc khởi động rồi mỗi giờ một lần.
- Biến môi trường dùng `__`, ví dụ `Knowledge__ContextWorkers=2`.

# 10/03 — Khảo sát aegis-kernel (module đóng gói)

> Tham khảo. Nguồn: `../aegis-kernel` (Go). Nền tảng edge đa tenant: CloudAPI, hub tại cửa hàng (XHub), gateway, UI control plane.

## 1. Ý tưởng chính
- **Module = tiến trình riêng** (`hashicorp/go-plugin` gRPC). Hub giữ bảng route, khởi động bản mới cạnh bản cũ, đổi route nguyên tử, xả bản cũ → **hot reload / OTA**.
- **Gói ký số, ghi một lần**: `platform pack` build + lint + ký ed25519; kho gói không nhận nội dung khác cho cùng version.
- **Manifest module** `platform.json`: `key`, `kind`, `version`, `description`, `install`, `flags` (feature flag mặc định), `audit` (bảng/cột cần audit, cột bí mật).
- **Schema theo module**: `platform`, `biz_<module>`, `ft_<module>__<feature>`; script chỉ thêm (add-only), sổ migration theo DB.
- **Release** ghim version mọi gói theo tenant; flag phân giải `mặc định gói ← tenant ← store`.
- `sdk/contract/module.go`: hợp đồng module liên kết với host.

## 2. Áp vào Copilot

| Ý tưởng | Áp thế nào | Phase |
|---|---|---|
| Manifest module có `flags`, `audit` | `module.json` của Copilot khai thêm `flags`, `audit`, `tools` (tool module cung cấp), `permissions` | P0 (định dạng) |
| Schema theo module | Mỗi module một schema Postgres (`agents`, `runs`, `tools`, `memory`…), gate cấm đọc chéo — trùng quy tắc t-platform | P0 |
| Plugin tiến trình riêng + hot reload | **Plugin tool/connector ngoài** nói MCP (chuẩn) hoặc gRPC (`copilot.plugin.v1`); host giám sát tiến trình, khởi động lại, đổi bản không downtime | P3 |
| Gói ký số | Plugin tiến trình ngoài phải ký; host kiểm chữ ký trước khi chạy | P3 |
| Release + feature flag | Agent manifest đã có version; thêm **release** ghim version agent + policy theo môi trường (dev/staging/prod) | P2 |

## 3. Không lấy
Đa tenant theo DB riêng, đồng bộ offline hub ↔ cloud, gateway theo store — ngoài phạm vi harness.

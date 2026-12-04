# Cookbook — Copilot (Agent Harness)

**Copilot** là một **Agent Harness dạng module** trên .NET Native AOT: lõi chạy vòng lặp agent (model ↔ tool ↔ người duyệt), các năng lực (provider LLM, tool, memory, governance, workflow…) là **module** cắm vào lõi. Đứng trên hệ sinh thái **Microsoft Agent Framework / Microsoft.Extensions.AI** (giữ MAF làm adapter, không làm lại bánh xe). Đi kèm **Admin Dashboard** (web để dựng, chạy thử, soi trace agent) và **Chatbox UI** (app chat cho người dùng cuối, kiểu ChatGPT/Gemini). Mọi kênh của ta nói **proto**; BYOK có sẵn từ đầu. Bắt đầu từ **[Toàn cảnh](00-tong-quan/01-toan-canh.md)**.

> Trạng thái: **P0 xong** (trừ DocGen), **P1 đang làm** — xem [nhật ký P1](50-lo-trinh/03-p1-nhat-ky.md). Quyết định chốt dần qua [sổ quyết định](00-tong-quan/03-quyet-dinh.md).

## Cấu trúc

| Thư mục | Tài liệu | Tính chất |
|---|---|---|
| **00-tong-quan** | [01 Toàn cảnh](00-tong-quan/01-toan-canh.md) · [02 Thuật ngữ](00-tong-quan/02-thuat-ngu.md) · [03 Sổ quyết định](00-tong-quan/03-quyet-dinh.md) · [04 Thêm một tính năng](00-tong-quan/04-them-tinh-nang.md) | Chuẩn |
| **10-khao-sat** | [01 t-platform (kiến trúc nền)](10-khao-sat/01-t-platform.md) · [02 Bộ MAF: agentic-assistant / tetheron](10-khao-sat/02-bo-maf.md) · [03 aegis-kernel (module đóng gói)](10-khao-sat/03-aegis-kernel.md) · [04 Rủi ro AOT](10-khao-sat/04-rui-ro-aot.md) · [05 Rà soát MAF](10-khao-sat/05-ra-soat-maf.md) | Tham khảo, không phải spec |
| **20-kien-truc** | [01 Hệ thống](20-kien-truc/01-he-thong.md) · [02 Backend AOT](20-kien-truc/02-backend-aot.md) · [03 Mô hình module](20-kien-truc/03-mo-hinh-module.md) · [04 Agent runtime](20-kien-truc/04-agent-runtime.md) · [05 Giao thức](20-kien-truc/05-giao-thuc.md) · [06 Dữ liệu & bảo mật](20-kien-truc/06-du-lieu-bao-mat.md) · [07 Quy ước](20-kien-truc/07-quy-uoc.md) · [08 Chuyên gia & plugin](20-kien-truc/08-chuyen-gia-va-plugin.md) · [09 Tri thức](20-kien-truc/09-tri-thuc.md) · [10 Connector tài khoản (đề xuất)](20-kien-truc/10-connector-tai-khoan.md) · [11 Ghi chú mã](20-kien-truc/11-ghi-chu-ma.md) · [12 Tri thức mở rộng](20-kien-truc/12-tri-thuc-mo-rong.md) · [13 Quản lý task](20-kien-truc/13-quan-ly-task.md) | Đề xuất → chuẩn |
| **30-ui** | [01 Admin Dashboard](30-ui/01-admin-dashboard.md) · [02 Chatbox UI](30-ui/02-chatbox.md) · [03 Hướng dẫn dùng Chat](30-ui/03-huong-dan-chat.md) (hiện trên trang `/guide`) · [04 Trang Task](30-ui/04-trang-task.md) · [05 Landing](30-ui/05-landing.md) | Đề xuất |
| **40-module** | [Danh mục module](40-module/README.md) · [template](40-module/_template.md) | Spec viết khi tới phase |
| **50-lo-trinh** | [01 Lộ trình P0–P3](50-lo-trinh/01-lo-trinh.md) · [02 Spec P0](50-lo-trinh/02-p0-nen-tang.md) · [03 Nhật ký P1](50-lo-trinh/03-p1-nhat-ky.md) · [04 Checklist](50-lo-trinh/04-checklist.md) · [05 Danh sách cần sửa](50-lo-trinh/05-can-sua.md) · [06 Plan tri thức GĐ1](50-lo-trinh/06-plan-tri-thuc-gd1.md) · [07 Plan tri thức GĐ2](50-lo-trinh/07-plan-tri-thuc-gd2.md) · [08 Plan tri thức GĐ3 (connector nguồn)](50-lo-trinh/08-plan-tri-thuc-gd3.md) · [09 Plan tri thức GĐ4 (ngữ cảnh chung/riêng qua MCP)](50-lo-trinh/09-plan-tri-thuc-gd4.md) · [10 Plan quản lý task (Jira, GitHub PR, lịch sử/release, PDF, chất lượng)](50-lo-trinh/10-plan-quan-ly-task.md) · [11 Plan task projects (GitHub Projects + ADE)](50-lo-trinh/11-plan-task-projects.md) · [12 Plan tasks UI (bố cục, realtime, quyền project)](50-lo-trinh/12-plan-tasks-ui.md) · [13 Plan quyền tham gia, kết nối toàn cục, Tổng quan, layout báo cáo, project tái sử dụng, chuẩn bố cục](50-lo-trinh/13-plan-report-layouts.md) | Kế hoạch |
| **60-van-hanh** | [01 Infra + node (đường chạy chính)](60-van-hanh/01-infra-va-node.md) · [02 Prod trên prod + CI/CD](60-van-hanh/02-k3s-prod.md) · [03 Mail server (Postfix + Roundcube trên mail-vps)](60-van-hanh/03-mail.md) · [04 Nối Claude Code vào task qua MCP](60-van-hanh/04-mcp-task-claude-code.md) · bản đồ [`deploy/`](../deploy/README.md) | Chuẩn |

## Nguồn tham chiếu (đọc-only)

| Thư mục | Vai trò với Copilot |
|---|---|
| `../t-platform` | **Kiến trúc chuẩn**: .NET AOT, không EF Core, SQL file + generator, CQRS sinh mã, proto/gRPC, gate, cookbook |
| `../agentic-assistant`, `../tetheron` | **Bộ MAF** (Microsoft Agent Framework) — tính năng agent sẽ được **clone lại** theo kiểu AOT |
| `../aegis-kernel` | Ý tưởng **module đóng gói, ký số, hot-reload, tách tiến trình** (Go) |
| `../maestro-agent` (ngoài session) | Gốc của agent runtime đã port sang agentic-assistant |

## Quy tắc viết tài liệu
- Tài liệu tiếng Việt, mã/định danh tiếng Anh (như t-platform).
- Quyết định mới → thêm dòng vào [sổ quyết định](00-tong-quan/03-quyet-dinh.md) và sửa tài liệu liên quan cùng lần; không dán banner "cập nhật".
- Mỗi module đúng một file theo [template](40-module/_template.md), phase ghi bên trong file.
- `10-khao-sat` là tham khảo; spec nằm ở `20`, `30`, `40`.

# 30/05 — Landing

App `web/apps/landing` (tài sản ở `/landing/`, trang ở `/` và `/guide`; C-38, C-47). Từ D36 (C-61) landing xoay quanh
hai sản phẩm: **Copilot Chat** (trợ lý AI có tri thức, công cụ, agent) và **Copilot Task** (sprint, Jira, PR và review,
release, báo cáo PDF, thống kê).

## Bố cục

| Thứ tự | Phần | File | Nội dung |
|---|---|---|---|
| 1 | Nav | `Chrome.tsx` | Logo (dưới `sm` chỉ còn `LogoMark`), liên kết `#chat`, `#task`, `#how`, `#status`, `/guide` (từ `lg`), GitHub (từ `sm`), ngôn ngữ, sáng/tối, **Mở chat** (`/chat/`), **Mở task** (`/projects/`) |
| 2 | Hero | `Hero.tsx` | Tiêu đề, mô tả, hai nút Mở chat / Mở task, hai thẻ sản phẩm dẫn xuống `#chat`, `#task` |
| 3 | Model và công cụ | `Landing.tsx` | Dải chữ chạy (provider, app MCP, Jira, GitHub, PostgreSQL) |
| 4 | Copilot Chat `#chat` | `Products.tsx`, `Demo.tsx` | Demo tương tác 3 cảnh, 6 điểm nổi bật, nút Mở chat, link hướng dẫn |
| 5 | Copilot Task `#task` | `Products.tsx`, `TaskPreview.tsx` | Khung board sprint tĩnh (dữ liệu mẫu, `aria-hidden`), 6 điểm nổi bật, nút Mở task |
| 6 | MCP `#mcp` | `Landing.tsx`, `McpFlow.tsx` | Dùng từ Claude Code, Codex, Antigravity |
| 7 | Cách hoạt động `#how` | `How.tsx` | Sơ đồ 3 tầng (nơi dùng → máy chủ Copilot → Postgres/model/Jira-GitHub), 4 thẻ: tự host, Native AOT, đa workspace, dấu vết |
| 8 | Trạng thái `#status` | `Status.tsx`, `StatusMap.tsx` | Chỉ số công khai 24 giờ |
| 9 | Người làm ra, Hỏi đáp, CTA cuối, Footer | `Maker.tsx`, `Landing.tsx`, `Chrome.tsx` | CTA cuối có cả hai nút và link tạo tài khoản |

## Luật

- Đường dẫn sản phẩm là đường dẫn tuyệt đối gốc: `chatHref = "/chat/"`, `taskHref = "/projects/"` trong `Parts.tsx`; mọi nút
  dùng hai hằng này. Nút chính có `data-cta` (`nav-*`, `hero-*`, `section-*`, `final-*`) để kiểm tự động.
- Không có số liệu, logo khách hàng hay lời chứng thực bịa; nội dung điểm nổi bật lấy từ tính năng thật ([30/04](04-trang-task.md), [30/02](02-chatbox.md)).
  Khối số đếm cố định cũ (số tool, số kịch bản) đã bỏ vì dễ lệch với thực tế.
- Song ngữ: chuỗi tiếng Việt trong `t()`, bản EN ở `web/packages/ui/src/locales/en.ts`.
- Kiểm bố cục ở 375, 768, 1440 px: `document.documentElement.scrollWidth` bằng chiều rộng khung nhìn. Dải tab của demo
  rộng hơn 375 px nhưng nằm trong khung `overflow-x-auto` riêng nên trang không cuộn ngang.
- Chụp toàn trang bằng trình duyệt headless phải cuộn hết trang trước: các phần `data-rise`/`data-stagger` chỉ hiện khi
  ScrollTrigger chạy, chụp `fullPage` ngay sẽ ra khoảng trống.

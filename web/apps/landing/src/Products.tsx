import { ArrowRight, BarChart3, BookOpen, Bot, Download, FileText, GitMerge, History, KeyRound, Library, ListChecks, MessageSquare, Plug, ShieldCheck, Workflow } from "lucide-react";
import { t } from "@copilot/ui";
import { Demo } from "./Demo";
import { Point, chatHref, taskHref } from "./Parts";
import { TaskPreview } from "./TaskPreview";
import { Words } from "./Words";

export function ChatProduct() {
  return (
    <section id="chat" className="site scroll-mt-24 py-24">
      <ProductHead id="chat" eyebrow="Copilot Chat" title={t("Hỏi, tra cứu và làm việc — có người duyệt.")} text={t("Trợ lý AI dùng tài liệu của đội, chọn đúng nhóm công cụ cho từng câu hỏi và chạy agent; mọi hành động có tác động đều chờ bạn duyệt.")} href={chatHref} cta={t("Mở chat")} />
      <div data-rise><Demo /></div>
      <div className="mt-14 grid gap-x-8 gap-y-8 sm:grid-cols-2 lg:grid-cols-3" data-stagger>
        <Point icon={<Library size={16} />} title={t("Câu trả lời có nguồn")}>{t("Tìm theo nghĩa và theo quan hệ trong tài liệu nội bộ; câu trả lời dẫn về đúng đoạn đã dùng.")}</Point>
        <Point icon={<Bot size={16} />} title={t("Tự chọn đúng chuyên gia")}>{t("Trợ lý nạp đúng nhóm công cụ cho từng câu hỏi: đọc file, viết báo cáo, vẽ biểu đồ, xử lý ảnh, tra tri thức.")}</Point>
        <Point icon={<ShieldCheck size={16} />} title={t("Duyệt ngay trong Chat")}>{t("Thẻ duyệt hiện ngay trong hội thoại: duyệt, từ chối, hoặc sửa tham số trước khi chạy.")}</Point>
        <Point icon={<Workflow size={16} />} title={t("Admin Dashboard cho người dựng agent")}>{t("Agent, công cụ, playground, trace từng bước, chi phí, bộ eval và môi trường dev/prod ở một chỗ.")}</Point>
        <Point icon={<KeyRound size={16} />} title={t("Key và gói của bạn")}>{t("OpenAI, Anthropic, DeepSeek, Gemini, Ollama chạy nội bộ — hoặc gói GitHub Copilot bạn đang trả.")}</Point>
        <Point icon={<Plug size={16} />} title={t("Dùng từ app bạn quen")}>{t("Claude Code, Codex, Antigravity gọi công cụ và tri thức của workspace qua MCP, có duyệt và nhật ký.")}</Point>
      </div>
      <a href="/guide" className="mt-10 inline-flex items-center gap-2 text-sm text-fg-muted transition-colors hover:text-fg" data-rise><BookOpen size={15} />{t("Hướng dẫn dùng Chat")} <ArrowRight size={14} /></a>
    </section>
  );
}

export function TaskProduct() {
  return (
    <section id="task" className="site scroll-mt-24 py-24">
      <ProductHead id="task" eyebrow="Copilot Task" title={t("Từ sprint tới release, có trí nhớ.")} text={t("Task, sprint, PR, review, release và báo cáo nằm chung một chỗ, ghi lại để tra cứu về sau. Mỗi phần bật tắt theo workspace.")} href={taskHref} cta={t("Mở task")} />
      <div data-rise><TaskPreview /></div>
      <div className="mt-14 grid gap-x-8 gap-y-8 sm:grid-cols-2 lg:grid-cols-3" data-stagger>
        <Point icon={<ListChecks size={16} />} title={t("Board theo sprint")}>{t("Lập sprint cho cả workspace hoặc từng dự án, kéo thẻ giữa Cần làm, Đang làm, Xong, đóng sprint khi hết hạn.")}</Point>
        <Point icon={<Download size={16} />} title={t("Nhập từ Jira")}>{t("Nhập issue theo JQL, đọc lại trạng thái Jira khi cần và đẩy trạng thái lên Jira bằng transition Jira cho phép.")}</Point>
        <Point icon={<GitMerge size={16} />} title={t("PR, review và merge")}>{t("Gắn nhiều PR từ nhiều repo GitHub vào một task. Review bằng Claude Code, Codex, Antigravity qua MCP, rồi bấm merge, squash hoặc rebase.")}</Point>
        <Point icon={<History size={16} />} title={t("Release và dòng thời gian")}>{t("Dòng thời gian từ kế hoạch, task, PR tới release, kèm quyết định và ghi chú. Copilot soạn ghi chú release, bạn duyệt rồi publish.")}</Point>
        <Point icon={<FileText size={16} />} title={t("Báo cáo PDF theo template của bạn")}>{t("Tải template DOCX lên, chỉnh từng section, xuất PDF cho các task đã chọn.")}</Point>
        <Point icon={<BarChart3 size={16} />} title={t("Thống kê theo người")}>{t("Đúng hạn, mở lại, thời gian làm theo từng tháng, có cỡ mẫu và không có điểm tổng; xuất được PDF.")}</Point>
      </div>
      <p className="mt-10 inline-flex items-center gap-2 text-sm text-fg-muted" data-rise><MessageSquare size={15} className="shrink-0 text-accent" />{t("Khung chat bên cạnh mỗi task đã có sẵn ngữ cảnh: tóm tắt, soạn mô tả, gợi ý bước tiếp theo.")}</p>
    </section>
  );
}

function ProductHead({ id, eyebrow, title, text, href, cta }: { id: string; eyebrow: string; title: string; text: string; href: string; cta: string }) {
  return (
    <div className="mb-12 flex flex-col gap-6 lg:flex-row lg:items-end lg:justify-between">
      <div className="max-w-2xl">
        <div className="eyebrow" data-rise>{eyebrow}</div>
        <h2 className="heading mt-4 text-balance" data-words aria-label={title}><Words text={title} /></h2>
        <p className="mt-4 text-fg-muted" data-rise>{text}</p>
      </div>
      <a href={href} data-cta={`section-${id}`} className="btn-l btn-solid self-start lg:self-auto" data-rise>{cta} <ArrowRight size={16} /></a>
    </div>
  );
}

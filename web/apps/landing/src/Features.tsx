import type { ReactNode } from "react";
import { ArrowRight, BarChart3, Library, ListChecks, MessageSquare } from "lucide-react";
import { t } from "@copilot/ui";
import { Head } from "./Parts";

export function Features() {
  return (
    <section id="features" className="site scroll-mt-24 py-20 md:py-24">
      <Head center eyebrow={t("Sản phẩm")} title={t("Mọi thứ đội bạn cần, trên một máy chủ.")} text={t("Bốn phần dùng chung tài khoản, quy tắc và nhật ký.")} />
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4" data-stagger>
        <Feature href="#chat" icon={<MessageSquare size={18} />} title="Chat Copilot" text={t("Trợ lý AI trả lời từ tài liệu của đội, gọi công cụ và chạy agent có người duyệt.")} />
        <Feature href="#task" icon={<ListChecks size={18} />} title={t("Task và đồng bộ Jira")} text={t("Board theo sprint, nhập issue từ Jira, gắn PR GitHub và merge ngay trong task.")} />
        <Feature href="#task" icon={<BarChart3 size={18} />} title={t("Báo cáo")} text={t("Báo cáo PDF theo template DOCX của bạn và thống kê theo người, theo tháng.")} />
        <Feature href="#mcp" icon={<Library size={18} />} title={t("Tri thức và MCP")} text={t("Tìm theo nghĩa trong tài liệu nội bộ; dùng từ Claude Code, Codex, Antigravity qua MCP.")} />
      </div>
    </section>
  );
}

function Feature({ href, icon, title, text }: { href: string; icon: ReactNode; title: string; text: string }) {
  return (
    <a href={href} className="lcard group flex flex-col p-6 transition-colors hover:border-fg-subtle">
      <span className="grid size-9 place-items-center rounded-md bg-primary/15 text-accent">{icon}</span>
      <h3 className="mt-5 text-[15px] font-medium">{title}</h3>
      <p className="mt-2 flex-1 text-sm leading-relaxed text-fg-muted">{text}</p>
      <span className="mt-5 inline-flex items-center gap-1 text-sm text-fg-muted transition-colors group-hover:text-fg">{t("Xem chi tiết")} <ArrowRight size={14} /></span>
    </a>
  );
}

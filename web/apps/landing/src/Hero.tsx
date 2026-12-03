import type { ReactNode } from "react";
import { ArrowDown, ArrowRight, ListChecks, MessageSquare } from "lucide-react";
import { t } from "@copilot/ui";
import { chatHref, taskHref } from "./Parts";
import { Words } from "./Words";

export function Hero() {
  const title = t("Trợ lý AI và quản lý task — trên máy chủ của đội bạn.");
  return (
    <section className="relative pt-32 md:pt-40">
      <div aria-hidden className="pointer-events-none absolute inset-x-0 top-0 h-[36rem] bg-[radial-gradient(48rem_22rem_at_50%_0%,color-mix(in_oklab,var(--t-primary)_16%,transparent),transparent_70%)]" />
      <div className="site relative flex flex-col items-center text-center">
        <a href="#how" data-intro-fade className="mb-7 inline-flex max-w-full items-center gap-2 rounded-full border border-line bg-bg/60 py-1 pl-1 pr-3 text-[13px] text-fg-muted transition-colors hover:border-fg-subtle hover:text-fg">
          <span className="shrink-0 whitespace-nowrap rounded-full bg-primary/15 px-2 py-0.5 text-[11px] font-medium text-accent">{t("Tự host")}</span>
          <span className="truncate">{t("Chat và Task trên cùng một máy chủ, cùng một tài khoản")}</span>
          <ArrowRight size={13} className="shrink-0" />
        </a>
        <h1 className="display max-w-5xl text-balance" data-intro aria-label={title}>
          {headline(title).map((part, i) => (
            <span key={i} className={i ? "block text-fg-muted" : "block"}><Words text={part} /></span>
          ))}
        </h1>
        <p className="lede mt-6 max-w-[46rem] text-balance text-fg-muted" data-intro-fade>
          {t("Copilot Chat trả lời từ tài liệu của đội, gọi công cụ và chạy agent có người duyệt. Copilot Task giữ sprint, PR, release và báo cáo ở một chỗ. Dùng model bạn chọn, dữ liệu ở lại máy chủ của bạn.")}
        </p>
        <div className="mt-9 flex w-full flex-col justify-center gap-3 sm:w-auto sm:flex-row" data-intro-fade>
          <a href={chatHref} data-cta="hero-chat" className="btn-l btn-solid">{t("Mở chat")} <ArrowRight size={16} /></a>
          <a href={taskHref} data-cta="hero-task" className="btn-l btn-line">{t("Mở task")} <ArrowRight size={16} /></a>
        </div>
      </div>
      <div className="site relative mt-14 grid gap-3 md:mt-20 md:grid-cols-2" data-intro-fade>
        <Pick href="#chat" icon={<MessageSquare size={18} />} name="Copilot Chat" text={t("Trợ lý AI có tri thức, công cụ và agent.")} tags={[t("Tri thức"), t("Công cụ"), "Agent", "MCP"]} />
        <Pick href="#task" icon={<ListChecks size={18} />} name="Copilot Task" text={t("Quản lý task theo sprint, từ Jira tới PR, release và báo cáo.")} tags={["Sprint", "Jira", "PR", "Release", "PDF"]} />
      </div>
    </section>
  );
}

function Pick({ href, icon, name, text, tags }: { href: string; icon: ReactNode; name: string; text: string; tags: string[] }) {
  return (
    <a href={href} className="lcard group flex flex-col gap-4 p-6 text-left transition-colors hover:border-fg-subtle sm:p-7">
      <div className="flex items-center gap-3">
        <span className="grid size-9 place-items-center rounded-md bg-primary/15 text-accent">{icon}</span>
        <span className="text-lg font-medium tracking-[-0.02em]">{name}</span>
        <ArrowDown size={16} className="ml-auto text-fg-subtle transition-colors group-hover:text-fg" />
      </div>
      <p className="text-sm text-fg-muted">{text}</p>
      <div className="flex flex-wrap gap-1.5">{tags.map((x) => <span key={x} className="chip">{x}</span>)}</div>
    </a>
  );
}

function headline(text: string): string[] {
  const m = /^(.+?(?:\.|—))\s+(.+)$/.exec(text);
  return m ? [m[1], m[2]] : [text];
}

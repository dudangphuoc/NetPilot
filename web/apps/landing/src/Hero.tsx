import { ArrowRight } from "lucide-react";
import { t } from "@copilot/ui";
import { chatHref, signupHref, taskHref } from "./Parts";
import { TaskPreview } from "./TaskPreview";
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
          <a href={signupHref} data-cta="hero-start" className="btn-l btn-solid">{t("Bắt đầu")} <ArrowRight size={16} /></a>
          <a href={chatHref} data-cta="hero-chat" className="btn-l btn-line">{t("Mở chat")}</a>
          <a href={taskHref} data-cta="hero-task" className="btn-l btn-line">{t("Mở task")}</a>
        </div>
      </div>
      <div className="site relative mt-14 md:mt-20" data-intro-fade>
        <div className="rounded-xl border border-line bg-surface/60 p-1.5 shadow-[0_24px_80px_-32px_rgb(0_0_0/.45)] sm:p-2">
          <div className="flex items-center gap-1.5 px-2 pb-2 pt-1" aria-hidden>
            <span className="size-2.5 rounded-full bg-fg-subtle/40" /><span className="size-2.5 rounded-full bg-fg-subtle/40" /><span className="size-2.5 rounded-full bg-fg-subtle/40" />
            <span className="mx-auto truncate rounded-md border border-line bg-bg/60 px-3 py-0.5 font-mono text-[11px] text-fg-subtle">/projects/</span>
          </div>
          <TaskPreview />
        </div>
      </div>
    </section>
  );
}

function headline(text: string): string[] {
  const m = /^(.+?(?:\.|—))\s+(.+)$/.exec(text);
  return m ? [m[1], m[2]] : [text];
}

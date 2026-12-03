import { Github } from "lucide-react";
import { LanguageSwitch, Logo, LogoMark, ThemeToggle, t } from "@copilot/ui";
import { chatHref, taskHref } from "./Parts";

export const sourceUrl = "https://github.com/dudangphuoc/NetPilot";

export function Nav() {
  return (
    <header className="fixed inset-x-0 top-0 z-50">
      <div aria-hidden className="absolute inset-0 -z-10 border-b border-line/70 bg-bg/80 backdrop-blur-xl" />
      <div className="site flex h-16 items-center justify-between gap-2 sm:gap-4">
        <div className="flex min-w-0 items-center gap-8">
          <a href="/" className="text-fg transition-opacity hover:opacity-80" aria-label="Copilot">
            <span className="sm:hidden"><LogoMark /></span><span className="hidden sm:inline"><Logo /></span>
          </a>
          <nav className="hidden items-center gap-1 lg:flex" aria-label={t("Điều hướng")}>
            {[["/#chat", "Chat"], ["/#task", t("Task")], ["/#how", t("Cách hoạt động")], ["/#status", t("Trạng thái")], ["/guide", t("Hướng dẫn")]].map(([href, label]) => (
              <a key={href} href={href} className="inline-flex h-8 items-center px-2.5 text-[13.5px] font-medium text-fg-muted transition-colors hover:text-fg">{label}</a>
            ))}
          </nav>
        </div>
        <div className="flex shrink-0 items-center gap-1 sm:gap-2">
          <a href={sourceUrl} target="_blank" rel="noopener noreferrer" aria-label={t("Mã nguồn trên GitHub")} title={t("Mã nguồn trên GitHub")} className="hidden size-8 items-center justify-center rounded-md text-fg-muted transition-colors hover:text-fg sm:inline-flex"><Github size={17} /></a>
          <LanguageSwitch />
          <ThemeToggle />
          <a href={chatHref} data-cta="nav-chat" className="btn-l btn-l-sm btn-line ml-1">{t("Mở chat")}</a>
          <a href={taskHref} data-cta="nav-task" className="btn-l btn-l-sm btn-solid">{t("Mở task")}</a>
        </div>
      </div>
    </header>
  );
}

export function Footer() {
  return (
    <footer className="relative border-t border-line bg-bg">
      <div className="site flex flex-col gap-4 py-10 text-sm text-fg-muted md:flex-row md:items-center">
        <span className="text-fg"><Logo size={18} /></span>
        <span>{t("Copilot Chat và Copilot Task — tự host, có kiểm soát, có dấu vết.")}</span>
        <div className="flex flex-wrap gap-x-5 gap-y-2 md:ml-auto">
          <a href={chatHref} className="transition-colors hover:text-fg">Chat</a>
          <a href={taskHref} className="transition-colors hover:text-fg">{t("Task")}</a>
          <a href="/guide" className="transition-colors hover:text-fg">{t("Hướng dẫn")}</a>
          <a href="/#status" className="transition-colors hover:text-fg">{t("Trạng thái")}</a>
          <a href={sourceUrl} target="_blank" rel="noopener noreferrer" className="transition-colors hover:text-fg">GitHub</a>
        </div>
      </div>
    </footer>
  );
}

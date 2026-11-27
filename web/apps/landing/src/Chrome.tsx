import { Bot } from "lucide-react";
import { LanguageSwitch, t } from "@copilot/ui";

/** Floating top bar and footer shared by the landing page and the guide. */
export function Nav() {
  return (
    <header className="fixed inset-x-0 top-0 z-50 px-4 pt-3">
      <nav className="mx-auto flex h-14 max-w-6xl items-center gap-6 rounded-full border border-line bg-bg/70 px-4 backdrop-blur-xl">
        <a href="/" className="flex items-center gap-2 font-semibold">
          <span className="grid size-8 place-items-center rounded-full bg-gradient-to-b from-violet-400 to-violet-700 text-white shadow-[0_0_20px_rgb(139_92_246/.6)]"><Bot size={17} /></span>
          Copilot
        </a>
        <div className="hidden flex-1 items-center justify-center gap-7 text-sm text-fg-muted md:flex">
          <a href="/#features" className="hover:text-fg">{t("Tính năng")}</a>
          <a href="/#status" className="hover:text-fg">{t("Trạng thái")}</a>
          <a href="/#mcp" className="hover:text-fg">MCP</a>
          <a href="/guide" className="hover:text-fg">{t("Hướng dẫn")}</a>
        </div>
        <div className="ml-auto flex items-center gap-3 md:ml-0">
          <LanguageSwitch />
          <a href="/chat/" className="hidden text-sm text-fg-muted hover:text-fg sm:inline">{t("Đăng nhập")}</a>
          <a href="/chat/" className="pill pill-primary px-4 py-1.5 text-sm">{t("Dùng ngay")}</a>
        </div>
      </nav>
    </header>
  );
}

export function Footer() {
  return (
    <footer className="border-t border-line">
      <div className="mx-auto flex max-w-6xl flex-col gap-3 px-4 py-10 text-sm text-fg-muted sm:flex-row sm:items-center">
        <span className="font-medium text-fg">Copilot</span>
        <span>{t("Nền tảng agent AI tự host, chạy trên hạ tầng của bạn.")}</span>
        <div className="flex gap-5 sm:ml-auto">
          <a href="/chat/" className="hover:text-fg">Chat</a>
          <a href="/guide" className="hover:text-fg">{t("Hướng dẫn")}</a>
          <a href="/#status" className="hover:text-fg">{t("Trạng thái")}</a>
        </div>
      </div>
    </footer>
  );
}

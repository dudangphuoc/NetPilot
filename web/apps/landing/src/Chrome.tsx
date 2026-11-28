import { LanguageSwitch, Logo, ThemeToggle, t } from "@copilot/ui";

/** Full-width top bar (content on the 1200 px grid) and footer, shared by the landing page and the guide. */
export function Nav() {
  return (
    <header className="fixed inset-x-0 top-0 z-50">
      <div aria-hidden className="absolute inset-0 -z-10 border-b border-line/70 bg-bg/80 backdrop-blur-xl" />
      <div className="site flex h-16 items-center justify-between gap-4">
        <div className="flex items-center gap-8">
          <a href="/" className="text-fg transition-opacity hover:opacity-80" aria-label="Copilot"><Logo /></a>
          <nav className="hidden items-center gap-1 md:flex" aria-label={t("Điều hướng")}>
            {[["/#demo", t("Sản phẩm")], ["/#features", t("Tính năng")], ["/#mcp", "MCP"], ["/#status", t("Trạng thái")], ["/guide", t("Hướng dẫn")]].map(([href, label]) => (
              <a key={href} href={href} className="inline-flex h-8 items-center px-2.5 text-[13.5px] font-medium text-fg-muted transition-colors hover:text-fg">{label}</a>
            ))}
          </nav>
        </div>
        <div className="flex items-center gap-2">
          <LanguageSwitch />
          <ThemeToggle />
          <a href="/chat/" className="hidden h-8 items-center px-2.5 text-[13.5px] font-medium text-fg-muted transition-colors hover:text-fg sm:inline-flex">{t("Đăng nhập")}</a>
          <a href="/chat/" className="btn-l btn-l-sm btn-solid">{t("Mở Chat")}</a>
        </div>
      </div>
    </header>
  );
}

export function Footer() {
  return (
    <footer className="relative border-t border-line bg-bg">
      <div className="site flex flex-col gap-4 py-10 text-sm text-fg-muted sm:flex-row sm:items-center">
        <span className="text-fg"><Logo size={18} /></span>
        <span>{t("Trợ lý AI tự host: trả lời có nguồn, hành động có người duyệt, bước nào cũng có dấu vết.")}</span>
        <div className="flex gap-5 sm:ml-auto">
          <a href="/chat/" className="transition-colors hover:text-fg">Chat</a>
          <a href="/guide" className="transition-colors hover:text-fg">{t("Hướng dẫn")}</a>
          <a href="/#status" className="transition-colors hover:text-fg">{t("Trạng thái")}</a>
        </div>
      </div>
    </footer>
  );
}

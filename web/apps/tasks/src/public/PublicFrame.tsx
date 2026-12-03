import type { ReactNode } from "react";
import { Empty, ErrorBox, LanguageSwitch, LogoMark, t } from "@copilot/ui";
import { PublicNotFound } from "./publicApi";

export function PublicFrame({ title, actions, children }: { title: ReactNode; actions?: ReactNode; children: ReactNode }) {
  return (
    <div className="flex h-full flex-col bg-bg text-fg">
      <header className="flex min-h-12 items-center gap-3 border-b border-line bg-surface px-4">
        <LogoMark size={20} />
        <div className="min-w-0 flex-1 truncate text-sm font-semibold">{title}</div>
        {actions}
        <LanguageSwitch />
      </header>
      <div className="min-h-0 flex-1 overflow-y-auto p-4">
        <div className="flex flex-col gap-4">{children}</div>
      </div>
    </div>
  );
}

export function PublicError({ error }: { error: unknown }) {
  if (!error) return null;
  return error instanceof PublicNotFound ? <Empty>{t("Không tồn tại hoặc đã ngừng công khai")}</Empty> : <ErrorBox error={String(error)} />;
}

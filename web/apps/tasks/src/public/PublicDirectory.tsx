import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { Card, Empty, LanguageSwitch, LogoMark, Skeleton, t } from "@copilot/ui";
import { day, publicDirectory, type PublicDirectoryEntryData } from "./publicApi";
import { PublicError } from "./PublicFrame";

export function PublicDirectory({ onLogin }: { onLogin: () => void }) {
  const [search, setSearch] = useState("");
  const list = useQuery({ queryKey: ["public", "directory"], queryFn: publicDirectory, retry: false });
  const needle = search.trim().toLowerCase();
  const shown = (list.data ?? []).filter(p => !needle || `${p.key} ${p.name} ${p.short_description}`.toLowerCase().includes(needle));
  return (
    <div className="flex h-full flex-col bg-bg text-fg">
      <header className="flex min-h-12 items-center gap-3 border-b border-line bg-surface px-4">
        <LogoMark size={20} />
        <div className="min-w-0 flex-1 truncate text-sm font-semibold">Copilot Projects</div>
        <LanguageSwitch />
        <button className="btn-primary" onClick={onLogin}>{t("Đăng nhập")}</button>
      </header>
      <div className="page">
        <div className="page-body">
          <input className="input" value={search} onChange={e => setSearch(e.target.value)} placeholder={t("Tìm project công khai")} />
          <PublicError error={list.error} />
          {list.isLoading ? <Skeleton rows={4} /> : shown.length === 0
            ? <Empty>{t("Chưa có project công khai")}</Empty>
            : <div className="grid gap-3 md:grid-cols-2">{shown.map(p => <Entry key={p.slug} p={p} />)}</div>}
        </div>
      </div>
    </div>
  );
}

function Entry({ p }: { p: PublicDirectoryEntryData }) {
  const pct = p.total ? Math.round((p.done * 100) / p.total) : 0;
  return (
    <Link to="/public/$slug" params={{ slug: p.slug }} className="block">
      <Card>
        <div className="flex items-baseline gap-2">
          <span className="mono text-xs text-fg-subtle">{p.key}</span>
          <span className="truncate font-semibold">{p.name}</span>
        </div>
        {p.short_description && <div className="mt-1 line-clamp-2 text-sm text-fg-muted">{p.short_description}</div>}
        <div className="mt-3 h-1.5 overflow-hidden rounded bg-line"><div className="h-full bg-primary" style={{ width: `${pct}%` }} /></div>
        <div className="mt-2 flex flex-wrap gap-x-3 text-xs text-fg-muted">
          <span>{t("{done}/{total} xong ({pct}%)", { done: p.done, total: p.total, pct })}</span>
          <span>{t("{n} đang làm", { n: p.in_progress })}</span>
          <span>{t("Cập nhật {date}", { date: day(p.updated_at) })}</span>
        </div>
      </Card>
    </Link>
  );
}

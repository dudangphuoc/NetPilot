import { useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { History, Search } from "lucide-react";
import { api } from "@copilot/client";
import { cx, t, useWorkspaceId } from "@copilot/ui";
import { groups } from "./Shell";

type Action = { key: string; label: string; hint: string; icon: ReactNode; go: () => void };

/** ⌘K / Ctrl+K: jump to any Admin Dashboard page or to a recent run by its question / title (↑ ↓ Enter, Esc closes). */
export function CommandPalette() {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [index, setIndex] = useState(0);
  const input = useRef<HTMLInputElement>(null);
  const navigate = useNavigate();
  const ws = useWorkspaceId();
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === "k") { e.preventDefault(); setOpen((o) => !o); } };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);
  useEffect(() => { if (open) { setQuery(""); setIndex(0); setTimeout(() => input.current?.focus(), 0); } }, [open]);
  const runs = useQuery({ queryKey: ["runs", ws, "palette"], queryFn: () => api.runs.listRuns({ workspaceId: ws, limit: 100 }), enabled: open && !!ws, staleTime: 10_000 });
  const actions = useMemo<Action[]>(() => {
    const q = query.trim().toLowerCase();
    const pages = groups.flatMap((g) => g.items.map((i) => ({ key: i.to, label: t(i.label), hint: t(g.title), icon: i.icon, go: () => void navigate({ to: i.to }) })))
      .filter((a) => !q || a.label.toLowerCase().includes(q) || a.hint.toLowerCase().includes(q));
    const found = (runs.data?.runs ?? []).filter((r) => q && [r.title, r.question, r.model, r.error].some((v) => v.toLowerCase().includes(q))).slice(0, 8)
      .map((r) => ({ key: r.id, label: r.title || r.question || r.id, hint: t("Run"), icon: <History size={16} />, go: () => void navigate({ to: "/sessions/$runId", params: { runId: r.id } }) }));
    return [...pages, ...found];
  }, [query, runs.data, navigate]);
  if (!open) return null;
  const go = (a?: Action) => { if (!a) return; setOpen(false); a.go(); };
  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/40 px-4 pt-[12vh]" onMouseDown={(e) => e.target === e.currentTarget && setOpen(false)}>
      <div role="dialog" aria-label={t("Tìm nhanh")} className="w-full max-w-lg overflow-hidden rounded-2xl border border-line bg-overlay shadow-2xl">
        <div className="flex items-center gap-2 border-b border-line px-3">
          <Search size={16} className="text-fg-subtle" />
          <input ref={input} className="h-12 flex-1 bg-transparent outline-none" placeholder={t("Tìm trang hoặc run…")} value={query}
            onChange={(e) => { setQuery(e.target.value); setIndex(0); }}
            onKeyDown={(e) => {
              if (e.key === "ArrowDown") { e.preventDefault(); setIndex((i) => Math.min(actions.length - 1, i + 1)); }
              if (e.key === "ArrowUp") { e.preventDefault(); setIndex((i) => Math.max(0, i - 1)); }
              if (e.key === "Enter") { e.preventDefault(); go(actions[index]); }
              if (e.key === "Escape") setOpen(false);
            }} />
          <kbd className="rounded border border-line px-1.5 text-[10px] text-fg-subtle">Esc</kbd>
        </div>
        <ul className="max-h-96 overflow-y-auto p-1" role="listbox">
          {actions.map((a, i) => (
            <li key={a.key} role="option" aria-selected={i === index}>
              <button className={cx("flex w-full items-center gap-2 rounded-lg px-2 py-2 text-left text-sm", i === index ? "bg-surface-2" : "hover:bg-surface-2")}
                onMouseEnter={() => setIndex(i)} onClick={() => go(a)}>
                <span className="text-fg-subtle">{a.icon}</span><span className="min-w-0 flex-1 truncate">{a.label}</span><span className="text-xs text-fg-subtle">{a.hint}</span>
              </button>
            </li>
          ))}
          {actions.length === 0 && <li className="px-3 py-2 text-sm text-fg-muted">{t("Không tìm thấy.")}</li>}
        </ul>
      </div>
    </div>
  );
}

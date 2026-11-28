// @copilot/ui — shared components for Admin Dashboard and the Chatbox (design tokens from t-platform, C-14).
import { useEffect, useState, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { X } from "lucide-react";
import { locale, t } from "./i18n";
import "./errors";
import type { Timestamp } from "@bufbuild/protobuf/wkt";

export function cx(...parts: (string | false | null | undefined)[]) {
  return parts.filter(Boolean).join(" ");
}

const tones: Record<string, string> = {
  running: "bg-sky-100 text-sky-700",
  suspended: "bg-amber-100 text-amber-700",
  pending: "bg-amber-100 text-amber-700",
  interrupted: "bg-violet-100 text-violet-700",
  completed: "bg-emerald-100 text-emerald-700",
  approved: "bg-emerald-100 text-emerald-700",
  ok: "bg-emerald-100 text-emerald-700",
  failed: "bg-rose-100 text-rose-700",
  rejected: "bg-rose-100 text-rose-700",
  cancelled: "bg-slate-200 text-slate-700",
};

export function StatusBadge({ status }: { status: string }) {
  return <span className={cx("badge", tones[status] ?? "bg-slate-200 text-slate-700")}>{status}</span>;
}

export function Badge({ children, tone = "slate" }: { children: ReactNode; tone?: "slate" | "sky" | "amber" | "rose" | "emerald" | "violet" }) {
  const map = { slate: "bg-slate-200 text-slate-700", sky: "bg-sky-100 text-sky-700", amber: "bg-amber-100 text-amber-700", rose: "bg-rose-100 text-rose-700", emerald: "bg-emerald-100 text-emerald-700", violet: "bg-violet-100 text-violet-700" };
  return <span className={cx("badge", map[tone])}>{children}</span>;
}

export function PageHeader({ title, actions, children }: { title: string; actions?: ReactNode; children?: ReactNode }) {
  return (
    <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
      <div>
        <h1 className="text-lg font-semibold">{title}</h1>
        {children && <div className="mt-1 text-sm text-fg-muted">{children}</div>}
      </div>
      {actions && <div className="flex flex-wrap gap-2">{actions}</div>}
    </div>
  );
}

/** A panel. fill: takes the rest of the page's height (inside a flex column such as the Admin Dashboard main area) and
 * scrolls its body inside, so side-by-side cards line up and lists never push the page past the window. */
export function Card({ title, actions, children, className, fill }: { title?: ReactNode; actions?: ReactNode; children: ReactNode; className?: string; fill?: boolean }) {
  return (
    <section className={cx("card", fill && "flex min-h-[420px] flex-1 flex-col", className)}>
      {(title || actions) && (
        <div className="mb-3 flex shrink-0 items-center justify-between gap-2">
          <h2 className="text-sm font-semibold">{title}</h2>
          {actions}
        </div>
      )}
      {fill ? <div className="flex min-h-0 flex-1 flex-col overflow-auto">{children}</div> : children}
    </section>
  );
}

/** Micro-USD → "$0.0012" / "$1.23"; 0 = unknown (no price set) → "—" (C-34). */
export function money(micros: number | bigint): string {
  const usd = Number(micros) / 1_000_000;
  if (usd <= 0) return "—";
  return usd < 0.01 ? `$${usd.toFixed(4)}` : usd < 100 ? `$${usd.toFixed(2)}` : `$${Math.round(usd).toLocaleString("en-US")}`;
}

export function ErrorBox({ error }: { error?: string | null }) {
  if (!error) return null;
  return <div className="mb-3 rounded-md border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</div>;
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="py-8 text-center text-sm text-fg-subtle">{children}</div>;
}

export function Skeleton({ rows = 3 }: { rows?: number }) {
  return <div className="space-y-2">{Array.from({ length: rows }, (_, i) => <div key={i} className="skeleton h-6" />)}</div>;
}

export function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <label className="block">
      <span className="label">{label}</span>
      {children}
    </label>
  );
}

export function Stat({ label, value, tone }: { label: string; value: ReactNode; tone?: "danger" | "warning" | "success" }) {
  const color = tone === "danger" ? "text-danger" : tone === "warning" ? "text-warning" : tone === "success" ? "text-success" : "text-fg";
  return (
    <div className="card">
      <div className="text-xs text-fg-muted">{label}</div>
      <div className={cx("mt-1 text-2xl font-semibold", color)}>{value}</div>
    </div>
  );
}

export function Tabs<T extends string>({ tabs, value, onChange }: { tabs: { key: T; label: string }[]; value: T; onChange: (t: T) => void }) {
  return (
    <div className="mb-4 flex gap-1 border-b border-line">
      {tabs.map((t) => (
        <button key={t.key} onClick={() => onChange(t.key)}
          className={cx("-mb-px border-b-2 px-3 py-2 text-sm", value === t.key ? "border-primary text-fg" : "border-transparent text-fg-muted hover:text-fg")}>
          {t.label}
        </button>
      ))}
    </div>
  );
}

/** Right-side sheet (t-platform pattern) closed by Esc or the overlay; portalled to <body> so a transformed or
 * scrolling parent (the Chatbox sidebar) cannot trap it. */
export function Sheet({ title, onClose, children, wide, footer, subtitle }: { title: string; onClose: () => void; children: ReactNode; wide?: boolean; footer?: ReactNode; subtitle?: ReactNode }) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);
  return createPortal(
    <div className="fixed inset-0 z-50">
      <div data-state="open" className="sheet-overlay absolute inset-0 bg-black/40" onClick={onClose} />
      <div data-state="open" className={cx("sheet-panel absolute right-0 top-0 flex h-full w-full flex-col border-l border-line bg-surface", wide ? "max-w-3xl" : "max-w-lg")}>
        <div className="flex items-center justify-between border-b border-line px-4 py-3">
          <div className="min-w-0"><h2 className="truncate font-semibold">{title}</h2>{subtitle && <div className="truncate text-xs text-fg-muted">{subtitle}</div>}</div>
          <button className="btn-ghost px-2" onClick={onClose} aria-label={t("Đóng")}><X size={16} /></button>
        </div>
        <div className="flex-1 overflow-y-auto p-4">{children}</div>
        {footer && <div className="flex flex-wrap items-center justify-end gap-2 border-t border-line px-4 py-3">{footer}</div>}
      </div>
    </div>,
    document.body,
  );
}

/** Dangerous action (t-platform ConfirmDialog): states the consequence and, when `confirmText` is given, asks the
 * person to type it before the button unlocks. */
export function ConfirmDialog({ title, children, confirmText, action, busy, onConfirm, onClose }: {
  title: string; children: ReactNode; confirmText?: string; action: string; busy?: boolean; onConfirm: () => void; onClose: () => void;
}) {
  const [typed, setTyped] = useState("");
  const ok = !confirmText || typed.trim() === confirmText;
  return createPortal(
    <div className="fixed inset-0 z-[60] grid place-items-center p-4">
      <div className="absolute inset-0 bg-black/50" onClick={onClose} />
      <div role="alertdialog" aria-label={title} className="relative w-full max-w-md space-y-3 rounded-2xl border border-line bg-overlay p-5 shadow-2xl">
        <h2 className="font-semibold">{title}</h2>
        <div className="text-sm text-fg-muted">{children}</div>
        {confirmText && (
          <label className="block space-y-1 text-sm">
            <span className="text-fg-muted">{t("Gõ {text} để xác nhận", { text: confirmText })}</span>
            <input className="input mono" value={typed} onChange={(e) => setTyped(e.target.value)} autoFocus />
          </label>
        )}
        <div className="flex justify-end gap-2 pt-1">
          <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
          <button className="btn-danger" disabled={!ok || busy} onClick={onConfirm}>{action}</button>
        </div>
      </div>
    </div>,
    document.body,
  );
}

export function Json({ value }: { value: string }) {
  let text = value;
  try { text = JSON.stringify(JSON.parse(value), null, 2); } catch { /* not JSON: show as is */ }
  return <pre className="max-h-80 overflow-auto rounded-md bg-surface-2 p-2 text-xs mono">{text}</pre>;
}

export function ShortId({ id }: { id: string }) {
  return <span className="mono text-xs text-fg-muted" title={id}>{id.slice(0, 8)}</span>;
}

export function RelTime({ at }: { at?: Timestamp }) {
  if (!at) return <span className="text-fg-subtle">—</span>;
  const date = new Date(Number(at.seconds) * 1000);
  const s = Math.round((Date.now() - date.getTime()) / 1000);
  const text = s < 60 ? t("{n}s trước", { n: s }) : s < 3600 ? t("{n} phút trước", { n: Math.round(s / 60) }) : s < 86400 ? t("{n} giờ trước", { n: Math.round(s / 3600) }) : date.toLocaleString(locale());
  return <span title={date.toLocaleString(locale())}>{text}</span>;
}

/** A one-time secret (new API key): shown once with a copy button. */
export function OnceSecret({ value, onDone }: { value: string; onDone: () => void }) {
  return (
    <div className="rounded-md border border-amber-200 bg-amber-50 p-3 text-sm">
      <div className="mb-2 text-amber-800">{t("Chỉ hiện một lần — lưu lại ngay.")}</div>
      <div className="flex gap-2">
        <code className="input mono flex-1 select-all">{value}</code>
        <button className="btn-ghost" onClick={() => navigator.clipboard.writeText(value)}>{t("Chép")}</button>
        <button className="btn-primary" onClick={onDone}>{t("Xong")}</button>
      </div>
    </div>
  );
}

export { SessionProvider, useCan, useSession, useWorkspaceId, LanguageSwitch } from "./session";
export { Login } from "./Login";
export { Avatar } from "./Avatar";
export { SplitPane } from "./SplitPane";
export { t, setLanguage, getLanguage, languages, locale, I18nRoot, useLanguage, type Lang } from "./i18n";
export { Logo, LogoMark } from "./Logo";
export { DotField } from "./DotField";
export { ThemeToggle, getTheme, setTheme, useTheme, type Theme } from "./theme";

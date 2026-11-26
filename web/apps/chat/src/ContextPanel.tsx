import { useState } from "react";
import { Archive, Loader2 } from "lucide-react";
import type { Compaction, GetThreadInsightsResponse } from "@copilot/client";
import { cx, Sheet, t as tr, locale } from "@copilot/ui";
import { compact, percent, seconds, type ContextView } from "./context";

/** Ring showing how full the context is; opens the context view. */
export function ContextMeter({ view, onOpen }: { view: ContextView | null; onOpen: () => void }) {
  const share = view ? Math.min(1, view.used / view.window) : 0;
  const near = view && view.buffer > 0 && view.used >= view.window - view.buffer;
  const r = 7, c = 2 * Math.PI * r;
  return (
    <button className="btn-ghost gap-1.5 px-2 py-1 text-xs" onClick={onOpen} title={tr("Context đang dùng")} aria-label={tr("Context đang dùng")}>
      <svg width="18" height="18" viewBox="0 0 18 18" aria-hidden>
        <circle cx="9" cy="9" r={r} fill="none" stroke="var(--t-line)" strokeWidth="2.5" />
        <circle cx="9" cy="9" r={r} fill="none" stroke={near ? "var(--t-warning)" : "var(--t-primary)"} strokeWidth="2.5" strokeDasharray={`${share * c} ${c}`}
          transform="rotate(-90 9 9)" strokeLinecap="round" />
      </svg>
      <span className="tabular-nums text-fg-muted">{view ? percent(view.used, view.window) : "—"}</span>
    </button>
  );
}

/** Claude-style context view: used / window, a stacked bar and the split (system prompt, tools, summary, messages,
 * auto-compact buffer, free), the conversation's usage, and compaction (now, with instructions, and its history). */
export function ContextPanel({ view, insights, onCompact, onClose }: {
  view: ContextView | null; insights: GetThreadInsightsResponse | undefined; onCompact: (instructions: string) => Promise<void>; onClose: () => void;
}) {
  const [instructions, setInstructions] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const runs = insights?.runs ?? [];
  const totals = runs.reduce((a, r) => ({
    input: a.input + Number(r.inputTokens), output: a.output + Number(r.outputTokens), calls: a.calls + r.calls, tools: a.tools + r.toolCalls, ms: a.ms + Number(r.durationMs),
  }), { input: 0, output: 0, calls: 0, tools: 0, ms: 0 });
  const open = insights?.compactions.find((c) => c.status === "pending" || c.status === "running");
  const compactNow = async () => {
    setBusy(true); setError("");
    try { await onCompact(instructions.trim()); setInstructions(""); } catch (e) { setError(e instanceof Error ? e.message : String(e)); } finally { setBusy(false); }
  };
  return (
    <Sheet title={tr("Context")} onClose={onClose}>
      {!view ? <p className="text-sm text-fg-muted">{tr("Chưa có lượt nào trong hội thoại này.")}</p> : (
        <section className="space-y-3">
          <div className="flex items-baseline justify-between">
            <div className="text-lg font-semibold tabular-nums">{tr("{p} đã dùng", { p: percent(view.used, view.window) })}</div>
            <div className="text-sm tabular-nums text-fg-muted">{compact(view.used)} / {compact(view.window)}</div>
          </div>
          <div className="flex h-2.5 overflow-hidden rounded-full bg-surface-2" role="img" aria-label={tr("Phân bổ context")}>
            {view.parts.filter((p) => p.tokens > 0).map((p) => <div key={p.key} style={{ width: `${(p.tokens * 100) / view.window}%`, background: p.color }} />)}
            <div className="flex-1" />
            {view.buffer > 0 && <div className="ctx-buffer" style={{ width: `${(view.buffer * 100) / view.window}%` }} />}
          </div>
          <table className="w-full text-sm">
            <tbody>
              {view.parts.map((p) => <Row key={p.key} color={p.color} label={p.label} tokens={p.tokens} window={view.window} />)}
              <tr><td colSpan={3} className="h-2" /></tr>
              {view.buffer > 0 && <Row color="var(--t-fg-subtle)" label={tr("Dự phòng tự tóm tắt")} tokens={view.buffer} window={view.window} muted />}
              <Row color="var(--t-line)" label={tr("Còn trống")} tokens={view.free} window={view.window} muted />
            </tbody>
          </table>
          <p className="text-xs text-fg-subtle">
            {tr("Model {m} · cửa sổ {w} token. Số liệu từ lần gọi model gần nhất; phần tách theo ký tự của từng phần trong yêu cầu.", { m: view.model || "—", w: compact(view.window) })}
            {view.compacted && " " + tr("Đã tóm tắt: lượt sau chỉ gửi bản tóm tắt.")}
          </p>
        </section>
      )}

      <section className="mt-6 space-y-2">
        <h3 className="text-sm font-semibold">{tr("Hội thoại này")}</h3>
        <dl className="grid grid-cols-2 gap-2 text-sm">
          <Stat label={tr("Lượt")} value={runs.length.toLocaleString(locale())} />
          <Stat label={tr("Lần gọi model")} value={totals.calls.toLocaleString(locale())} />
          <Stat label={tr("Token vào")} value={compact(totals.input)} />
          <Stat label={tr("Token ra")} value={compact(totals.output)} />
          <Stat label={tr("Lần gọi tool")} value={totals.tools.toLocaleString(locale())} />
          <Stat label={tr("Thời gian model")} value={seconds(totals.ms)} />
        </dl>
      </section>

      <section className="mt-6 space-y-2">
        <h3 className="text-sm font-semibold">{tr("Tóm tắt (compact)")}</h3>
        <p className="text-xs text-fg-muted">
          {insights && insights.autoCompactPercent > 0
            ? tr("Tự tóm tắt khi một lượt dùng tới {p}% cửa sổ. Bạn cũng có thể gõ /compact trong ô nhập.", { p: insights.autoCompactPercent })
            : tr("Tự tóm tắt đang tắt. Gõ /compact trong ô nhập để tóm tắt.")}
        </p>
        <textarea className="input min-h-16 text-sm" placeholder={tr("Hướng dẫn thêm (tuỳ chọn), ví dụ: giữ nguyên các con số")} value={instructions}
          onChange={(e) => setInstructions(e.target.value)} maxLength={2000} />
        <button className="btn-primary" disabled={busy || !!open || runs.length === 0} onClick={() => void compactNow()}>
          {busy || open ? <Loader2 size={14} className="animate-spin" /> : <Archive size={14} />} {open ? tr("Đang tóm tắt…") : tr("Tóm tắt ngay")}
        </button>
        {error && <div className="text-sm text-danger">{error}</div>}
        {(insights?.compactions.length ?? 0) > 0 && (
          <ol className="space-y-2 pt-2">
            {[...insights!.compactions].reverse().map((c) => <CompactionItem key={c.id} c={c} />)}
          </ol>
        )}
      </section>
    </Sheet>
  );
}

function Row({ color, label, tokens, window, muted }: { color: string; label: string; tokens: number; window: number; muted?: boolean }) {
  return (
    <tr className={cx(muted && "text-fg-muted")}>
      <td className="py-1"><span className="mr-2 inline-block h-2.5 w-2.5 rounded-sm align-middle" style={{ background: color }} />{label}</td>
      <td className="py-1 text-right tabular-nums">{compact(tokens)}</td>
      <td className="w-16 py-1 text-right tabular-nums text-fg-muted">{percent(tokens, window)}</td>
    </tr>
  );
}

function Stat({ label, value }: { label: string; value: string }) {
  return <div className="rounded-lg border border-line px-3 py-2"><dt className="text-xs text-fg-muted">{label}</dt><dd className="font-medium tabular-nums">{value}</dd></div>;
}

export function CompactionItem({ c }: { c: Compaction }) {
  const when = c.createdAt ? new Date(Number(c.createdAt.seconds) * 1000).toLocaleString(locale()) : "";
  const state = c.status === "done" ? tr("Xong") : c.status === "failed" ? tr("Lỗi") : tr("Đang tóm tắt…");
  return (
    <li className="rounded-lg border border-line p-2 text-sm">
      <div className="flex flex-wrap items-center gap-x-2 text-xs text-fg-muted">
        <span className="font-medium text-fg">{c.trigger === "auto" ? tr("Tự động") : tr("Thủ công")}</span>
        <span>{state}</span>
        {c.status === "done" && <span className="tabular-nums">{tr("{n} tin nhắn · {a} → {b} token", { n: c.messages, a: compact(c.tokensBefore), b: compact(c.tokensAfter) })}</span>}
        <span className="ml-auto">{when}</span>
      </div>
      {c.error && <div className="mt-1 text-xs text-danger">{c.error}</div>}
      {c.summary && <details className="mt-1"><summary className="cursor-pointer text-xs text-fg-muted">{tr("Xem bản tóm tắt")}</summary>
        <div className="mt-1 max-h-60 overflow-y-auto whitespace-pre-wrap text-xs">{c.summary}</div></details>}
    </li>
  );
}

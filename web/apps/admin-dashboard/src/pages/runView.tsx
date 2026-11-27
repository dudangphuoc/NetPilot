import { useMemo } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, type RunSummary } from "@copilot/client";
import { Avatar, cx, money, RelTime, t, locale } from "@copilot/ui";

/** Status → label and dot colour a person reads (the raw status stays in the tooltip). */
export const STATUS: Record<string, { label: string; dot: string; text: string }> = {
  running: { label: "Đang chạy", dot: "bg-sky-500 animate-pulse", text: "text-sky-600" },
  suspended: { label: "Chờ duyệt", dot: "bg-amber-500", text: "text-amber-600" },
  interrupted: { label: "Bị gián đoạn", dot: "bg-violet-500", text: "text-violet-600" },
  failed: { label: "Lỗi", dot: "bg-rose-500", text: "text-rose-600" },
  completed: { label: "Xong", dot: "bg-emerald-500", text: "text-emerald-600" },
  cancelled: { label: "Đã dừng", dot: "bg-slate-400", text: "text-fg-muted" },
};
export const FILTERS = ["", "running", "suspended", "failed", "interrupted", "completed", "cancelled"];

export type Person = { name: string; email: string };

/** Members of the workspace by user id (names instead of ids in run lists). */
export function usePeople(workspaceId: string): Map<string, Person> {
  const members = useQuery({ queryKey: ["members", workspaceId], queryFn: () => api.identity.listMembers({ workspaceId }), staleTime: 60_000 });
  return useMemo(() => new Map<string, Person>((members.data?.members ?? []).map((m) => [m.userId, { name: m.name || m.email, email: m.email }])), [members.data]);
}

/** "auto" is the dynamic expert (C-28). */
export function agentName(agent: string): string {
  return agent === "auto" ? t("Chuyên gia") : agent;
}

export function duration(s: number): string {
  return s < 1 ? "<1s" : s < 60 ? `${s}s` : s < 3600 ? `${Math.floor(s / 60)}m ${s % 60}s` : `${Math.floor(s / 3600)}h ${Math.floor((s % 3600) / 60)}m`;
}

export function whoOf(r: RunSummary, person?: Person): string {
  return person?.name ?? (r.userId ? t("Người dùng khác") : t("Hệ thống"));
}

/** Columns of the run table; the narrow layout keeps the conversation and the time. */
const COLS = "grid items-center gap-x-4 grid-cols-[minmax(0,1fr)_72px] md:grid-cols-[minmax(0,1fr)_80px_72px] lg:grid-cols-[minmax(0,1fr)_140px_80px_72px] xl:grid-cols-[minmax(0,1fr)_140px_150px_80px_64px_80px]";

export function RunTableHead() {
  return (
    <div className={cx(COLS, "border-b border-line px-3 pb-2 text-[11px] font-medium uppercase tracking-wide text-fg-subtle")}>
      <span>{t("Hội thoại")}</span>
      <span className="hidden lg:block">{t("Người dùng")}</span>
      <span className="hidden xl:block">Model</span>
      <span className="hidden text-right md:block">Token</span>
      <span className="hidden text-right xl:block">{t("Thời lượng")}</span>
      <span className="text-right">{t("Cập nhật")}</span>
    </div>
  );
}

/** A session (FIX-16): the runs of one chat thread folded into one row, or a run outside a thread on its own. */
export type Session = { key: string; run: RunSummary; turns: number };

const RANK: Record<string, number> = { running: 5, suspended: 4, interrupted: 3, failed: 2 };

/** Folds runs (newest first) into sessions: totals summed, the most urgent status shown, the newest run opened. */
export function sessionsOf(runs: RunSummary[]): Session[] {
  const map = new Map<string, Session>();
  for (const r of runs) {
    const key = r.title ? `t:${r.threadId}` : `r:${r.id}`;
    const s = map.get(key);
    if (!s) { map.set(key, { key, run: r, turns: 1 }); continue; }
    const a = s.run;
    const status = (RANK[r.status] ?? 0) > (RANK[a.status] ?? 0) ? r.status : a.status;
    s.run = { ...a, status, inputTokens: a.inputTokens + r.inputTokens, outputTokens: a.outputTokens + r.outputTokens, costMicros: a.costMicros + r.costMicros,
      createdAt: r.createdAt, error: a.error || r.error } as RunSummary;
    s.turns++;
  }
  return [...map.values()];
}

/** "mcp:claude-code" → "claude-code" for runs of an MCP session (C-37). */
export function mcpApp(agent: string): string | null {
  return agent.startsWith("mcp:") ? agent.slice(4) : null;
}

/** One run as a table row: status dot, title with the question (or the error) under it, who, model, tokens, time. */
export function RunRow({ run: r, person, actions, turns = 1 }: { run: RunSummary; person?: Person; actions?: React.ReactNode; turns?: number }) {
  const st = STATUS[r.status] ?? { label: r.status, dot: "bg-slate-400", text: "text-fg-muted" };
  const app = mcpApp(r.agent);
  const title = r.title || r.question || (app ? t("Phiên MCP từ {app}", { app }) : t("Run của {agent}", { agent: agentName(r.agent) }));
  const sub = r.error || (r.title && r.question && !r.question.startsWith(r.title.replace(/…$/, "")) ? r.question : "");
  const tokens = Number(r.inputTokens + r.outputTokens);
  const secs = r.createdAt && r.updatedAt ? Number(r.updatedAt.seconds - r.createdAt.seconds) : 0;
  const who = whoOf(r, person);
  return (
    <div className={cx(COLS, "group relative rounded-lg px-3 py-2 hover:bg-surface-2")}>
      <div className="flex min-w-0 items-start gap-2.5">
        <span className={cx("mt-1.5 h-2 w-2 shrink-0 rounded-full", st.dot)} title={t(st.label)} />
        <div className="min-w-0">
          <Link to="/sessions/$runId" params={{ runId: r.id }} className="block truncate text-sm font-medium after:absolute after:inset-0" title={title}>{title}</Link>
          <div className={cx("truncate text-xs", r.error ? "text-rose-600" : "text-fg-muted")} title={sub || undefined}>
            {sub || <span className={st.text}>{t(st.label)}</span>}
            <span className="xl:hidden"> · <span className="lg:hidden">{who} · </span>{r.model || agentName(r.agent)}</span>
            {turns > 1 && <span className="ml-2 rounded bg-surface-2 px-1 text-[10px] text-fg-muted">{t("{n} lượt", { n: turns })}</span>}
            {app && <span className="ml-2 rounded bg-violet-500/15 px-1 text-[10px] text-violet-600">MCP · {app}</span>}
            {r.environment === "dev" && <span className="ml-2 rounded bg-sky-500/15 px-1 text-[10px] text-sky-600">dev</span>}
          </div>
        </div>
      </div>
      <div className="hidden min-w-0 items-center gap-2 lg:flex" title={person?.email}>
        <Avatar name={who} id={r.userId || r.id} size={20} /><span className="truncate text-sm">{who}</span>
      </div>
      <div className="hidden min-w-0 xl:block">
        <div className="truncate text-xs mono">{r.model || "—"}</div>
        <div className="truncate text-xs text-fg-subtle">{agentName(r.agent)}</div>
      </div>
      <div className="hidden text-right tabular-nums md:block">
        <div className="text-sm text-fg-muted">{tokens > 0 ? tokens.toLocaleString(locale()) : "—"}</div>
        {r.costMicros > 0n && <div className="text-xs text-fg-subtle">{money(r.costMicros)}</div>}
      </div>
      <span className="hidden text-right text-sm tabular-nums text-fg-muted xl:block">{secs > 0 ? duration(secs) : "—"}</span>
      <span className="relative text-right text-xs text-fg-muted">
        {actions ? <span className="relative z-10 hidden group-hover:inline-flex group-hover:gap-1">{actions}</span> : null}
        <span className={cx(!!actions && "group-hover:hidden")}><RelTime at={r.updatedAt} /></span>
      </span>
    </div>
  );
}

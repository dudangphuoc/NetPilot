import { useMemo } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { AlertTriangle, Bot, Clock, Coins, Cpu } from "lucide-react";
import { api, type RunSummary } from "@copilot/client";
import { Avatar, Badge, cx, RelTime, t, locale } from "@copilot/ui";

/** Status → label and colour a person reads (the raw status stays in the tooltip). */
export const STATUS: Record<string, { label: string; dot: string; tone: "sky" | "amber" | "rose" | "emerald" | "slate" | "violet" }> = {
  running: { label: "Đang chạy", dot: "bg-sky-500 animate-pulse", tone: "sky" },
  suspended: { label: "Chờ duyệt", dot: "bg-amber-500", tone: "amber" },
  interrupted: { label: "Bị gián đoạn", dot: "bg-violet-500", tone: "violet" },
  failed: { label: "Lỗi", dot: "bg-rose-500", tone: "rose" },
  completed: { label: "Xong", dot: "bg-emerald-500", tone: "emerald" },
  cancelled: { label: "Đã dừng", dot: "bg-slate-400", tone: "slate" },
};
export const FILTERS = ["", "running", "suspended", "failed", "interrupted", "completed", "cancelled"];

export type Person = { name: string; email: string };

/** Members of the workspace by user id (names instead of ids in run lists). */
export function usePeople(workspaceId: string): Map<string, Person> {
  const members = useQuery({ queryKey: ["members", workspaceId], queryFn: () => api.identity.listMembers({ workspaceId }), staleTime: 60_000 });
  return useMemo(() => new Map<string, Person>((members.data?.members ?? []).map((m) => [m.userId, { name: m.name || m.email, email: m.email }])), [members.data]);
}

/** One run as a person reads it: who asked, the thread title / question, status, agent, model, environment, tokens,
 * time, error; compact drops the second line and the meta details. */
export function RunItem({ run: r, person, onAct, compact }: { run: RunSummary; person?: Person; onAct?: (kind: "cancel" | "resume") => void; compact?: boolean }) {
  const st = STATUS[r.status] ?? { label: r.status, dot: "bg-slate-400", tone: "slate" as const };
  const headline = r.title || r.question || t("Run của {agent}", { agent: agentName(r.agent) });
  const detail = r.title && r.question && !r.question.startsWith(r.title.replace(/…$/, "")) ? r.question : "";
  const tokens = Number(r.inputTokens + r.outputTokens);
  const seconds = r.createdAt && r.updatedAt ? Number(r.updatedAt.seconds - r.createdAt.seconds) : 0;
  const who = person?.name ?? (r.userId ? t("Người dùng khác") : t("Hệ thống"));
  return (
    <li className="group relative flex gap-3 rounded-lg px-1 py-2.5 hover:bg-surface-2">
      <div className="relative mt-0.5 shrink-0">
        <Avatar name={who} id={r.userId || r.id} size={32} />
        <span className={cx("absolute -bottom-0.5 -right-0.5 h-3 w-3 rounded-full border-2 border-surface", st.dot)} title={r.status} />
      </div>
      <div className="min-w-0 flex-1">
        <div className="flex items-start gap-2">
          <Link to="/sessions/$runId" params={{ runId: r.id }} className="min-w-0 flex-1 truncate font-medium after:absolute after:inset-0" title={headline}>{headline}</Link>
          <Badge tone={st.tone}>{t(st.label)}</Badge>
        </div>
        {!compact && detail && <div className="truncate text-sm text-fg-muted" title={detail}>{detail}</div>}
        {r.error && <div className="mt-0.5 flex items-center gap-1 truncate text-xs text-rose-600" title={r.error}><AlertTriangle size={12} className="shrink-0" />{r.error}</div>}
        <div className="mt-1 flex flex-wrap items-center gap-x-3 gap-y-0.5 text-xs text-fg-muted">
          <span title={person?.email}>{who}</span>
          <span className="inline-flex items-center gap-1"><Bot size={12} />{agentName(r.agent)}{r.agentVersion > 0 && <span className="text-fg-subtle">v{r.agentVersion}</span>}</span>
          {!compact && r.model && <span className="inline-flex items-center gap-1 mono"><Cpu size={12} />{r.model}</span>}
          <Badge tone={r.environment === "dev" ? "sky" : "slate"}>{r.environment || "prod"}</Badge>
          {tokens > 0 && <span className="inline-flex items-center gap-1 tabular-nums"><Coins size={12} />{tokens.toLocaleString(locale())} token</span>}
          {seconds > 0 && <span className="inline-flex items-center gap-1 tabular-nums"><Clock size={12} />{duration(seconds)}</span>}
          <span className="ml-auto"><RelTime at={r.updatedAt} /></span>
        </div>
      </div>
      {onAct && (r.status === "running" || r.status === "suspended" || r.status === "interrupted") && (
        <div className="relative z-10 flex shrink-0 items-start gap-1">
          <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => onAct("cancel")}>{t("Dừng")}</button>
          {r.status === "interrupted" && <button className="btn-primary px-2 py-0.5 text-xs" onClick={() => onAct("resume")}>{t("Chạy tiếp")}</button>}
        </div>
      )}
    </li>
  );
}

/** "auto" is the dynamic expert (C-28). */
export function agentName(agent: string): string {
  return agent === "auto" ? t("Chuyên gia") : agent;
}

export function duration(s: number): string {
  return s < 60 ? `${s}s` : s < 3600 ? `${Math.floor(s / 60)}m ${s % 60}s` : `${Math.floor(s / 3600)}h ${Math.floor((s % 3600) / 60)}m`;
}


import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Search } from "lucide-react";
import { api, errorMessage, type RunSummary } from "@copilot/client";
import { Card, cx, Empty, ErrorBox, PageHeader, Skeleton, t, locale, useWorkspaceId } from "@copilot/ui";
import { FILTERS, RunRow, RunTableHead, sessionsOf, STATUS, usePeople, type Session } from "./runView";

/** S-02: what happened in the workspace as a calm table, one row per session (FIX-16: a chat thread with all its turns,
 * an MCP session, or a run outside a thread) — who, model, tokens, time — grouped by day, live through WatchRuns. */
export function Sessions() {
  const ws = useWorkspaceId();
  const [status, setStatus] = useState("");
  const [env, setEnv] = useState("");
  const [search, setSearch] = useState("");
  const queries = useQueryClient();
  const runs = useLiveRuns(ws, "");
  const people = usePeople(ws);
  const act = useMutation({
    mutationFn: async ({ id, kind }: { id: string; kind: "cancel" | "resume" }) => { if (kind === "cancel") await api.runs.cancelRun({ runId: id }); else await api.runs.resumeRun({ runId: id }); },
    onSettled: () => queries.invalidateQueries({ queryKey: ["runs", ws] }),
  });
  const all = sessionsOf(runs.data.runs.filter((r) => !env || r.environment === env));
  const count = (f: string) => (f ? all.filter((s) => s.run.status === f).length : all.length);
  const q = search.trim().toLowerCase();
  const list = all.filter(({ run: r }) => (!status || r.status === status) && (!q || [r.title, r.question, r.agent, r.model, r.error, people.get(r.userId)?.name, people.get(r.userId)?.email, r.id]
    .some((v) => v?.toLowerCase().includes(q))));
  return (
    <>
      <PageHeader title="Sessions">{t("Các phiên của workspace (hội thoại, phiên MCP, run lẻ), cập nhật trực tiếp.")}</PageHeader>
      <div className="mb-3 flex shrink-0 flex-wrap items-center justify-between gap-3 border-b border-line">
        <nav className="-mb-px flex flex-wrap gap-4 text-sm" aria-label={t("Trạng thái")}>
          {FILTERS.filter((f) => !f || count(f) > 0 || f === status).map((f) => (
            <button key={f} onClick={() => setStatus(f)} className={cx("border-b-2 pb-2", status === f ? "border-primary text-fg" : "border-transparent text-fg-muted hover:text-fg")}>
              {f ? t(STATUS[f].label) : t("Tất cả")} <span className="text-xs tabular-nums text-fg-subtle">{count(f)}</span>
            </button>
          ))}
        </nav>
        <div className="mb-2 flex items-center gap-2">
          <select className="input h-8 w-36 py-0 text-sm" value={env} onChange={(e) => setEnv(e.target.value)} aria-label={t("Môi trường")}>
            <option value="">{t("Mọi môi trường")}</option><option value="prod">prod</option><option value="dev">dev</option>
          </select>
          <div className="relative w-64">
            <Search size={14} className="absolute left-2.5 top-2 text-fg-subtle" />
            <input className="input h-8 py-0 pl-8 text-sm" placeholder={t("Tìm câu hỏi, người dùng, model…")} value={search} onChange={(e) => setSearch(e.target.value)} />
          </div>
        </div>
      </div>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : act.error ? errorMessage(act.error) : null} />
      <Card fill className="!p-0">
        <div className="shrink-0 pt-3"><RunTableHead /></div>
        <div className="min-h-0 flex-1 overflow-y-auto px-1 pb-2">
          {runs.isLoading ? <div className="p-3"><Skeleton rows={6} /></div> : list.length === 0 ? <Empty>{search || status || env ? t("Không có run khớp bộ lọc.") : t("Chưa có run.")}</Empty>
            : groupByDay(list).map(([day, items]) => (
              <section key={day}>
                <h3 className="sticky top-0 z-20 bg-surface px-3 pb-1 pt-3 text-xs font-medium text-fg-subtle">{day}</h3>
                {items.map(({ key, run: r, turns }) => (
                  <RunRow key={key} run={r} turns={turns} person={people.get(r.userId)} actions={(r.status === "running" || r.status === "suspended" || r.status === "interrupted") ? <>
                    <button className="rounded px-1.5 text-xs text-rose-600 hover:bg-rose-500/10" onClick={() => act.mutate({ id: r.id, kind: "cancel" })}>{t("Dừng")}</button>
                    {r.status === "interrupted" && <button className="rounded px-1.5 text-xs text-primary hover:bg-primary/10" onClick={() => act.mutate({ id: r.id, kind: "resume" })}>{t("Chạy tiếp")}</button>}
                  </> : undefined} />
                ))}
              </section>
            ))}
        </div>
      </Card>
    </>
  );
}

const ACTIVE = new Set(["running", "suspended", "interrupted"]);

/** Sessions still being handled (running, waiting for approval, interrupted) first, then the rest by day. */
function groupByDay(sessions: Session[]): [string, Session[]][] {
  const today = new Date(); today.setHours(0, 0, 0, 0);
  const label = (r: RunSummary) => {
    const d = new Date(Number(r.updatedAt?.seconds ?? 0n) * 1000); d.setHours(0, 0, 0, 0);
    const diff = Math.round((today.getTime() - d.getTime()) / 86_400_000);
    return diff === 0 ? t("Hôm nay") : diff === 1 ? t("Hôm qua") : d.toLocaleDateString(locale(), { weekday: "long", day: "numeric", month: "long" });
  };
  const groups = new Map<string, Session[]>();
  const active = sessions.filter((s) => ACTIVE.has(s.run.status));
  if (active.length > 0) groups.set(t("Đang xử lý"), active);
  for (const s of sessions) { if (ACTIVE.has(s.run.status)) continue; const k = label(s.run); groups.set(k, [...(groups.get(k) ?? []), s]); }
  return [...groups.entries()];
}

/** The run list kept current by the WatchRuns stream (reconnects every 5 s after an error). */
function useLiveRuns(workspaceId: string, status: string) {
  const [map, setMap] = useState<Map<string, RunSummary>>(new Map());
  const [error, setError] = useState<unknown>(null);
  const [loaded, setLoaded] = useState(false);
  useEffect(() => {
    const abort = new AbortController();
    setMap(new Map()); setLoaded(false);
    const loop = async () => {
      while (!abort.signal.aborted) {
        try {
          for await (const item of api.runs.watchRuns({ workspaceId, status, limit: 200 }, { signal: abort.signal })) {
            const r = item.run; if (!r) continue;
            setError(null); setLoaded(true);
            setMap((m) => new Map(m).set(r.id, r));
          }
        } catch (e) { if (abort.signal.aborted) return; setError(e); }
        await new Promise((r) => setTimeout(r, 5000));
      }
    };
    void loop();
    const done = setTimeout(() => setLoaded(true), 3000);
    return () => { abort.abort(); clearTimeout(done); };
  }, [workspaceId, status]);
  const list = [...map.values()].filter((r) => !status || r.status === status)
    .sort((a, b) => Number(b.createdAt?.seconds ?? 0) - Number(a.createdAt?.seconds ?? 0));
  return { data: { runs: list }, error, isLoading: !loaded };
}


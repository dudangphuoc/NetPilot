import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Search } from "lucide-react";
import { api, errorMessage, type RunSummary } from "@copilot/client";
import { Card, cx, Empty, ErrorBox, PageHeader, Skeleton, t, locale } from "@copilot/ui";
import { FILTERS, RunItem, STATUS, usePeople } from "./runView";
import { useWorkspaceId } from "@copilot/ui";

/** S-02: what happened in the workspace, readable without ids — who asked what, which agent and model answered, how it
 * went (status, error), cost and time; live through WatchRuns; grouped by day; stop / resume in place. */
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
  const all = runs.data.runs.filter((r) => !env || r.environment === env);
  const counts = new Map<string, number>(FILTERS.map((f) => [f, f ? all.filter((r) => r.status === f).length : all.length]));
  const q = search.trim().toLowerCase();
  const list = all.filter((r) => (!status || r.status === status) && (!q || [r.title, r.question, r.agent, r.model, r.error, people.get(r.userId)?.name, people.get(r.userId)?.email, r.id]
    .some((v) => v?.toLowerCase().includes(q))));
  const days = groupByDay(list);
  return (
    <>
      <PageHeader title="Sessions">{t("Ai đã hỏi gì, agent và model nào trả lời, kết quả, token và thời gian — cập nhật trực tiếp.")}</PageHeader>
      <div className="mb-3 flex shrink-0 flex-wrap items-center gap-2">
        <div className="flex flex-wrap gap-1 rounded-lg border border-line bg-surface p-1">
          {FILTERS.map((f) => (
            <button key={f} onClick={() => setStatus(f)} className={cx("flex items-center gap-1.5 rounded-md px-2.5 py-1 text-xs", status === f ? "bg-surface-2 text-fg" : "text-fg-muted hover:text-fg")}>
              {f && <span className={cx("h-2 w-2 rounded-full", STATUS[f].dot)} />}{f ? t(STATUS[f].label) : t("Tất cả")}
              <span className="tabular-nums text-fg-subtle">{counts.get(f) ?? 0}</span>
            </button>
          ))}
        </div>
        <select className="input w-36" value={env} onChange={(e) => setEnv(e.target.value)} aria-label={t("Môi trường")}>
          <option value="">{t("Mọi môi trường")}</option><option value="prod">prod</option><option value="dev">dev</option>
        </select>
        <div className="relative min-w-56 flex-1">
          <Search size={14} className="absolute left-2.5 top-2.5 text-fg-subtle" />
          <input className="input pl-8" placeholder={t("Tìm theo câu hỏi, tiêu đề, người dùng, agent, model, lỗi")} value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
      </div>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : act.error ? errorMessage(act.error) : null} />
      <Card fill>
        {runs.isLoading ? <Skeleton rows={6} /> : list.length === 0 ? <Empty>{search || status || env ? t("Không có run khớp bộ lọc.") : t("Chưa có run.")}</Empty> : (
          <div>
            {days.map(([day, items]) => (
              <section key={day} className="mb-3">
                <h3 className="sticky top-0 z-10 bg-surface px-1 py-1 text-[11px] font-semibold uppercase tracking-wide text-fg-subtle">{day}</h3>
                <ul className="divide-y divide-line">
                  {items.map((r) => <RunItem key={r.id} run={r} person={people.get(r.userId)} onAct={(kind) => act.mutate({ id: r.id, kind })} />)}
                </ul>
              </section>
            ))}
          </div>
        )}
      </Card>
    </>
  );
}

function groupByDay(runs: RunSummary[]): [string, RunSummary[]][] {
  const today = new Date(); today.setHours(0, 0, 0, 0);
  const label = (r: RunSummary) => {
    const d = new Date(Number(r.createdAt?.seconds ?? 0n) * 1000); d.setHours(0, 0, 0, 0);
    const diff = Math.round((today.getTime() - d.getTime()) / 86_400_000);
    return diff === 0 ? t("Hôm nay") : diff === 1 ? t("Hôm qua") : d.toLocaleDateString(locale(), { weekday: "long", day: "numeric", month: "long" });
  };
  const groups = new Map<string, RunSummary[]>();
  for (const r of runs) { const k = label(r); groups.set(k, [...(groups.get(k) ?? []), r]); }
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


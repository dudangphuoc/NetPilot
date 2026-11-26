import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, errorMessage, type RunSummary } from "@copilot/client";
import { Card, Empty, ErrorBox, PageHeader, RelTime, ShortId, Skeleton, StatusBadge, t, locale } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

const statuses = ["", "running", "suspended", "interrupted", "completed", "failed", "cancelled"];

/** S-02: runs of the workspace, live through WatchRuns (the server pushes every change); stop / resume. */
export function Sessions() {
  const ws = useWorkspaceId();
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");
  const queries = useQueryClient();
  const runs = useLiveRuns(ws, status);
  const act = useMutation({
    mutationFn: async ({ id, kind }: { id: string; kind: "cancel" | "resume" }) => { if (kind === "cancel") await api.runs.cancelRun({ runId: id }); else await api.runs.resumeRun({ runId: id }); },
    onSettled: () => queries.invalidateQueries({ queryKey: ["runs", ws] }),
  });
  const list = (runs.data?.runs ?? []).filter((r) => !search || r.id.includes(search) || r.userId.includes(search) || r.agent.includes(search));
  return (
    <>
      <PageHeader title="Sessions">{t("Run trong workspace, cập nhật trực tiếp (WatchRuns).")}</PageHeader>
      <div className="mb-3 flex gap-2">
        <select className="input max-w-48" value={status} onChange={(e) => setStatus(e.target.value)}>
          {statuses.map((s) => <option key={s} value={s}>{s || t("mọi trạng thái")}</option>)}
        </select>
        <input className="input max-w-72" placeholder={t("Tìm theo run id, user id, agent")} value={search} onChange={(e) => setSearch(e.target.value)} />
      </div>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : act.error ? errorMessage(act.error) : null} />
      <Card>
        {runs.isLoading ? <Skeleton rows={6} /> : list.length === 0 ? <Empty>{t("Chưa có run.")}</Empty> : (
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-muted">
              <tr><th className="pb-2">Run</th><th>Agent</th><th>{t("Trạng thái")}</th><th>{t("Người dùng")}</th><th className="text-right">Token</th><th className="text-right">{t("Cập nhật")}</th><th /></tr>
            </thead>
            <tbody>
              {list.map((r) => (
                <tr key={r.id} className="border-t border-line">
                  <td className="py-1.5"><Link to="/sessions/$runId" params={{ runId: r.id }}><ShortId id={r.id} /></Link></td>
                  <td>{r.agent}@{r.agentVersion}</td>
                  <td><StatusBadge status={r.status} /></td>
                  <td><ShortId id={r.userId} /></td>
                  <td className="text-right tabular-nums">{Number(r.inputTokens + r.outputTokens).toLocaleString(locale())}</td>
                  <td className="text-right text-fg-muted"><RelTime at={r.updatedAt} /></td>
                  <td className="text-right">
                    {(r.status === "running" || r.status === "suspended" || r.status === "interrupted") &&
                      <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => act.mutate({ id: r.id, kind: "cancel" })}>{t("Dừng")}</button>}
                    {r.status === "interrupted" && <button className="btn-primary ml-1 px-2 py-0.5 text-xs" onClick={() => act.mutate({ id: r.id, kind: "resume" })}>{t("Chạy tiếp")}</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
    </>
  );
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


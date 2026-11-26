import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, PageHeader, RelTime, ShortId, Skeleton, StatusBadge } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

const statuses = ["", "running", "suspended", "interrupted", "completed", "failed", "cancelled"];

/** S-02: runs of the workspace, refreshed every 3 s; stop / resume. */
export function Sessions() {
  const ws = useWorkspaceId();
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");
  const queries = useQueryClient();
  const runs = useQuery({ queryKey: ["runs", ws, status], queryFn: () => api.runs.listRuns({ workspaceId: ws, status, limit: 200 }), refetchInterval: 3000 });
  const act = useMutation({
    mutationFn: async ({ id, kind }: { id: string; kind: "cancel" | "resume" }) => { if (kind === "cancel") await api.runs.cancelRun({ runId: id }); else await api.runs.resumeRun({ runId: id }); },
    onSettled: () => queries.invalidateQueries({ queryKey: ["runs", ws] }),
  });
  const list = (runs.data?.runs ?? []).filter((r) => !search || r.id.includes(search) || r.userId.includes(search) || r.agent.includes(search));
  return (
    <>
      <PageHeader title="Sessions">Run trong workspace, tự làm mới mỗi 3 giây.</PageHeader>
      <div className="mb-3 flex gap-2">
        <select className="input max-w-48" value={status} onChange={(e) => setStatus(e.target.value)}>
          {statuses.map((s) => <option key={s} value={s}>{s || "mọi trạng thái"}</option>)}
        </select>
        <input className="input max-w-72" placeholder="Tìm theo run id, user id, agent" value={search} onChange={(e) => setSearch(e.target.value)} />
      </div>
      <ErrorBox error={runs.error ? errorMessage(runs.error) : act.error ? errorMessage(act.error) : null} />
      <Card>
        {runs.isLoading ? <Skeleton rows={6} /> : list.length === 0 ? <Empty>Chưa có run.</Empty> : (
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-muted">
              <tr><th className="pb-2">Run</th><th>Agent</th><th>Trạng thái</th><th>Người dùng</th><th className="text-right">Token</th><th className="text-right">Cập nhật</th><th /></tr>
            </thead>
            <tbody>
              {list.map((r) => (
                <tr key={r.id} className="border-t border-line">
                  <td className="py-1.5"><Link to="/sessions/$runId" params={{ runId: r.id }}><ShortId id={r.id} /></Link></td>
                  <td>{r.agent}@{r.agentVersion}</td>
                  <td><StatusBadge status={r.status} /></td>
                  <td><ShortId id={r.userId} /></td>
                  <td className="text-right tabular-nums">{Number(r.inputTokens + r.outputTokens).toLocaleString("vi-VN")}</td>
                  <td className="text-right text-fg-muted"><RelTime at={r.updatedAt} /></td>
                  <td className="text-right">
                    {(r.status === "running" || r.status === "suspended" || r.status === "interrupted") &&
                      <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => act.mutate({ id: r.id, kind: "cancel" })}>Dừng</button>}
                    {r.status === "interrupted" && <button className="btn-primary ml-1 px-2 py-0.5 text-xs" onClick={() => act.mutate({ id: r.id, kind: "resume" })}>Chạy tiếp</button>}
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

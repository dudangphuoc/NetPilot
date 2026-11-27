import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, Json, PageHeader, RelTime, ShortId, Skeleton, t } from "@copilot/ui";
import { useWorkspaceId } from "@copilot/ui";

/** S-17: audit log of the workspace (policy changes, approvals, governed tool calls, kill switch). */
export function Audit() {
  const ws = useWorkspaceId();
  const [filter, setFilter] = useState("");
  const [open, setOpen] = useState<string | null>(null);
  const q = useQuery({ queryKey: ["audit", ws], queryFn: () => api.governance.listAudit({ workspaceId: ws, limit: 500 }), refetchInterval: 10000 });
  const rows = (q.data?.entries ?? []).filter((a) => !filter || a.action.includes(filter) || a.target.includes(filter));
  return (
    <>
      <PageHeader title="Audit" />
      <input className="input mb-3 max-w-72" placeholder={t("Lọc theo hành động / đối tượng")} value={filter} onChange={(e) => setFilter(e.target.value)} />
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      <Card>
        {q.isLoading ? <Skeleton rows={6} /> : rows.length === 0 ? <Empty>{t("Chưa có bản ghi audit.")}</Empty> : (
          <table className="w-full text-sm"><tbody>
            {rows.map((a) => (
              <tr key={a.id} className="cursor-pointer border-t border-line align-top hover:bg-surface-2" onClick={() => setOpen(open === a.id ? null : a.id)}>
                <td className="py-1.5 whitespace-nowrap text-fg-muted"><RelTime at={a.at} /></td>
                <td className="mono">{a.action}</td><td className="mono">{a.target}</td><td><ShortId id={a.actor} /></td>
                <td className="w-1/3">{open === a.id && <Json value={a.detailJson} />}</td>
              </tr>
            ))}
          </tbody></table>
        )}
      </Card>
    </>
  );
}

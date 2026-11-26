import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, money, PageHeader, Skeleton, Stat, t, locale } from "@copilot/ui";
import { usePeople } from "./runView";
import { useWorkspaceId } from "@copilot/ui";

/** S-16: runs and tokens per day, agent and user (from the run records). */
export function Usage() {
  const ws = useWorkspaceId();
  const [days, setDays] = useState(7);
  const usage = useQuery({ queryKey: ["usage", ws, days], queryFn: () => api.runs.getUsage({ workspaceId: ws, days }) });
  const rows = usage.data?.rows ?? [];
  const people = usePeople(ws);
  const sum = (f: (r: (typeof rows)[number]) => number) => rows.reduce((n, r) => n + f(r), 0);
  const byAgent = Object.entries(rows.reduce<Record<string, number>>((m, r) => ({ ...m, [r.agent]: (m[r.agent] ?? 0) + Number(r.inputTokens + r.outputTokens) }), {}))
    .sort((a, b) => b[1] - a[1]);
  return (
    <>
      <PageHeader title="Usage" actions={<select className="input w-auto" value={days} onChange={(e) => setDays(Number(e.target.value))}>
        {[1, 7, 30, 90].map((d) => <option key={d} value={d}>{t("{n} ngày", { n: d })}</option>)}</select>}>{t("Run, token và chi phí theo ngày, agent, người dùng.")}</PageHeader>
      <ErrorBox error={usage.error ? errorMessage(usage.error) : null} />
      <div className="mb-4 grid gap-3 sm:grid-cols-5">
        <Stat label="Run" value={sum((r) => r.runs)} />
        <Stat label={t("Lỗi")} value={sum((r) => r.failed)} tone={sum((r) => r.failed) ? "danger" : undefined} />
        <Stat label={t("Token vào")} value={sum((r) => Number(r.inputTokens)).toLocaleString(locale())} />
        <Stat label={t("Token ra")} value={sum((r) => Number(r.outputTokens)).toLocaleString(locale())} />
        <Stat label={t("Chi phí")} value={money(sum((r) => Number(r.costMicros)))} />
      </div>
      {byAgent.length > 0 && (
        <Card title={t("Token theo agent")} className="mb-4">
          {byAgent.map(([agent, tokens]) => (
            <div key={agent} className="mb-1 flex items-center gap-2 text-sm">
              <span className="w-28 truncate mono">{agent}</span>
              <div className="h-2 flex-1 rounded bg-surface-2"><div className="h-2 rounded bg-sky-500" style={{ width: `${(tokens / byAgent[0][1]) * 100}%` }} /></div>
              <span className="w-24 text-right text-xs text-fg-muted">{tokens.toLocaleString(locale())}</span>
            </div>
          ))}
        </Card>
      )}
      <Card fill title={t("Chi tiết")}>
        {usage.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa có run trong khoảng này.")}</Empty> : (
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-muted"><tr><th>{t("Ngày")}</th><th>Agent</th><th>{t("Người dùng")}</th><th className="text-right">Run</th><th className="text-right">{t("Lỗi")}</th><th className="text-right">{t("Token vào / ra")}</th><th className="text-right">{t("Chi phí")}</th></tr></thead>
            <tbody>{rows.map((r, i) => (
              <tr key={i} className="border-t border-line">
                <td className="py-1">{r.day ? new Date(Number(r.day.seconds) * 1000).toLocaleDateString(locale()) : ""}</td>
                <td className="mono">{r.agent}</td><td>{r.userId ? (people.get(r.userId)?.name ?? t("Người dùng khác")) : "—"}</td>
                <td className="text-right">{r.runs}</td><td className="text-right">{r.failed || ""}</td>
                <td className="text-right mono text-xs">{Number(r.inputTokens).toLocaleString(locale())} / {Number(r.outputTokens).toLocaleString(locale())}</td>
                <td className="text-right tabular-nums">{money(r.costMicros)}</td>
              </tr>
            ))}</tbody>
          </table>
        )}
      </Card>
    </>
  );
}

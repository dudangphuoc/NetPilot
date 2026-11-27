import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage, type UsageRow } from "@copilot/client";
import { Avatar, Card, cx, Empty, ErrorBox, locale, money, PageHeader, Skeleton, Stat, t, useCan, useWorkspaceId } from "@copilot/ui";
import { agentName, usePeople } from "./runView";

type Totals = { runs: number; failed: number; tokens: number; cost: number };
const add = (a: Totals, r: UsageRow): Totals =>
  ({ runs: a.runs + r.runs, failed: a.failed + r.failed, tokens: a.tokens + Number(r.inputTokens + r.outputTokens), cost: a.cost + Number(r.costMicros) });
const zero: Totals = { runs: 0, failed: 0, tokens: 0, cost: 0 };

/** S-16 / C-42: runs, tokens and cost of this workspace — everyone's with usage.read (by person, by agent, by day),
 * otherwise only the caller's own. */
export function Usage() {
  const ws = useWorkspaceId();
  const can = useCan();
  const [days, setDays] = useState(30);
  const [mine, setMine] = useState(false);
  const usage = useQuery({ queryKey: ["usage", ws, days, mine], queryFn: () => api.runs.getUsage({ workspaceId: ws, days, mine }) });
  const people = usePeople(ws);
  const rows = usage.data?.rows ?? [];
  const wide = usage.data?.workspaceWide ?? false;
  const total = rows.reduce(add, zero);
  const group = (key: (r: UsageRow) => string) =>
    [...rows.reduce((m, r) => m.set(key(r), add(m.get(key(r)) ?? zero, r)), new Map<string, Totals>())].sort((a, b) => b[1].cost - a[1].cost || b[1].tokens - a[1].tokens);
  const byPerson = group((r) => r.userId);
  const byAgent = group((r) => r.agent);
  const byDay = group((r) => (r.day ? new Date(Number(r.day.seconds) * 1000).toISOString().slice(0, 10) : "")).sort((a, b) => a[0].localeCompare(b[0]));
  const maxDay = Math.max(1, ...byDay.map(([, v]) => v.tokens));
  const name = (id: string) => (id ? people.get(id)?.name ?? t("Người dùng khác") : t("Hệ thống"));
  return (
    <>
      <PageHeader title="Usage" actions={<div className="flex items-center gap-2">
        {can("usage.read") && (
          <div className="flex rounded-lg border border-line p-0.5 text-sm">
            {[false, true].map((m) => <button key={String(m)} onClick={() => setMine(m)} className={cx("rounded-md px-3 py-1", mine === m ? "bg-surface-2 text-fg" : "text-fg-muted")}>{m ? t("Của tôi") : t("Cả workspace")}</button>)}
          </div>
        )}
        <select className="input w-auto" value={days} onChange={(e) => setDays(Number(e.target.value))}>{[7, 30, 90].map((d) => <option key={d} value={d}>{t("{n} ngày", { n: d })}</option>)}</select>
      </div>}>
        {wide ? t("Toàn bộ workspace: theo người, agent và ngày.") : t("Chỉ các lượt chạy của bạn trong workspace này.")}
      </PageHeader>
      <ErrorBox error={usage.error ? errorMessage(usage.error) : null} />
      <div className="mb-4 grid gap-3 sm:grid-cols-4">
        <Stat label={t("Lượt chạy")} value={total.runs.toLocaleString(locale())} />
        <Stat label={t("Lỗi")} value={total.failed} tone={total.failed ? "danger" : undefined} />
        <Stat label="Token" value={total.tokens.toLocaleString(locale())} />
        <Stat label={t("Chi phí")} value={money(total.cost)} />
      </div>
      {usage.isLoading ? <Card><Skeleton rows={5} /></Card> : rows.length === 0 ? <Card><Empty>{t("Chưa có lượt chạy trong khoảng này.")}</Empty></Card> : <>
        <Card title={t("Theo ngày (token)")} className="mb-4">
          <div className="flex h-28 items-end gap-1">
            {byDay.map(([d, v]) => <div key={d} title={`${d}: ${v.tokens.toLocaleString(locale())} token · ${money(v.cost)}`} className="flex-1 rounded-t bg-gradient-to-t from-violet-700 to-violet-400" style={{ height: `${Math.max(3, (v.tokens / maxDay) * 100)}%` }} />)}
          </div>
          <div className="mt-1 flex justify-between text-[11px] text-fg-subtle"><span>{byDay[0]?.[0]}</span><span>{byDay.at(-1)?.[0]}</span></div>
        </Card>
        <div className="grid items-start gap-4 lg:grid-cols-2">
          {wide && (
            <Card title={t("Theo người ({n})", { n: byPerson.length })}>
              <Table head={[t("Người dùng"), t("Lượt"), "Token", t("Chi phí")]} rows={byPerson.map(([id, v]) => [
                <span key="n" className="flex items-center gap-2"><Avatar name={name(id)} id={id || "system"} size={20} /><span className="truncate">{name(id)}</span></span>, v.runs, v.tokens.toLocaleString(locale()), money(v.cost)])} />
            </Card>
          )}
          <Card title={t("Theo agent ({n})", { n: byAgent.length })}>
            <Table head={["Agent", t("Lượt"), "Token", t("Chi phí")]} rows={byAgent.map(([a, v]) => [<span key="a" className="mono">{agentName(a)}</span>, v.runs, v.tokens.toLocaleString(locale()), money(v.cost)])} />
          </Card>
        </div>
      </>}
    </>
  );
}

function Table({ head, rows }: { head: string[]; rows: React.ReactNode[][] }) {
  return (
    <table className="w-full text-sm">
      <thead><tr className="text-left text-[11px] uppercase tracking-wide text-fg-subtle">{head.map((h, i) => <th key={h} className={cx("pb-2 font-medium", i > 0 && "text-right")}>{h}</th>)}</tr></thead>
      <tbody>{rows.map((r, i) => <tr key={i} className="border-t border-line/60">{r.map((c, j) => <td key={j} className={cx("py-1.5", j > 0 && "text-right tabular-nums")}>{c}</td>)}</tr>)}</tbody>
    </table>
  );
}

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { Badge, Card, Empty, Skeleton, t, Tabs } from "@copilot/ui";
import { Markdown } from "../Markdown";
import { day, publicGet, publicPath, type PublicInsightsData, type PublicItemData, type PublicProjectData, type PublicReportData, type PublicViewData } from "./publicApi";
import { PublicError, PublicFrame } from "./PublicFrame";

type Tab = "items" | "insights" | "reports";

export function PublicProject({ slug }: { slug: string }) {
  const project = useQuery({ queryKey: ["public", slug], queryFn: () => publicGet<PublicProjectData>(slug), retry: false });
  const [tab, setTab] = useState<Tab>("items");
  const p = project.data;
  const title = p ? <><span className="mono mr-2 text-xs text-fg-subtle">{p.key}</span>{p.name}</> : t("Project công khai");
  return (
    <PublicFrame title={title}>
      <PublicError error={project.error} />
      {project.isLoading ? <Skeleton rows={4} /> : p && <>
        {(p.short_description || p.readme) && (
          <Card>
            {p.short_description && <div className="text-sm text-fg-muted">{p.short_description}</div>}
            {p.readme && <Markdown text={p.readme} />}
          </Card>
        )}
        <Tabs<Tab> value={tab} onChange={setTab} tabs={[{ key: "items", label: t("Task") }, { key: "insights", label: "Insights" }, { key: "reports", label: t("Báo cáo") }]} />
        {tab === "items" && <Items slug={slug} />}
        {tab === "insights" && <Insights slug={slug} />}
        {tab === "reports" && <Reports slug={slug} />}
      </>}
    </PublicFrame>
  );
}

function Items({ slug }: { slug: string }) {
  const views = useQuery({ queryKey: ["public", slug, "views"], queryFn: () => publicGet<PublicViewData[]>(slug, "/views"), retry: false });
  const items = useQuery({ queryKey: ["public", slug, "items"], queryFn: () => publicGet<PublicItemData[]>(slug, "/items"), retry: false });
  const [view, setView] = useState(0);
  const rows = items.data ?? [];
  const names = views.data ?? [];
  const fields = [...new Set(rows.flatMap((r) => Object.keys(r.fields)))];
  return (
    <Card title={names.length > 1 ? (
      <span className="flex flex-wrap gap-1">
        {names.map((v, i) => <button key={`${v.name}-${i}`} className={i === view ? "btn-primary px-2 py-0.5 text-xs" : "btn-ghost px-2 py-0.5 text-xs"} onClick={() => setView(i)}>{v.name}</button>)}
      </span>
    ) : names[0]?.name ?? t("Task")}>
      <PublicError error={items.error ?? views.error} />
      {items.isLoading ? <Skeleton rows={5} /> : rows.length === 0 ? <Empty>{t("Chưa có task.")}</Empty> : (
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-subtle">
              <tr><th className="py-1 pr-3">#</th><th className="pr-3">{t("Tiêu đề")}</th><th className="pr-3">{t("Trạng thái")}</th><th className="pr-3">{t("Người làm")}</th>
                {fields.map((f) => <th key={f} className="pr-3">{f}</th>)}<th>{t("Cập nhật")}</th></tr>
            </thead>
            <tbody>
              {rows.map((r) => (
                <tr key={r.number} className="border-t border-line align-top">
                  <td className="mono py-1.5 pr-3 text-xs text-fg-subtle">{r.number}</td>
                  <td className="pr-3"><Link to="/public/$slug/i/$number" params={{ slug, number: String(r.number) }} className="hover:underline">{r.title}</Link></td>
                  <td className="pr-3">{r.closed ? <Badge tone="emerald">{r.status}</Badge> : <Badge>{r.status}</Badge>}</td>
                  <td className="pr-3 text-fg-muted">{r.assignee ?? ""}</td>
                  {fields.map((f) => <td key={f} className="pr-3 text-fg-muted">{r.fields[f] ?? ""}</td>)}
                  <td className="text-xs text-fg-subtle">{day(r.updated_at)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  );
}

function Insights({ slug }: { slug: string }) {
  const data = useQuery({ queryKey: ["public", slug, "insights"], queryFn: () => publicGet<PublicInsightsData>(slug, "/insights"), retry: false });
  const d = data.data;
  const last = d?.burnup.at(-1);
  return <>
    <PublicError error={data.error} />
    {data.isLoading ? <Skeleton rows={3} /> : d && <>
      <div className="grid grid-cols-[repeat(auto-fill,minmax(16rem,1fr))] gap-3">
        <Card title={t("Phạm vi")}><div className="text-2xl font-semibold">{last?.scope ?? 0}</div></Card>
        <Card title={t("Xong")}><div className="text-2xl font-semibold">{last?.done ?? 0}</div></Card>
      </div>
      <Card title={t("Phân bổ")}>
        {d.breakdown.length === 0 ? <Empty>{t("Chưa có dữ liệu.")}</Empty> : (
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-fg-subtle"><tr><th className="py-1">{t("Nhóm")}</th><th className="text-right">{t("Cần làm")}</th><th className="text-right">{t("Đang làm")}</th><th className="text-right">{t("Xong")}</th><th className="text-right">{t("Tổng")}</th></tr></thead>
            <tbody>
              {d.breakdown.map((b) => (
                <tr key={b.label} className="border-t border-line">
                  <td className="py-1.5">{b.label}</td><td className="text-right mono">{b.todo}</td><td className="text-right mono">{b.in_progress}</td>
                  <td className="text-right mono">{b.done}</td><td className="text-right mono">{b.total}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
    </>}
  </>;
}

function Reports({ slug }: { slug: string }) {
  const data = useQuery({ queryKey: ["public", slug, "reports"], queryFn: () => publicGet<PublicReportData[]>(slug, "/reports"), retry: false });
  const rows = data.data ?? [];
  return (
    <Card title={t("Báo cáo đã công khai")}>
      <PublicError error={data.error} />
      {data.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có báo cáo.")}</Empty> : (
        <div className="divide-y divide-line">
          {rows.map((r) => (
            <div key={r.id} className="flex flex-wrap items-center gap-2 py-2 text-sm">
              <span className="font-medium">{r.layout_key}</span>
              <span className="flex-1 text-xs text-fg-muted">{day(r.period_start)} – {day(r.period_end)}</span>
              <a className="btn-ghost" href={publicPath(slug, `/reports/${r.id}/pdf`)} target="_blank" rel="noopener noreferrer">PDF</a>
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}

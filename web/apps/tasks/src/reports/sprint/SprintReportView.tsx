import { useState, type ReactNode } from "react";
import { Badge } from "@copilot/ui";
import { amount, carryOver, filterItems, groupItems, notReleased, releasesOf, totals } from "./sprintModel";
import { reasonLabels, reasonTone, reportText, riskLabels, type Tr } from "./sprintText";
import { columnLabels, sectionLabels, type ColumnId, type ReportConfig, type SectionId, type SprintData, type SprintItem } from "./sprintTypes";

export type ReportEdits = { onNote?: (item: SprintItem, note: string) => void; onGoal?: (goal: string) => void };

type Ctx = { data: SprintData; items: SprintItem[]; config: ReportConfig; tr: Tr; edits: ReportEdits };

export function SprintReportView({ data, config, edits = {} }: { data: SprintData; config: ReportConfig; edits?: ReportEdits }) {
  const tr = reportText(config.language);
  const ctx: Ctx = { data, items: filterItems(data.items, config), config, tr, edits };
  const title = config.title.trim() || tr("Báo cáo {name}", { name: data.sprint?.name ?? "" });
  return (
    <article className="flex flex-col gap-5 rounded-xl border border-line bg-surface p-5 text-sm" lang={config.language}>
      <header className="flex items-center gap-3 border-b border-line pb-3">
        {config.logoText.trim() && <span className="rounded-md bg-surface-2 px-2 py-1 text-xs font-bold tracking-wide">{config.logoText}</span>}
        <h1 className="min-w-0 flex-1 truncate text-lg font-semibold">{title}</h1>
        <span className="text-xs text-fg-subtle">{tr("Tạo lúc {at}", { at: data.generatedAt.slice(0, 16).replace("T", " ") })}</span>
      </header>
      {config.sections.filter((s) => s.on).map((s) => <Section key={s.id} id={s.id} ctx={ctx} />)}
    </article>
  );
}

function Section({ id, ctx }: { id: SectionId; ctx: Ctx }) {
  const body: Record<SectionId, () => ReactNode> = {
    summary: () => <Summary ctx={ctx} />,
    released: () => <Released ctx={ctx} />,
    tasks: () => <Grouped ctx={ctx} />,
    not_released: () => <NotReleased ctx={ctx} />,
    carry_over: () => <ItemTable ctx={ctx} items={carryOver(ctx.items)} />,
    risks: () => <Risks ctx={ctx} />,
  };
  return (
    <section className="flex flex-col gap-2">
      <h2 className="font-semibold">{ctx.tr(sectionLabels[id])}{id === "carry_over" && ctx.data.nextSprint ? ` → ${ctx.data.nextSprint}` : ""}</h2>
      {body[id]()}
    </section>
  );
}

function Summary({ ctx }: { ctx: Ctx }) {
  const { tr, data, config } = ctx;
  const s = totals(ctx.items, config.unit);
  const unit = tr(config.unit === "points" ? "điểm" : "giờ");
  const [goal, setGoal] = useState(data.sprint?.goal ?? "");
  const stat = (label: string, value: string) => (
    <div className="rounded-lg border border-line px-3 py-2"><div className="text-xs text-fg-muted">{label}</div><div className="font-semibold">{value}</div></div>
  );
  return (
    <div className="flex flex-col gap-2">
      <div className="text-fg-muted">{data.sprint ? `${data.sprint.startsOn} → ${data.sprint.endsOn}` : ""}</div>
      {ctx.edits.onGoal
        ? <input className="input" value={goal} placeholder={tr("Mục tiêu sprint")} aria-label={tr("Mục tiêu sprint")}
            onChange={(e) => setGoal(e.target.value)} onBlur={() => goal !== data.sprint?.goal && ctx.edits.onGoal?.(goal)} />
        : data.sprint?.goal && <div><span className="text-fg-muted">{tr("Mục tiêu")}: </span>{data.sprint.goal}</div>}
      <div className="grid grid-cols-[repeat(auto-fill,minmax(9rem,1fr))] gap-2">
        {stat(tr("Cam kết"), `${s.committed} · ${s.committedAmount} ${unit}`)}
        {stat(tr("Hoàn thành"), `${s.done} · ${s.doneAmount} ${unit}`)}
        {stat(tr("Đã release"), String(s.released))}
        {stat(tr("Tỉ lệ xong"), `${s.percent}%`)}
      </div>
    </div>
  );
}

function Released({ ctx }: { ctx: Ctx }) {
  const groups = releasesOf(ctx.items);
  if (groups.length === 0) return <Muted>{ctx.tr("Chưa có task nào được release trong sprint.")}</Muted>;
  return (
    <div className="flex flex-col gap-3">
      {groups.map((r) => (
        <div key={r.version} className="flex flex-col gap-1">
          <div className="flex flex-wrap items-center gap-2"><Badge tone="emerald">{r.version}</Badge><span>{r.title}</span>
            <span className="text-xs text-fg-subtle">{r.at.slice(0, 10)}</span></div>
          <ItemTable ctx={ctx} items={r.items} />
        </div>
      ))}
    </div>
  );
}

function Grouped({ ctx }: { ctx: Ctx }) {
  const groups = groupItems(ctx.items, ctx.config.groupBy, ctx.tr("(không có)"));
  return (
    <div className="flex flex-col gap-3">
      {groups.map((g) => (
        <div key={g.key} className="flex flex-col gap-1">
          {g.key && <div className="text-xs font-semibold text-fg-muted">{g.key} · {g.items.length}</div>}
          <ItemTable ctx={ctx} items={g.items} />
        </div>
      ))}
    </div>
  );
}

function NotReleased({ ctx }: { ctx: Ctx }) {
  const rows = notReleased(ctx.items);
  if (rows.length === 0) return <Muted>{ctx.tr("Mọi task đã được release.")}</Muted>;
  return (
    <table className="w-full border-collapse text-left">
      <thead><tr className="border-b border-line text-xs text-fg-muted">
        <th className="py-1 pr-2">{ctx.tr("Mã")}</th><th className="py-1 pr-2">{ctx.tr("Tiêu đề")}</th>
        <th className="py-1 pr-2">{ctx.tr("Lý do")}</th><th className="py-1">{ctx.tr("Ghi chú release")}</th>
      </tr></thead>
      <tbody>{rows.map((i) => <NoteRow key={i.id} ctx={ctx} item={i} />)}</tbody>
    </table>
  );
}

function NoteRow({ ctx, item }: { ctx: Ctx; item: SprintItem }) {
  const [note, setNote] = useState(item.releaseNote);
  return (
    <tr className="border-b border-line align-top">
      <td className="mono py-1 pr-2">{item.key}</td>
      <td className="py-1 pr-2">{item.title}</td>
      <td className="py-1 pr-2"><Badge tone={reasonTone(item.reason)}>{ctx.tr(reasonLabels[item.reason] ?? item.reason)}</Badge></td>
      <td className="py-1">
        {ctx.edits.onNote
          ? <input className="input" value={note} aria-label={ctx.tr("Ghi chú release")} onChange={(e) => setNote(e.target.value)}
              onBlur={() => note !== item.releaseNote && ctx.edits.onNote?.(item, note)} />
          : item.releaseNote}
      </td>
    </tr>
  );
}

function Risks({ ctx }: { ctx: Ctx }) {
  if (ctx.data.risks.length === 0) return <Muted>{ctx.tr("Không có rủi ro đáng chú ý.")}</Muted>;
  return (
    <ul className="flex list-disc flex-col gap-1 pl-5">
      {ctx.data.risks.map((r) => <li key={r.code}>{ctx.tr(riskLabels[r.code] ?? r.code)}: <span className="mono">{r.itemKeys.join(", ")}</span></li>)}
    </ul>
  );
}

function ItemTable({ ctx, items }: { ctx: Ctx; items: SprintItem[] }) {
  if (items.length === 0) return <Muted>{ctx.tr("Không có task.")}</Muted>;
  const cols = ctx.config.columns;
  return (
    <table className="w-full border-collapse text-left">
      <thead><tr className="border-b border-line text-xs text-fg-muted">{cols.map((c) => <th key={c} className="py-1 pr-2">{ctx.tr(columnLabels[c])}</th>)}</tr></thead>
      <tbody>{items.map((i) => <tr key={i.id} className="border-b border-line">{cols.map((c) => <td key={c} className="py-1 pr-2">{cell(ctx, i, c)}</td>)}</tr>)}</tbody>
    </table>
  );
}

export function cellText(tr: Tr, i: SprintItem, c: ColumnId, unit: ReportConfig["unit"]): string {
  switch (c) {
    case "key": return i.key;
    case "title": return i.title;
    case "status": return i.status;
    case "assignee": return i.assignee;
    case "progress": return `${i.progress}%`;
    case "estimate": return unit === "points" ? (i.points === null ? "" : `${i.points}`) : `${amount(i, unit)}h`;
    case "labels": return i.labels.join(", ");
    case "release": return i.releaseVersion ? `${i.releaseVersion}${i.released ? "" : ` (${tr("chưa release")})`}` : "";
  }
}

function cell(ctx: Ctx, i: SprintItem, c: ColumnId): ReactNode {
  const text = cellText(ctx.tr, i, c, ctx.config.unit);
  if (c === "key") return <span className="mono">{text}</span>;
  if (c === "progress") return (
    <span className="flex items-center gap-2"><span className="h-1.5 w-12 rounded bg-surface-2"><span className="block h-1.5 rounded bg-emerald-500" style={{ width: `${i.progress}%` }} /></span>{text}</span>
  );
  return text;
}

function Muted({ children }: { children: ReactNode }) {
  return <div className="text-fg-muted">{children}</div>;
}

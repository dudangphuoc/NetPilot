import { cellText } from "./SprintReportView";
import { carryOver, filterItems, groupItems, notReleased, releasesOf, totals } from "./sprintModel";
import { reasonLabels, reportText, riskLabels, type Tr } from "./sprintText";
import { columnLabels, sectionLabels, type ReportConfig, type SectionId, type SprintData, type SprintItem } from "./sprintTypes";

const esc = (s: string) => s.replace(/\|/g, "\\|").replace(/\n/g, " ");

function table(tr: Tr, items: SprintItem[], c: ReportConfig): string[] {
  if (items.length === 0) return [`_${tr("Không có task.")}_`];
  return [
    `| ${c.columns.map((x) => tr(columnLabels[x])).join(" | ")} |`,
    `| ${c.columns.map(() => "---").join(" | ")} |`,
    ...items.map((i) => `| ${c.columns.map((x) => esc(cellText(tr, i, x, c.unit))).join(" | ")} |`),
  ];
}

function section(id: SectionId, tr: Tr, data: SprintData, items: SprintItem[], c: ReportConfig): string[] {
  const s = totals(items, c.unit);
  switch (id) {
    case "summary": return [
      `${data.sprint?.startsOn ?? ""} → ${data.sprint?.endsOn ?? ""}`, data.sprint?.goal ? `${tr("Mục tiêu")}: ${data.sprint.goal}` : "",
      `- ${tr("Cam kết")}: ${s.committed} (${s.committedAmount})`, `- ${tr("Hoàn thành")}: ${s.done} (${s.doneAmount})`,
      `- ${tr("Đã release")}: ${s.released}`, `- ${tr("Tỉ lệ xong")}: ${s.percent}%`,
    ];
    case "released": return releasesOf(items).flatMap((r) => [`**${r.version}** ${r.title} (${r.at.slice(0, 10)})`, "", ...table(tr, r.items, c), ""]);
    case "tasks": return groupItems(items, c.groupBy, tr("(không có)")).flatMap((g) => [g.key ? `**${g.key}**` : "", ...table(tr, g.items, c), ""]);
    case "not_released": return notReleased(items).map((i) =>
      `- ${i.key} ${esc(i.title)} — ${tr(reasonLabels[i.reason] ?? i.reason)}${i.releaseNote ? `: ${esc(i.releaseNote)}` : ""}`);
    case "carry_over": return table(tr, carryOver(items), c);
    case "risks": return data.risks.map((r) => `- ${tr(riskLabels[r.code] ?? r.code)}: ${r.itemKeys.join(", ")}`);
  }
}

export function toMarkdown(data: SprintData, c: ReportConfig): string {
  const tr = reportText(c.language);
  const items = filterItems(data.items, c);
  const title = c.title.trim() || tr("Báo cáo {name}", { name: data.sprint?.name ?? "" });
  const parts = c.sections.filter((s) => s.on).flatMap((s) => ["", `## ${tr(sectionLabels[s.id])}`, "", ...section(s.id, tr, data, items, c)]);
  return [`# ${c.logoText.trim() ? `${c.logoText.trim()} · ` : ""}${title}`, ...parts, ""].join("\n");
}

export function toCsv(data: SprintData, c: ReportConfig): string {
  const tr = reportText(c.language);
  const q = (s: string) => `"${s.replace(/"/g, '""')}"`;
  const head = [...c.columns.map((x) => tr(columnLabels[x])), tr("Lý do"), tr("Ghi chú release")];
  const rows = filterItems(data.items, c).map((i) =>
    [...c.columns.map((x) => cellText(tr, i, x, c.unit)), i.released ? "" : tr(reasonLabels[i.reason] ?? i.reason), i.releaseNote]);
  return "﻿" + [head, ...rows].map((r) => r.map(q).join(",")).join("\r\n");
}

export function download(name: string, content: string, type: string) {
  const url = URL.createObjectURL(new Blob([content], { type }));
  const a = document.createElement("a");
  a.href = url;
  a.download = name;
  a.click();
  URL.revokeObjectURL(url);
}

export function printHtml(title: string, html: string) {
  const w = window.open("", "_blank");
  if (!w) return;
  const css = [...document.querySelectorAll("style, link[rel=stylesheet]")].map((n) => n.outerHTML).join("");
  const base = `<base href="${location.origin}/">`;
  w.document.write(`<!doctype html><html><head>${base}<title>${title.replace(/</g, "&lt;")}</title>${css}</head><body class="p-6">${html}</body></html>`);
  w.document.close();
  w.setTimeout(() => w.print(), 400);
}

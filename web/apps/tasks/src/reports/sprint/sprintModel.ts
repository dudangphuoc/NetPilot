import { timestampDate } from "@bufbuild/protobuf/wkt";
import type { GetSprintReportResponse, SprintReportSprint } from "@copilot/client";
import { typeLabels, type GroupBy, type ReportConfig, type SprintData, type SprintInfo, type SprintItem, type Unit } from "./sprintTypes";

const sprintInfo = (s: SprintReportSprint): SprintInfo => ({ id: s.id, name: s.name, startsOn: s.startsOn, endsOn: s.endsOn, state: s.state, goal: s.goal });

export function fromResponse(r: GetSprintReportResponse): SprintData {
  return {
    sprint: r.sprint ? sprintInfo(r.sprint) : null, sprints: r.sprints.map(sprintInfo), nextSprint: r.nextSprint,
    generatedAt: r.generatedAt ? timestampDate(r.generatedAt).toISOString() : "",
    risks: r.risks.map((x) => ({ code: x.code, itemKeys: [...x.itemKeys] })),
    items: r.items.map((i) => ({
      id: i.id, key: i.key, title: i.title, status: i.status, statusCategory: i.statusCategory, assignee: i.assignee, labels: [...i.labels],
      points: i.hasStoryPoints ? i.storyPoints : null, hours: i.hours, progress: i.progress, released: i.released, reason: i.reason,
      releaseNote: i.releaseNote, releaseVersion: i.releaseVersion, releaseTitle: i.releaseTitle,
      releaseAt: i.releaseAt ? timestampDate(i.releaseAt).toISOString() : "",
    })),
  };
}

export function filterItems(items: SprintItem[], c: ReportConfig): SprintItem[] {
  const lower = (xs: string[]) => xs.map((x) => x.toLowerCase());
  const labels = lower(c.labels);
  const types = lower(c.types);
  return items.filter((i) => {
    const mine = lower(i.labels);
    return (labels.length === 0 || labels.some((l) => mine.includes(l)))
      && (c.assignees.length === 0 || c.assignees.includes(i.assignee))
      && (types.length === 0 || types.some((x) => mine.includes(x)));
  });
}

export const amount = (i: SprintItem, unit: Unit) => (unit === "points" ? i.points ?? 0 : i.hours);

export function totals(items: SprintItem[], unit: Unit) {
  const done = items.filter((i) => i.statusCategory === "done");
  const sum = (xs: SprintItem[]) => Math.round(xs.reduce((a, i) => a + amount(i, unit), 0) * 100) / 100;
  return {
    committed: items.length, done: done.length, released: items.filter((i) => i.released).length,
    committedAmount: sum(items), doneAmount: sum(done), percent: items.length === 0 ? 0 : Math.round((done.length * 100) / items.length),
  };
}

export function groupItems(items: SprintItem[], by: GroupBy, none: string): { key: string; items: SprintItem[] }[] {
  if (by === "none") return [{ key: "", items }];
  const keyOf = (i: SprintItem) => (by === "status" ? i.status : by === "assignee" ? i.assignee || none : i.labels[0] || none);
  const groups = new Map<string, SprintItem[]>();
  for (const i of items) groups.set(keyOf(i), [...(groups.get(keyOf(i)) ?? []), i]);
  return [...groups.entries()].map(([key, xs]) => ({ key, items: xs }));
}

export function releasesOf(items: SprintItem[]) {
  const map = new Map<string, { version: string; title: string; at: string; items: SprintItem[] }>();
  for (const i of items.filter((x) => x.released)) {
    const r = map.get(i.releaseVersion) ?? { version: i.releaseVersion, title: i.releaseTitle, at: i.releaseAt, items: [] };
    r.items.push(i);
    map.set(i.releaseVersion, r);
  }
  return [...map.values()].sort((a, b) => a.at.localeCompare(b.at));
}

export const notReleased = (items: SprintItem[]) => items.filter((i) => !i.released);
export const carryOver = (items: SprintItem[]) => items.filter((i) => i.statusCategory !== "done");

export function knownValues(items: SprintItem[]) {
  const uniq = (xs: string[]) => [...new Set(xs.filter(Boolean))].sort();
  const labels = uniq(items.flatMap((i) => i.labels));
  return { labels, assignees: uniq(items.map((i) => i.assignee)), types: labels.filter((l) => typeLabels.includes(l.toLowerCase())) };
}

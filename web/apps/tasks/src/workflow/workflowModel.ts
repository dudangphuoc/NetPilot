import type { ProjectWorkflowDefinition } from "@copilot/client";
import { t } from "@copilot/ui";

export type Category = "todo" | "in_progress" | "done";
export type StatusDraft = { key: string; id: string; name: string; color: string; category: Category; count: number };
export type RuleDraft = { trigger: string; to: string };
export type LinkDraft = { from: string; to: string };
export type Removed = { id: string; name: string; count: number; to: string; draft: StatusDraft };
export type WorkflowDraft = { statuses: StatusDraft[]; restricted: boolean; links: LinkDraft[]; rules: RuleDraft[]; removed: Removed[] };

export const categories: Category[] = ["todo", "in_progress", "done"];
export const categoryLabels: Record<Category, string> = { todo: "Cần làm", in_progress: "Đang làm", done: "Xong" };
export const defaultColors: Record<Category, string> = { todo: "#8b949e", in_progress: "#d29922", done: "#3fb950" };

export const triggers: { key: string; label: string }[] = [
  { key: "item_added", label: "Task được thêm vào project" },
  { key: "item_reopened", label: "Task được mở lại" },
  { key: "item_closed", label: "Task được đóng" },
  { key: "pr_linked", label: "Pull request được liên kết" },
  { key: "pr_merged", label: "Pull request được merge" },
  { key: "review_approved", label: "Review được duyệt" },
  { key: "changes_requested", label: "Review yêu cầu sửa" },
  { key: "jira_status_changed", label: "Trạng thái Jira thay đổi" },
];

let seq = 0;
export const newKey = () => `new-${++seq}`;

const asCategory = (c: string): Category => (categories as string[]).includes(c) ? c as Category : "todo";
const hex = (c: string, cat: Category) => /^#[0-9a-f]{6}$/i.test(c) ? c : defaultColors[cat];

export function fromDefinition(d?: ProjectWorkflowDefinition): WorkflowDraft {
  const statuses = (d?.statuses ?? []).map((s, i) => {
    const category = asCategory(s.category);
    return { key: s.id, id: s.id, name: s.name, color: hex(s.color, category), category, count: d?.itemCounts[i] ?? 0 };
  });
  const key = (i: number) => statuses[i]?.key ?? "";
  return {
    statuses,
    restricted: (d?.transitions.length ?? 0) > 0,
    links: (d?.transitions ?? []).map((l) => ({ from: key(l.fromIndex), to: key(l.toIndex) })),
    rules: (d?.rules ?? []).map((r) => ({ trigger: r.trigger, to: key(r.toIndex) })),
    removed: [],
  };
}

export function toRequest(projectId: string, w: WorkflowDraft) {
  const index = new Map(w.statuses.map((s, i) => [s.key, i]));
  const at = (key: string) => index.get(key) ?? -1;
  return {
    projectId,
    statuses: w.statuses.map((s, i) => ({ id: s.id, name: s.name.trim(), color: s.color, category: s.category, position: i })),
    transitions: w.restricted ? w.links.filter((l) => at(l.from) >= 0 && at(l.to) >= 0).map((l) => ({ fromIndex: at(l.from), toIndex: at(l.to) })) : [],
    rules: w.rules.filter((r) => at(r.to) >= 0).map((r) => ({ trigger: r.trigger, toIndex: at(r.to) })),
    moves: w.removed.filter((r) => r.count > 0).map((r) => ({ removedId: r.id, toIndex: Math.max(0, at(r.to)) })),
  };
}

export function removeStatus(w: WorkflowDraft, key: string): WorkflowDraft {
  const gone = w.statuses.find((s) => s.key === key);
  const statuses = w.statuses.filter((s) => s.key !== key);
  if (!gone) return w;
  const fallback = statuses.find((s) => s.category === gone.category) ?? statuses[0];
  return {
    statuses,
    restricted: w.restricted,
    links: w.links.filter((l) => l.from !== key && l.to !== key),
    rules: w.rules.filter((r) => r.to !== key),
    removed: gone.id ? [...w.removed, { id: gone.id, name: gone.name, count: gone.count, to: fallback?.key ?? "", draft: gone }] : w.removed,
  };
}

export function moveStatus(w: WorkflowDraft, key: string, before: string | null): WorkflowDraft {
  const moving = w.statuses.find((s) => s.key === key);
  if (!moving || key === before) return w;
  const rest = w.statuses.filter((s) => s.key !== key);
  const at = before === null ? rest.length : rest.findIndex((s) => s.key === before);
  return { ...w, statuses: [...rest.slice(0, at), moving, ...rest.slice(at)] };
}

type Template = { name: string; statuses: [string, Category][]; links: [number, number][]; rules: [string, number][] };

export const templates: Template[] = [
  {
    name: "Kanban cơ bản",
    statuses: [["Backlog", "todo"], ["Cần làm", "todo"], ["Đang làm", "in_progress"], ["Xong", "done"]],
    links: [],
    rules: [["item_added", 0], ["item_reopened", 1], ["pr_merged", 3]],
  },
  {
    name: "Scrum",
    statuses: [["Backlog", "todo"], ["Sprint backlog", "todo"], ["Đang làm", "in_progress"], ["Review", "in_progress"], ["Xong", "done"]],
    links: [[0, 1], [1, 0], [1, 2], [2, 1], [2, 3], [3, 2], [3, 4], [4, 2]],
    rules: [["item_added", 0], ["pr_linked", 3], ["changes_requested", 2], ["pr_merged", 4]],
  },
  {
    name: "Bug triage",
    statuses: [["Mới", "todo"], ["Đã phân loại", "todo"], ["Đang sửa", "in_progress"], ["Chờ kiểm thử", "in_progress"], ["Đã đóng", "done"], ["Không sửa", "done"]],
    links: [[0, 1], [0, 5], [1, 2], [1, 5], [2, 3], [3, 2], [3, 4], [4, 0], [5, 0]],
    rules: [["item_added", 0], ["item_reopened", 0], ["pr_merged", 3]],
  },
];

export function applyTemplate(w: WorkflowDraft, tpl: Template): WorkflowDraft {
  const pool = [...w.statuses];
  const statuses = tpl.statuses.map(([raw, category]) => {
    const name = t(raw);
    const hit = pool.findIndex((s) => s.name.toLowerCase() === name.toLowerCase());
    const kept = hit >= 0 ? pool.splice(hit, 1)[0] : undefined;
    return { key: kept?.key ?? newKey(), id: kept?.id ?? "", name, color: kept?.color ?? defaultColors[category], category, count: kept?.count ?? 0 };
  });
  const removed = pool.filter((s) => s.id).map((s) => ({
    id: s.id, name: s.name, count: s.count, to: (statuses.find((n) => n.category === s.category) ?? statuses[0]).key, draft: s,
  }));
  return {
    statuses,
    restricted: tpl.links.length > 0,
    links: tpl.links.map(([a, b]) => ({ from: statuses[a].key, to: statuses[b].key })),
    rules: tpl.rules.map(([trigger, i]) => ({ trigger, to: statuses[i].key })),
    removed: [...w.removed, ...removed],
  };
}

export function restoreStatus(w: WorkflowDraft, id: string): WorkflowDraft {
  const back = w.removed.find((r) => r.id === id);
  if (!back) return w;
  return { ...w, statuses: [...w.statuses, back.draft], removed: w.removed.filter((r) => r.id !== id) };
}

import type { Lang } from "@copilot/ui";

export type TemplateKind = "sprint" | "weekly" | "release_notes";
export type SectionId = "summary" | "released" | "tasks" | "not_released" | "carry_over" | "risks";
export type ColumnId = "key" | "title" | "status" | "assignee" | "progress" | "estimate" | "labels" | "release";
export type GroupBy = "none" | "status" | "assignee" | "label";
export type Unit = "points" | "hours";

export type ReportConfig = {
  kind: TemplateKind;
  title: string;
  logoText: string;
  language: Lang;
  sections: { id: SectionId; on: boolean }[];
  columns: ColumnId[];
  groupBy: GroupBy;
  labels: string[];
  assignees: string[];
  types: string[];
  unit: Unit;
};

export type SprintInfo = { id: string; name: string; startsOn: string; endsOn: string; state: string; goal: string };

export type SprintItem = {
  id: string; key: string; title: string; status: string; statusCategory: string; assignee: string; labels: string[];
  points: number | null; hours: number; progress: number; released: boolean; reason: string; releaseNote: string;
  releaseVersion: string; releaseTitle: string; releaseAt: string;
};

export type SprintData = {
  sprint: SprintInfo | null; sprints: SprintInfo[]; items: SprintItem[]; risks: { code: string; itemKeys: string[] }[];
  nextSprint: string; generatedAt: string;
};

export const allSections: SectionId[] = ["summary", "released", "tasks", "not_released", "carry_over", "risks"];
export const allColumns: ColumnId[] = ["key", "title", "status", "assignee", "progress", "estimate", "labels", "release"];
export const typeLabels = ["bug", "feature", "story", "task", "chore", "improvement"];

export const sectionLabels: Record<SectionId, string> = {
  summary: "Tổng quan", released: "Đã release", tasks: "Danh sách task", not_released: "Chưa release và lý do",
  carry_over: "Chuyển sang sprint sau", risks: "Rủi ro",
};

export const columnLabels: Record<ColumnId, string> = {
  key: "Mã", title: "Tiêu đề", status: "Trạng thái", assignee: "Người làm", progress: "Tiến độ %", estimate: "Ước lượng",
  labels: "Nhãn", release: "Release",
};

export const kindLabels: Record<TemplateKind, string> = { sprint: "Báo cáo sprint", weekly: "Báo cáo tuần", release_notes: "Ghi chú release" };

const onlyOn = (on: SectionId[]) => allSections.map((id) => ({ id, on: on.includes(id) }));

export function builtinConfig(kind: TemplateKind): ReportConfig {
  const base: ReportConfig = {
    kind, title: "", logoText: "", language: "vi", sections: onlyOn(allSections), columns: ["key", "title", "status", "assignee", "progress", "estimate"],
    groupBy: "none", labels: [], assignees: [], types: [], unit: "points",
  };
  if (kind === "weekly") return { ...base, sections: onlyOn(["summary", "tasks", "risks"]), groupBy: "assignee" };
  if (kind === "release_notes") return { ...base, sections: onlyOn(["summary", "released"]), columns: ["key", "title", "release"] };
  return base;
}

export const builtinKinds: TemplateKind[] = ["sprint", "weekly", "release_notes"];

export function isKind(value: string): value is TemplateKind {
  return (builtinKinds as string[]).includes(value);
}

export function parseConfig(kind: TemplateKind, json: string): ReportConfig {
  const base = builtinConfig(kind);
  try {
    const raw = JSON.parse(json) as Partial<ReportConfig>;
    const sections = Array.isArray(raw.sections) ? raw.sections.filter((s) => allSections.includes(s.id)) : base.sections;
    const missing = allSections.filter((id) => !sections.some((s) => s.id === id)).map((id) => ({ id, on: false }));
    return {
      ...base, ...raw, kind,
      sections: [...sections, ...missing],
      columns: Array.isArray(raw.columns) ? raw.columns.filter((c) => allColumns.includes(c)) : base.columns,
      labels: Array.isArray(raw.labels) ? raw.labels : [], assignees: Array.isArray(raw.assignees) ? raw.assignees : [],
      types: Array.isArray(raw.types) ? raw.types : [],
    };
  } catch {
    return base;
  }
}

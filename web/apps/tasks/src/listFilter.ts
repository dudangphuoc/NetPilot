import { useNavigate, useSearch } from "@tanstack/react-router";

export type ListFilter = {
  q: string; status: string[]; assignee: string[]; priority: string[]; label: string[]; iteration: string[]; type: string[];
  dueFrom: string; dueTo: string; mine: boolean; project: string; health: string;
};

export type ListFilterKey = "status" | "assignee" | "priority" | "label" | "iteration" | "type";

export const listFilterKeys: ListFilterKey[] = ["status", "assignee", "priority", "label", "iteration", "type"];

const scalarKeys = ["q", "dueFrom", "dueTo", "project", "health"] as const;

const allKeys = [...listFilterKeys, ...scalarKeys, "mine"];

function text(v: unknown): string {
  return v === undefined || v === null ? "" : String(v);
}

function list(v: unknown): string[] {
  if (Array.isArray(v)) return v.map(text).filter(Boolean);
  const s = text(v);
  return s ? [s] : [];
}

export function readListFilter(search: Record<string, unknown>): ListFilter {
  return {
    q: text(search.q), status: list(search.status), assignee: list(search.assignee), priority: list(search.priority), label: list(search.label),
    iteration: list(search.iteration), type: list(search.type), dueFrom: text(search.dueFrom), dueTo: text(search.dueTo),
    mine: search.mine === true || search.mine === "true" || search.mine === 1 || search.mine === "1", project: text(search.project), health: text(search.health),
  };
}

export function activeFilterCount(f: ListFilter): number {
  return listFilterKeys.filter((k) => f[k].length > 0).length + (f.dueFrom || f.dueTo ? 1 : 0) + (f.mine ? 1 : 0) + (f.project ? 1 : 0) + (f.health ? 1 : 0);
}

export function useListFilter() {
  const search = useSearch({ strict: false }) as Record<string, unknown>;
  const navigate = useNavigate();
  const filter = readListFilter(search);
  const set = (patch: Partial<ListFilter>) => {
    const next = { ...filter, ...patch };
    void navigate({
      to: ".",
      replace: true,
      search: (prev: Record<string, unknown>) => {
        const out: Record<string, unknown> = {};
        for (const [k, v] of Object.entries(prev ?? {})) if (!allKeys.includes(k)) out[k] = v;
        for (const k of listFilterKeys) if (next[k].length) out[k] = next[k];
        for (const k of scalarKeys) if (next[k]) out[k] = next[k];
        if (next.mine) out.mine = 1;
        return out;
      },
    } as never);
  };
  const clear = () => set({ status: [], assignee: [], priority: [], label: [], iteration: [], type: [], dueFrom: "", dueTo: "", mine: false, project: "", health: "" });
  return { filter, set, clear, count: activeFilterCount(filter) };
}

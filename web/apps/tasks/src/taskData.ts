import type { ListFilter } from "./listFilter";
import { useMemo } from "react";
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, type ProjectField, type ProjectItemGroup, type TaskItem, type TaskPerson } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";

export const CATEGORIES = ["in_progress", "todo", "done"] as const;

export const EDITABLE_KINDS = ["status", "iteration", "number", "date", "text", "single_select"] as const;

export function categoryLabel(category: string): string {
  return category === "in_progress" ? t("Đang làm") : category === "todo" ? t("Cần làm") : category === "done" ? t("Xong") : t("Khác");
}

export function usePeople() {
  const ws = useWorkspaceId();
  const query = useQuery({ queryKey: ["task-people", ws], queryFn: () => api.tasks.listTaskPeople({ workspaceId: ws }), enabled: !!ws, staleTime: 60_000 });
  const people = query.data?.people ?? [];
  const byId = new Map<string, TaskPerson>(people.map((p) => [p.id, p]));
  const name = (id: string) => (id ? byId.get(id)?.displayName || byId.get(id)?.email || id.slice(0, 8) : "");
  return { people, name };
}

export function useProjects() {
  const ws = useWorkspaceId();
  const query = useQuery({ queryKey: ["task-projects", ws], queryFn: () => api.tasks.listTaskProjects({ workspaceId: ws }), enabled: !!ws, staleTime: 60_000 });
  return query.data?.projects ?? [];
}

export function useFields(projectId: string) {
  const query = useQuery({ queryKey: ["task-project-fields", projectId], queryFn: () => api.tasks.listProjectFields({ projectId }), enabled: !!projectId });
  const fields = query.data?.fields ?? [];
  return { fields, byId: new Map<string, ProjectField>(fields.map((f) => [f.id, f])), loading: query.isLoading, error: query.error };
}

export function useViews(projectId: string) {
  const query = useQuery({ queryKey: ["task-project-views", projectId], queryFn: () => api.tasks.listProjectViews({ projectId }), enabled: !!projectId });
  return { views: query.data?.views ?? [], loading: query.isLoading, error: query.error };
}

export function useViewItems(projectId: string, viewId: string, filter?: ListFilter) {
  const quick = filter ? {
    search: filter.q, statuses: filter.status, assigneeIds: filter.mine ? ["me"] : filter.assignee, labels: filter.label, priorities: filter.priority,
    iterationIds: filter.iteration, itemTypes: filter.type, dueFrom: filter.dueFrom, dueTo: filter.dueTo,
  } : {};
  const query = useInfiniteQuery({
    queryKey: ["task-view-items", projectId, viewId, quick],
    queryFn: ({ pageParam }) => api.tasks.listProjectItems({ projectId, viewId, page: pageParam, ...quick }),
    initialPageParam: 0,
    getNextPageParam: (last) => last.nextPage,
    enabled: !!projectId && !!viewId,
  });
  const groups = useMemo(() => mergeGroups((query.data?.pages ?? []).map((p) => p.groups)), [query.data]);
  return { query, groups };
}

function mergeGroups(pages: ProjectItemGroup[][]): ProjectItemGroup[] {
  const merged = new Map<string, ProjectItemGroup>();
  for (const group of pages.flat()) {
    const seen = merged.get(group.key);
    merged.set(group.key, seen ? { ...seen, items: [...seen.items, ...group.items] } : group);
  }
  return [...merged.values()];
}

export type FieldInput = { optionId?: string; textValue?: string; numberValue?: number; dateValue?: string };

export function useInvalidateItems() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return (itemId?: string) => {
    void queries.invalidateQueries({ queryKey: ["task-view-items"] });
    void queries.invalidateQueries({ queryKey: ["task-items", ws] });
    if (itemId) void queries.invalidateQueries({ queryKey: ["task-item", ws, itemId] });
  };
}

export function useSetFieldValue(projectId: string) {
  const invalidate = useInvalidateItems();
  return useMutation({
    mutationFn: ({ itemId, fieldId, value }: { itemId: string; fieldId: string; value: FieldInput }) =>
      api.tasks.setItemFieldValue({ projectId, itemId, fieldId, value }),
    onSettled: (_r, _e, v) => invalidate(v.itemId),
  });
}

export function statusOption(field: ProjectField, item: TaskItem) {
  return field.options.find((o) => o.name.toLowerCase() === item.status.toLowerCase());
}

export function fieldValue(item: TaskItem, fieldId: string) {
  return item.fieldValues.find((v) => v.fieldId === fieldId);
}

export function threadKey(itemId: string): string {
  return `copilot.tasks.thread.${itemId}`;
}

export function viewKey(projectId: string): string {
  return `copilot.tasks.view.${projectId}`;
}

export function readStored(key: string): string {
  try { return localStorage.getItem(key) ?? ""; } catch { return ""; }
}

export function writeStored(key: string, value: string) {
  try { if (value) localStorage.setItem(key, value); else localStorage.removeItem(key); } catch { return; }
}

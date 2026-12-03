import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, type TaskItem, type TaskSprint, type UpdateTaskItemRequest } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";
import { readStored, writeStored } from "./taskData";

export const BACKLOG = "backlog";

export const CATEGORY_STATUS: Record<string, string> = { todo: "To Do", in_progress: "In Progress", done: "Done" };

export type ItemPatch = Pick<Partial<UpdateTaskItemRequest>, "statusCategory" | "status" | "sprintId"> & { clearFields?: string[] };

export function sprintStateLabel(state: string): string {
  return state === "active" ? t("Đang diễn ra") : state === "planned" ? t("Đã lên kế hoạch") : state === "closed" ? t("Đã đóng") : state;
}

export function sprintRange(s: TaskSprint): string {
  return `${s.startsOn} → ${s.endsOn}`;
}

export function useSprints() {
  const ws = useWorkspaceId();
  const query = useQuery({ queryKey: ["task-sprints", ws], queryFn: () => api.tasks.listTaskSprints({ workspaceId: ws, includeClosed: true }), enabled: !!ws });
  const sprints = query.data?.sprints ?? [];
  const byId = new Map<string, TaskSprint>(sprints.map((s) => [s.id, s]));
  return { sprints, byId, loading: query.isLoading, error: query.error };
}

export function useSelectedSprint(sprints: TaskSprint[], loading: boolean): [string, (id: string) => void] {
  const ws = useWorkspaceId();
  const key = `copilot.tasks.sprint.${ws}`;
  const [stored, setStored] = useState(() => readStored(key));
  const known = stored === BACKLOG || sprints.some((s) => s.id === stored);
  const fallback = sprints.find((s) => s.state === "active")?.id ?? BACKLOG;
  const value = loading ? "" : known ? stored : fallback;
  const set = (id: string) => { writeStored(key, id); setStored(id); };
  return [value, set];
}

export function sprintPatch(sprintId: string): ItemPatch {
  return sprintId ? { sprintId } : { clearFields: ["sprint_id"] };
}

export function categoryPatch(category: string): ItemPatch {
  return { statusCategory: category, status: CATEGORY_STATUS[category] ?? category };
}

export function usePatchItem() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return useMutation({
    mutationFn: ({ item, patch }: { item: TaskItem; patch: ItemPatch }) =>
      api.tasks.updateTaskItem({ workspaceId: ws, id: item.id, expectedVersion: item.version, clearFields: [], ...patch }),
    onSuccess: (r) => {
      if (r.item) queries.setQueryData(["task-item", ws, r.item.id], { ...r, item: r.item });
    },
    onSettled: () => void queries.invalidateQueries({ queryKey: ["task-items", ws] }),
  });
}

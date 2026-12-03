import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, type ProjectField, type TaskItem, type TaskSprint, type UpdateTaskItemRequest } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";

export type ItemPatch = Pick<Partial<UpdateTaskItemRequest>, "statusCategory" | "status" | "sprintId" | "assigneePersonId"> & { clearFields?: string[] };

export function sprintStateLabel(state: string): string {
  return state === "active" ? t("Đang diễn ra") : state === "planned" ? t("Đã lên kế hoạch") : state === "closed" ? t("Đã đóng") : state;
}

export function sprintRange(s: TaskSprint): string {
  return `${s.startsOn} → ${s.endsOn}`;
}

export function useSprints(projectId = "") {
  const ws = useWorkspaceId();
  const query = useQuery({
    queryKey: ["task-sprints", ws, projectId],
    queryFn: () => api.tasks.listTaskSprints({ workspaceId: ws, projectId, includeClosed: true }),
    enabled: !!ws,
  });
  const sprints = query.data?.sprints ?? [];
  const byId = new Map<string, TaskSprint>(sprints.map((s) => [s.id, s]));
  return { sprints, byId, loading: query.isLoading, error: query.error };
}

export function iterationField(fields: ProjectField[]): ProjectField | undefined {
  return fields.find((f) => f.kind === "iteration");
}

export function iterationsOf(sprints: TaskSprint[], field?: ProjectField): TaskSprint[] {
  return field ? sprints.filter((s) => s.fieldId === field.id) : sprints;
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
    onSettled: () => {
      void queries.invalidateQueries({ queryKey: ["task-items", ws] });
      void queries.invalidateQueries({ queryKey: ["task-view-items"] });
    },
  });
}

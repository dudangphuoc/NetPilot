import { timestampFromDate } from "@bufbuild/protobuf/wkt";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason, type TaskItem, type UpdateTaskItemRequest } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";

export type ItemChange = Omit<Partial<UpdateTaskItemRequest>, "$typeName" | "workspaceId" | "id" | "expectedVersion" | "clearFields" | "labels" | "dueAt">
  & { clearFields?: string[]; labels?: { values: string[] }; dueAt?: ReturnType<typeof timestampFromDate> };

export function useUpdateItem(item: TaskItem) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const mutation = useMutation({
    mutationFn: (change: ItemChange) => api.tasks.updateTaskItem({ workspaceId: ws, id: item.id, expectedVersion: item.version, ...change, clearFields: change.clearFields ?? [] }),
    onSuccess: (r) => { if (r.item) queries.setQueryData(["task-item", ws, item.id], { ...r, item: r.item }); },
    onError: (e) => { if (errorReason(e) === "CONCURRENCY_CONFLICT") void queries.invalidateQueries({ queryKey: ["task-item", ws, item.id] }); },
    onSettled: () => {
      void queries.invalidateQueries({ queryKey: ["task-items", ws] });
      void queries.invalidateQueries({ queryKey: ["task-view-items"] });
      void queries.invalidateQueries({ queryKey: ["task-events", ws, item.id] });
    },
  });
  const error = mutation.error
    ? errorReason(mutation.error) === "CONCURRENCY_CONFLICT" ? t("Task vừa được sửa ở nơi khác; đã tải lại, thử lại.") : errorMessage(mutation.error)
    : null;
  return { save: (change: ItemChange) => mutation.mutate(change), saveAsync: (change: ItemChange) => mutation.mutateAsync(change), pending: mutation.isPending, error, reset: mutation.reset };
}

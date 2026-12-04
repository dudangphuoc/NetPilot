import { useQuery } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { TasksPage } from "../TasksPage";
import { PublicItemGate } from "./PublicItemGate";

export function ItemRoute({ projectId, itemId }: { projectId: string; itemId: string }) {
  const access = useQuery({ queryKey: ["task-project-access", projectId], queryFn: () => api.tasks.getTaskProject({ projectId }), retry: false });
  if (access.isPending) return null;
  const page = <TasksPage itemId={itemId} />;
  return access.isError ? <PublicItemGate fallback={page} /> : page;
}

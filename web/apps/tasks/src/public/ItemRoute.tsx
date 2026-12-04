import { useQuery } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { TasksPage } from "../TasksPage";
import { TaskDetail } from "../TaskDetail";
import { PublicItemGate } from "./PublicItemGate";

export function ItemRoute({ projectId, itemId, full }: { projectId: string; itemId: string; full?: boolean }) {
  const access = useQuery({ queryKey: ["task-project-access", projectId], queryFn: () => api.tasks.getTaskProject({ projectId }), retry: false });
  if (access.isPending) return null;
  const page = full ? <div className="flex min-h-0 flex-1"><TaskDetail key={itemId} itemId={itemId} full /></div> : <TasksPage itemId={itemId} />;
  return access.isError ? <PublicItemGate fallback={page} /> : page;
}

import { useQuery } from "@tanstack/react-query";
import { api, type TaskPerson } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";

export const CATEGORIES = ["in_progress", "todo", "done"] as const;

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

export function threadKey(itemId: string): string {
  return `copilot.tasks.thread.${itemId}`;
}

export function readStored(key: string): string {
  try { return localStorage.getItem(key) ?? ""; } catch { return ""; }
}

export function writeStored(key: string, value: string) {
  try { if (value) localStorage.setItem(key, value); else localStorage.removeItem(key); } catch { return; }
}

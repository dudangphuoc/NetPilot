import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { useCan, useWorkspaceId } from "@copilot/ui";

export type FeatureKey = "tasks" | "tasks-jira" | "tasks-github" | "tasks-history" | "tasks-reports" | "tasks-quality";

export type Section = { to: string; label: string; feature: FeatureKey; built: boolean; permission?: string; always?: boolean };

export const sections: Section[] = [
  { to: "/", label: "Task", feature: "tasks", built: true },
  { to: "/prs", label: "PR", feature: "tasks-github", built: true },
  { to: "/history", label: "Lịch sử", feature: "tasks-history", built: true },
  { to: "/releases", label: "Release", feature: "tasks-history", built: true },
  { to: "/templates", label: "Template", feature: "tasks-reports", built: true },
  { to: "/stats", label: "Thống kê", feature: "tasks-quality", built: true },
  { to: "/settings", label: "Cài đặt", feature: "tasks", built: true, permission: "tasks.admin", always: true },
];

export function usePolicies() {
  const ws = useWorkspaceId();
  const query = useQuery({ queryKey: ["task-policies", ws], queryFn: () => api.tasks.listTaskPolicies({ workspaceId: ws }), enabled: !!ws });
  const off = new Set((query.data?.policies ?? []).filter((p) => !p.enabled).map((p) => p.feature));
  const can = useCan();
  const on = (feature: FeatureKey) => !off.has("tasks") && !off.has(feature);
  return { query, on, visible: sections.filter((s) => s.built && (s.always || on(s.feature)) && (!s.permission || can(s.permission))) };
}

export function useSetPolicy() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (p: { feature: FeatureKey; enabled: boolean; settingsJson: string }) =>
      api.tasks.setTaskPolicy({ workspaceId: ws, feature: p.feature, enabled: p.enabled, settingsJson: p.settingsJson }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["task-policies", ws] }),
  });
}

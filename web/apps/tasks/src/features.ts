import { useQuery } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { useCan, useWorkspaceId } from "@copilot/ui";

export type FeatureKey = "tasks" | "tasks-jira" | "tasks-github" | "tasks-history" | "tasks-reports" | "tasks-quality";

export type Section = { to: string; label: string; feature: FeatureKey; built: boolean; permission?: string };

export const sections: Section[] = [
  { to: "/", label: "Task", feature: "tasks", built: true },
  { to: "/prs", label: "PR", feature: "tasks-github", built: true },
  { to: "/history", label: "Lịch sử", feature: "tasks-history", built: true },
  { to: "/releases", label: "Release", feature: "tasks-history", built: true },
  { to: "/templates", label: "Template", feature: "tasks-reports", built: true },
  { to: "/stats", label: "Thống kê", feature: "tasks-quality", built: true },
  { to: "/settings", label: "Cài đặt", feature: "tasks", built: true, permission: "tasks.admin" },
];

export function usePolicies() {
  const ws = useWorkspaceId();
  const query = useQuery({ queryKey: ["task-policies", ws], queryFn: () => api.tasks.listTaskPolicies({ workspaceId: ws }), enabled: !!ws });
  const enabled = new Set((query.data?.policies ?? []).filter((p) => p.enabled).map((p) => p.feature));
  const can = useCan();
  const on = (feature: FeatureKey) => enabled.has("tasks") && enabled.has(feature);
  return { query, on, visible: sections.filter((s) => s.built && on(s.feature) && (!s.permission || can(s.permission))) };
}

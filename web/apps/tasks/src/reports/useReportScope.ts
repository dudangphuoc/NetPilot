import { useNavigate } from "@tanstack/react-router";
import { useWorkspaceId } from "@copilot/ui";
import { useMaybeProject } from "../ProjectScope";
import { permissionsOf } from "../features";

export function useReportScope(projectId: string) {
  const project = useMaybeProject();
  const personal = useWorkspaceId();
  const navigate = useNavigate();
  const perms = project && projectId ? permissionsOf(project.myRole) : ["*"];
  const canWrite = perms.some((p) => p === "*" || p === "tasks.write");
  const canAdmin = perms.some((p) => p === "*" || p === "tasks.admin");
  const workspaceId = project && projectId ? project.workspaceId : personal;
  const openLayout = (layoutId: string) => projectId
    ? navigate({ to: "/p/$projectId/reports/$layoutId", params: { projectId, layoutId } })
    : navigate({ to: "/overview/reports/$layoutId", params: { layoutId } });
  const openHome = () => projectId
    ? navigate({ to: "/p/$projectId/reports", params: { projectId } })
    : navigate({ to: "/overview/$section", params: { section: "reports" } });
  return { canWrite, canAdmin, workspaceId, openLayout, openHome };
}

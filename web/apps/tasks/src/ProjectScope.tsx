import { createContext, useContext, useEffect, type ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { ErrorBox, Skeleton, WorkspaceScope } from "@copilot/ui";
import { permissionsOf, rememberProject } from "./features";
import { pushRecentProject } from "./projectPrefs";
import { useProjectLive } from "./useProjectLive";

const ProjectContext = createContext<TaskProject | null>(null);

export function useProjectQuery(projectId: string) {
  return useQuery({
    queryKey: ["task-project", projectId],
    queryFn: async () => (await api.tasks.getTaskProject({ projectId })).project,
    enabled: !!projectId,
  });
}

export function ProjectScope({ projectId, children }: { projectId: string; children: ReactNode }) {
  const query = useProjectQuery(projectId);
  useProjectLive(projectId);
  const project = query.data;
  useEffect(() => { if (project) { rememberProject(project.id); pushRecentProject(project.id); } }, [project]);
  if (query.isLoading) return <div className="p-6"><Skeleton /></div>;
  if (query.error || !project) return <div className="p-6"><ErrorBox error={query.error ? errorMessage(query.error) : null} /></div>;
  return (
    <ProjectContext.Provider value={project}>
      <WorkspaceScope workspaceId={project.workspaceId} name={project.name} role={project.myRole} permissions={permissionsOf(project.myRole)}>
        {children}
      </WorkspaceScope>
    </ProjectContext.Provider>
  );
}

export function useProject(): TaskProject {
  const p = useContext(ProjectContext);
  if (!p) throw new Error("useProject outside ProjectScope");
  return p;
}

export function useMaybeProject(): TaskProject | null {
  return useContext(ProjectContext);
}

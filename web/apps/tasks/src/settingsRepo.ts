import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { useWorkspaceId } from "@copilot/ui";

export function useSaveRepo(onSaved: () => void) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (r: { installation: bigint; owner: string; name: string }) =>
      api.tasksGitHub.saveTaskGitHubRepo({ workspaceId: ws, installationId: r.installation, owner: r.owner, name: r.name }),
    onSuccess: () => { onSaved(); void queries.invalidateQueries({ queryKey: ["task-github-repos", ws] }); },
  });
}

export function splitRepo(repo: string): { owner: string; name: string } | null {
  const parts = repo.trim().split("/");
  return parts.length === 2 && parts[0].trim() && parts[1].trim() ? { owner: parts[0].trim(), name: parts[1].trim() } : null;
}

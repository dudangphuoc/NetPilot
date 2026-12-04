import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Unlink } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Card, Empty, ErrorBox, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { PrCard, PrConnectNotice, useRepos } from "./PrCard";
import { useProjectCan } from "./projectCan";

export function TaskPrs({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const { repos, byId } = useRepos();
  const refresh = () => { void queries.invalidateQueries({ queryKey: ["task-prs", ws, itemId] }); void queries.invalidateQueries({ queryKey: ["task-workspace-prs"] }); };
  const prs = useQuery({ queryKey: ["task-prs", ws, itemId], queryFn: () => api.tasksGitHub.listTaskPrs({ workspaceId: ws, itemId }), enabled: !!ws });
  const [repoId, setRepoId] = useState("");
  const [number, setNumber] = useState("");
  const chosenRepo = repoId || repos[0]?.id || "";
  const link = useMutation({
    mutationFn: () => api.tasksGitHub.linkTaskPr({ workspaceId: ws, itemId, repoId: chosenRepo, number: Number(number) }),
    onSuccess: () => { setNumber(""); refresh(); },
  });
  const unlink = useMutation({
    mutationFn: (prId: string) => api.tasksGitHub.unlinkTaskPr({ workspaceId: ws, itemId, prId }),
    onSuccess: refresh,
  });
  const rows = prs.data?.prs ?? [];
  const valid = !!chosenRepo && /^\d+$/.test(number.trim()) && Number(number) > 0;
  if (!prs.error && !link.error && !unlink.error && !prs.isLoading && rows.length === 0 && !(can("tasks.write") && repos.length > 0)) return null;
  return (
    <Card title={t("Pull request")}>
      <ErrorBox error={prs.error ? errorMessage(prs.error) : link.error ? errorMessage(link.error) : unlink.error ? errorMessage(unlink.error) : null} />
      <PrConnectNotice show={rows.some((p) => p.state === "open" && !p.draft)} />
      {prs.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa có PR nào gắn với task này.")}</Empty> : (
        <div className="space-y-2">
          {rows.map((pr) => (
            <PrCard key={pr.id} pr={pr} repo={byId.get(pr.repoId)}
              actions={can("tasks.write") && (
                <button className="btn-ghost px-2" title={t("Bỏ gắn")} aria-label={t("Bỏ gắn")} disabled={unlink.isPending} onClick={() => unlink.mutate(pr.id)}><Unlink size={14} /></button>
              )} />
          ))}
        </div>
      )}
      {can("tasks.write") && repos.length > 0 && (
        <form className="mt-3 flex flex-wrap gap-2" onSubmit={(e) => { e.preventDefault(); if (valid) link.mutate(); }}>
          <select className="input w-auto flex-1" value={chosenRepo} onChange={(e) => setRepoId(e.target.value)} aria-label={t("Repo")}>
            {repos.map((r) => <option key={r.id} value={r.id}>{r.owner}/{r.name}</option>)}
          </select>
          <input className="input w-28" inputMode="numeric" placeholder={t("Số PR")} value={number} onChange={(e) => setNumber(e.target.value)} />
          <button className="btn-ghost" disabled={!valid || link.isPending}>{t("Gắn PR")}</button>
        </form>
      )}
    </Card>
  );
}

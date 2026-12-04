import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Unlink } from "lucide-react";
import { api, errorMessage, type TaskGitHubRepo } from "@copilot/client";
import { Badge, Card, ConfirmDialog, Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { PrCard, PrConnectNotice, useRepos } from "../PrCard";
import { useProjectCan } from "../projectCan";

type Target = { repoId: string; number: number } | { error: string } | null;

const PR_URL = /github\.com\/([^/\s]+)\/([^/\s]+)\/pull\/(\d+)/i;

function parseTarget(text: string, repos: TaskGitHubRepo[], fallbackRepo: string): Target {
  const v = text.trim();
  if (!v) return null;
  const m = PR_URL.exec(v);
  if (m) {
    const repo = repos.find((r) => r.owner.toLowerCase() === m[1].toLowerCase() && r.name.toLowerCase() === m[2].replace(/\.git$/i, "").toLowerCase());
    return repo ? { repoId: repo.id, number: Number(m[3]) } : { error: t("Repo {repo} chưa được kết nối.", { repo: `${m[1]}/${m[2]}` }) };
  }
  const n = v.replace(/^#/, "");
  return /^\d+$/.test(n) && Number(n) > 0 && fallbackRepo ? { repoId: fallbackRepo, number: Number(n) } : { error: t("Dán link PR GitHub hoặc nhập số PR.") };
}

export function TaskDevPanel({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const canWrite = can("tasks.write");
  const queries = useQueryClient();
  const { repos, byId } = useRepos();
  const refresh = () => { void queries.invalidateQueries({ queryKey: ["task-prs", ws, itemId] }); void queries.invalidateQueries({ queryKey: ["task-workspace-prs"] }); };
  const prs = useQuery({ queryKey: ["task-prs", ws, itemId], queryFn: () => api.tasksGitHub.listTaskPrs({ workspaceId: ws, itemId }), enabled: !!ws });
  const releases = useQuery({ queryKey: ["task-item-releases", ws, itemId], queryFn: () => api.tasksHistory.listTaskItemReleases({ workspaceId: ws, itemId }), enabled: !!ws });
  const [repoId, setRepoId] = useState("");
  const [input, setInput] = useState("");
  const [unlinking, setUnlinking] = useState<string | null>(null);
  const chosenRepo = repoId || repos[0]?.id || "";
  const target = parseTarget(input, repos, chosenRepo);
  const ready = !!target && "repoId" in target;
  const isUrl = PR_URL.test(input);
  const link = useMutation({
    mutationFn: () => ready ? api.tasksGitHub.linkTaskPr({ workspaceId: ws, itemId, repoId: target.repoId, number: target.number }) : Promise.reject(new Error("invalid")),
    onSuccess: () => { setInput(""); refresh(); },
  });
  const unlink = useMutation({
    mutationFn: (prId: string) => api.tasksGitHub.unlinkTaskPr({ workspaceId: ws, itemId, prId }),
    onSuccess: () => { setUnlinking(null); refresh(); },
  });
  const prRows = prs.data?.prs ?? [];
  const releaseRows = releases.data?.releases ?? [];
  const error = prs.error ?? link.error ?? unlink.error ?? releases.error;
  const loading = prs.isLoading || releases.isLoading;
  if (!error && !loading && prRows.length === 0 && releaseRows.length === 0 && !(canWrite && repos.length > 0)) return null;
  return (
    <Card title={t("PR & Release")}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      <PrConnectNotice show={prRows.some((p) => p.state === "open" && !p.draft)} />
      {loading ? <Skeleton /> : (
        <div className="space-y-2">
          {prRows.length === 0 && releaseRows.length === 0 && <Empty>{t("Chưa có PR nào gắn với task này.")}</Empty>}
          {prRows.map((pr) => (
            <PrCard key={pr.id} pr={pr} repo={byId.get(pr.repoId)}
              actions={canWrite && (
                <button className="btn-ghost px-2" title={t("Bỏ gắn")} aria-label={t("Bỏ gắn")} disabled={unlink.isPending} onClick={() => setUnlinking(pr.id)}><Unlink size={14} /></button>
              )} />
          ))}
          {releaseRows.map((r) => (
            <Link key={r.id} to="/releases/$releaseId" params={{ releaseId: r.id }}
              className="flex flex-wrap items-center gap-2 rounded-md border border-line bg-surface p-2 text-sm hover:bg-surface-2">
              <span className="mono font-semibold">{r.version}</span>
              {r.status === "published" ? <Badge tone="emerald">{t("Đã publish · bản {n}", { n: r.revision })}</Badge> : <Badge tone="amber">{t("Nháp")}</Badge>}
              <span className="min-w-0 flex-1 truncate">{r.title}</span>
              <span className="text-xs text-fg-subtle"><RelTime at={r.publishedAt ?? r.updatedAt} /></span>
            </Link>
          ))}
        </div>
      )}
      {canWrite && repos.length > 0 && (
        <form className="mt-3 flex flex-wrap gap-2" onSubmit={(e) => { e.preventDefault(); if (ready) link.mutate(); }}>
          {!isUrl && (
            <select className="input w-auto" value={chosenRepo} onChange={(e) => setRepoId(e.target.value)} aria-label={t("Repo")}>
              {repos.map((r) => <option key={r.id} value={r.id}>{r.owner}/{r.name}</option>)}
            </select>
          )}
          <input className="input w-auto min-w-40 flex-1" placeholder={t("Dán link PR hoặc số PR")} aria-label={t("Dán link PR hoặc số PR")} value={input} onChange={(e) => setInput(e.target.value)} />
          <button className="btn-ghost" disabled={!ready || link.isPending}>{t("Gắn PR")}</button>
          {target && "error" in target && <div className="w-full text-xs text-danger">{target.error}</div>}
        </form>
      )}
      {unlinking && (
        <ConfirmDialog title={t("Bỏ gắn PR")} action={t("OK")} busy={unlink.isPending} onConfirm={() => unlink.mutate(unlinking)} onClose={() => setUnlinking(null)}>
          <p>{t("PR sẽ không còn gắn với task này.")}</p>
        </ConfirmDialog>
      )}
    </Card>
  );
}

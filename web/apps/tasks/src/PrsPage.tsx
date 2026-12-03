import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Empty, ErrorBox, GitHubConnect, PageHeader, Skeleton, t, useGitHubStatus, useWorkspaceId } from "@copilot/ui";
import { PrCard, useRepos } from "./PrCard";

const STATES = ["open", "merged", "closed", ""] as const;

function stateFilterLabel(state: string): string {
  return state === "open" ? t("Đang mở") : state === "merged" ? t("Đã merge") : state === "closed" ? t("Đã đóng") : t("Tất cả");
}

export function PrsPage() {
  const ws = useWorkspaceId();
  const [state, setState] = useState<string>("open");
  const [search, setSearch] = useState("");
  const status = useGitHubStatus();
  const { repos, byId } = useRepos();
  const prs = useQuery({
    queryKey: ["task-workspace-prs", ws, state],
    queryFn: () => api.tasksGitHub.listTaskPrs({ workspaceId: ws, state, limit: 200 }),
    enabled: !!ws,
  });
  const needle = search.trim().toLowerCase();
  const rows = (prs.data?.prs ?? []).filter((p) => !needle || `${p.repo}#${p.number} ${p.title} ${p.authorLogin} ${p.headRef}`.toLowerCase().includes(needle));
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <PageHeader title={t("Pull request")}>{t("PR của mọi repo đã gắn với workspace, mới hoạt động nhất ở trên.")}</PageHeader>
      {status.data && !status.data.userLogin && (
        <div className="mb-4 rounded-md border border-line bg-surface p-3 text-sm">
          <div className="mb-2 text-fg-muted">{t("Nối tài khoản GitHub để merge nhân danh bạn.")}</div>
          <GitHubConnect />
        </div>
      )}
      <div className="mb-3 flex flex-wrap gap-2">
        <input className="input flex-1" placeholder={t("Tìm theo repo, số, tiêu đề, tác giả, nhánh")} value={search} onChange={(e) => setSearch(e.target.value)} />
        <select className="input w-auto" value={state} onChange={(e) => setState(e.target.value)} aria-label={t("Trạng thái")}>
          {STATES.map((s) => <option key={s || "all"} value={s}>{stateFilterLabel(s)}</option>)}
        </select>
      </div>
      <ErrorBox error={prs.error ? errorMessage(prs.error) : null} />
      {prs.isLoading ? <Skeleton rows={6} /> : rows.length === 0 ? (
        <Empty>{repos.length === 0 ? t("Workspace chưa gắn repo GitHub nào. Quản trị viên thêm ở Admin Dashboard → Task.") : t("Không có PR nào.")}</Empty>
      ) : (
        <div className="space-y-2">{rows.map((pr) => <PrCard key={pr.id} pr={pr} repo={byId.get(pr.repoId)} />)}</div>
      )}
    </div>
  );
}

import { useState, type ReactNode } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ChevronDown, ChevronRight, ExternalLink, GitMerge } from "lucide-react";
import { api, errorMessage, errorReason, type TaskGitHubRepo, type TaskPr, type TaskPrReview } from "@copilot/client";
import { Badge, ConfirmDialog, Empty, ErrorBox, GitHubConnect, InfoTip, RelTime, Skeleton, t, useGitHubStatus, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { useProjectCan } from "./projectCan";
import { useProject } from "./ProjectScope";

type Tone = "slate" | "sky" | "amber" | "rose" | "emerald" | "violet";

const STATE_TONE: Record<string, Tone> = { open: "sky", merged: "violet", closed: "slate" };
const CHECK_TONE: Record<string, Tone> = { success: "emerald", failure: "rose", pending: "amber", none: "slate" };
const VERDICT_TONE: Record<string, Tone> = { approve: "emerald", changes: "rose", comment: "slate" };

export function useRepos() {
  const ws = useWorkspaceId();
  const query = useQuery({ queryKey: ["task-github-repos", ws], queryFn: () => api.tasksGitHub.listTaskGitHubRepos({ workspaceId: ws }), enabled: !!ws, staleTime: 60_000 });
  const repos = query.data?.repos ?? [];
  return { repos, byId: new Map<string, TaskGitHubRepo>(repos.map((r) => [r.id, r])) };
}

export function methodLabel(method: string): string {
  return method === "merge" ? t("Merge commit") : method === "squash" ? t("Squash and merge") : method === "rebase" ? t("Rebase and merge") : method;
}

function stateLabel(state: string): string {
  return state === "open" ? t("Đang mở") : state === "merged" ? t("Đã merge") : state === "closed" ? t("Đã đóng") : state;
}

function checksLabel(checks: string): string {
  return checks === "success" ? t("Check đạt") : checks === "failure" ? t("Check lỗi") : checks === "pending" ? t("Check đang chạy") : t("Chưa có check");
}

function verdictLabel(verdict: string): string {
  return verdict === "approve" ? t("Đồng ý") : verdict === "changes" ? t("Cần sửa") : t("Nhận xét");
}

export function PrConnectNotice({ show, flush }: { show: boolean; flush?: boolean }) {
  const can = useProjectCan();
  const status = useGitHubStatus(useProject().id);
  const tokenMode = status.data?.kind === "token";
  if (!show || tokenMode || !can("tasks.merge") || !status.data?.globalConnectionId || status.data.userLogin) return null;
  return (
    <div className={flush ? "rounded-md border border-line bg-surface p-3 text-sm" : "mb-3 rounded-md border border-line bg-surface p-3 text-sm"}>
      <div className="mb-2 text-fg-muted">{t("Nối tài khoản GitHub để merge nhân danh bạn.")}</div>
      <GitHubConnect />
    </div>
  );
}

export function PrCard({ pr, repo, actions }: { pr: TaskPr; repo?: TaskGitHubRepo; actions?: ReactNode }) {
  const [open, setOpen] = useState(false);
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div className="flex flex-wrap items-start gap-2">
        <button className="btn-ghost px-1 py-0.5" onClick={() => setOpen(!open)} aria-label={t("Xem review")}>{open ? <ChevronDown size={14} /> : <ChevronRight size={14} />}</button>
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <span className="mono text-xs text-fg-muted">{pr.repo}#{pr.number}</span>
            <a href={pr.url} target="_blank" rel="noopener noreferrer" className="min-w-0 truncate font-medium hover:underline">{pr.title}</a>
            <ExternalLink size={12} className="shrink-0 text-fg-subtle" />
          </div>
          <div className="mt-1 flex flex-wrap items-center gap-2 text-xs text-fg-muted">
            <Badge tone={STATE_TONE[pr.state] ?? "slate"}>{stateLabel(pr.state)}</Badge>
            {pr.draft && <Badge tone="amber">{t("Nháp")}</Badge>}
            {pr.state === "open" && <Badge tone={CHECK_TONE[pr.checks] ?? "slate"}>{checksLabel(pr.checks)}</Badge>}
            {pr.state === "open" && pr.mergeable === false && <Badge tone="rose">{t("Có xung đột")}</Badge>}
            <span>{t("{n} review", { n: pr.reviewRounds })}</span>
            {pr.changesRequestedRounds > 0 && <span className="text-danger">{t("{n} lần yêu cầu sửa", { n: pr.changesRequestedRounds })}</span>}
            {pr.authorLogin && <span>@{pr.authorLogin}</span>}
            <span className="mono">{pr.headRef}</span>
            {pr.linkedBy && <span>{pr.linkedBy === "auto" ? t("gắn tự động") : t("gắn tay")}</span>}
            <span className="ml-auto"><RelTime at={pr.updatedAt} /></span>
          </div>
          {pr.state === "merged" && (
            <div className="mt-1 text-xs text-fg-muted">
              {t("Merge bởi @{who} ({via})", { who: pr.mergedBy || "?", via: pr.mergeVia === "site" ? t("trên site") : "GitHub" })}
              {pr.mergeMethod && ` · ${methodLabel(pr.mergeMethod)}`} · <RelTime at={pr.mergedAt} />
            </div>
          )}
        </div>
        <div className="flex shrink-0 flex-wrap items-center gap-2">
          <MergeButton pr={pr} repo={repo} />
          {actions}
        </div>
      </div>
      {open && <Reviews prId={pr.id} />}
    </div>
  );
}

function Reviews({ prId }: { prId: string }) {
  const ws = useWorkspaceId();
  const reviews = useQuery({ queryKey: ["task-pr-reviews", ws, prId], queryFn: () => api.tasksGitHub.listTaskPrReviews({ workspaceId: ws, prId }), enabled: !!ws });
  const rows = reviews.data?.reviews ?? [];
  return (
    <div className="mt-3 border-t border-line pt-3">
      <ErrorBox error={reviews.error ? errorMessage(reviews.error) : null} />
      {reviews.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? <Empty>{t("Chưa có review.")}</Empty> : (
        <ol className="space-y-3">{rows.map((r) => <Review key={r.id} review={r} />)}</ol>
      )}
    </div>
  );
}

function Review({ review }: { review: TaskPrReview }) {
  const findings = countFindings(review.findingsJson);
  return (
    <li>
      <div className="flex flex-wrap items-center gap-2 text-xs text-fg-muted">
        <Badge tone={VERDICT_TONE[review.verdict] ?? "slate"}>{verdictLabel(review.verdict)}</Badge>
        <Badge tone={review.source === "site" ? "violet" : "slate"}>{review.source === "site" ? t("Site") : "GitHub"}</Badge>
        <span className="font-medium text-fg">{review.source === "github" ? `@${review.author}` : review.author}</span>
        {findings > 0 && <span>{t("{n} phát hiện", { n: findings })}</span>}
        {review.headSha && <span className="mono">{review.headSha.slice(0, 7)}</span>}
        <span className="ml-auto"><RelTime at={review.submittedAt} /></span>
      </div>
      {review.body && <div className="mt-1"><Markdown text={review.body} /></div>}
    </li>
  );
}

function countFindings(json: string): number {
  try {
    const value: unknown = JSON.parse(json || "[]");
    return Array.isArray(value) ? value.length : 0;
  } catch {
    return 0;
  }
}

function MergeButton({ pr, repo }: { pr: TaskPr; repo?: TaskGitHubRepo }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const status = useGitHubStatus(useProject().id);
  const tokenLogin = status.data?.kind === "token" ? status.data.name : "";
  const actor = tokenLogin || status.data?.userLogin || "";
  const queries = useQueryClient();
  const methods = repo?.allowedMethods ?? [];
  const [method, setMethod] = useState("");
  const [asking, setAsking] = useState(false);
  const chosen = methods.includes(method) ? method : methods[0] ?? "";
  const reload = () => Promise.all([
    queries.invalidateQueries({ queryKey: ["task-prs"] }),
    queries.invalidateQueries({ queryKey: ["task-workspace-prs"] }),
  ]);
  const merge = useMutation({
    mutationFn: () => api.tasksGitHub.mergeTaskPr({ workspaceId: ws, prId: pr.id, method: chosen, expectedHeadSha: pr.headSha }),
    onSuccess: () => { setAsking(false); void reload(); },
    onError: (e) => { if (errorReason(e) === "TASKS_GITHUB_HEAD_CHANGED") { setAsking(false); void reload(); } },
  });
  if (!can("tasks.merge") || pr.state !== "open" || pr.draft || pr.mergeable === false || methods.length === 0) return null;
  if (!tokenLogin && status.data && !status.data.userLogin) return <button className="btn-primary" disabled title={t("Nối GitHub ở đầu trang để merge.")}><GitMerge size={14} />{t("Đồng ý merge")}</button>;
  const headChanged = merge.error && errorReason(merge.error) === "TASKS_GITHUB_HEAD_CHANGED";
  return (
    <>
      <button className="btn-primary" disabled={!actor || merge.isPending} onClick={() => { merge.reset(); setAsking(true); }}><GitMerge size={14} />{t("Đồng ý merge")}</button>
      {headChanged && <div className="w-full text-xs text-danger">{t("PR vừa có commit mới nên chưa merge. Danh sách đã tải lại; xem lại thay đổi rồi bấm merge lần nữa.")}</div>}
      {asking && (
        <ConfirmDialog title={t("Merge pull request?")} action={t("Merge")} busy={merge.isPending} onConfirm={() => merge.mutate()} onClose={() => setAsking(false)}>
          <div className="space-y-3">
            <div className="flex items-start gap-1.5">
              <span>{t("Merge {repo}#{n} vào nhánh đích trên GitHub, nhân danh @{login}.", { repo: pr.repo, n: pr.number, login: actor })}</span>
              {tokenLogin && <InfoTip label={t("Hướng dẫn")} align="right">{t("Workspace dùng token GitHub: merge chạy dưới tài khoản chủ token, dòng thời gian ghi người bấm.")}</InfoTip>}
            </div>
            <div className="mono text-xs">{pr.title}</div>
            <label className="block space-y-1">
              <span>{t("Cách merge")}</span>
              <select className="input" value={chosen} onChange={(e) => setMethod(e.target.value)}>
                {methods.map((m) => <option key={m} value={m}>{methodLabel(m)}</option>)}
              </select>
            </label>
            <div className="text-xs">{t("Commit head: {sha}. Nếu PR có commit mới, GitHub sẽ từ chối.", { sha: pr.headSha.slice(0, 7) })}</div>
            {merge.error && !headChanged && <ErrorBox error={errorMessage(merge.error)} />}
          </div>
        </ConfirmDialog>
      )}
    </>
  );
}

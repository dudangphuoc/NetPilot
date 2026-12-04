import { Link, useNavigate } from "@tanstack/react-router";
import { useMutation, useQuery } from "@tanstack/react-query";
import { ArrowLeft } from "lucide-react";
import { api, errorMessage, type TaskRelease } from "@copilot/client";
import { Card, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { useProject } from "./ProjectScope";
import { ReleaseDocuments, ReleaseMeta, type ReleaseKind } from "./ReleaseDocuments";
import { day, ReleaseBadge } from "./ReleasesPage";
import { useProjectCan } from "./projectCan";

const kinds: ReleaseKind[] = [
  { key: "changes", label: "Thay đổi" },
  { key: "user_guide", label: "Hướng dẫn sử dụng" },
  { key: "cheat_sheet", label: "Tóm tắt nhanh" },
];

export function ReleasePage({ releaseId }: { releaseId: string }) {
  const ws = useWorkspaceId();
  const release = useQuery({ queryKey: ["task-release", ws, releaseId], queryFn: () => api.tasksHistory.getTaskRelease({ workspaceId: ws, id: releaseId }), enabled: !!ws });
  const row = release.data?.release;
  const projectId = useProject().id;
  return (
    <div className="page">
      <div className="page-body">
      <div className="flex min-h-9 flex-wrap items-center gap-2">
        <Link to="/p/$projectId/releases" params={{ projectId }} className="btn-ghost px-2" title={t("Danh sách release")} aria-label={t("Danh sách release")}><ArrowLeft size={14} /></Link>
        {row && <>
          <h1 className="mono truncate text-lg font-semibold">{row.version}</h1>
          <ReleaseBadge release={row} />
          <span className="ml-auto text-xs text-fg-muted">
            {day(row.rangeFrom)} → {day(row.rangeTo)} · {row.status === "published" ? <>{t("Publish")} <RelTime at={row.publishedAt} /></> : <>{t("Cập nhật")} <RelTime at={row.updatedAt} /></>}
          </span>
        </>}
      </div>
      <ErrorBox error={release.error ? errorMessage(release.error) : null} />
      {release.isLoading ? <Skeleton rows={8} /> : row && (
        <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_18rem]">
          <div className="flex min-w-0 flex-col gap-4">
            {row.status === "published" ? <Published release={row} /> : <ReleaseMeta key={`${row.id}:${row.updatedAt?.seconds ?? 0n}`} release={row} />}
            <ReleaseDocuments key={`${row.id}:${row.updatedAt?.seconds ?? 0n}`} release={row} kinds={kinds} />
            <Sources release={row} />
          </div>
          <Revisions release={row} />
        </div>
      )}
      </div>
    </div>
  );
}

function Published({ release }: { release: TaskRelease }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const navigate = useNavigate();
  const projectId = useProject().id;
  const revise = useMutation({
    mutationFn: () => api.tasksHistory.saveTaskReleaseDraft({
      workspaceId: ws, projectId: release.projectId, version: release.version, title: release.title, body: release.body, manualNotes: release.manualNotes,
      from: release.rangeFrom, to: release.rangeTo,
    }),
    onSuccess: (r) => { if (r.release) void navigate({ to: "/p/$projectId/releases/$releaseId", params: { projectId, releaseId: r.release.id } }); },
  });
  return (
    <Card title={release.title} actions={can("tasks.write") && <button className="btn-ghost" disabled={revise.isPending} onClick={() => revise.mutate()}>{t("Sửa (tạo bản sửa mới)")}</button>}>
      <ErrorBox error={revise.error ? errorMessage(revise.error) : null} />
      {release.manualNotes && <div className="mt-3 border-t border-line pt-3"><div className="mb-1 text-xs font-semibold text-fg-subtle">{t("Ghi chú tay")}</div><Markdown text={release.manualNotes} /></div>}
    </Card>
  );
}

function Sources({ release }: { release: TaskRelease }) {
  const projectId = useProject().id;
  if (release.pullRequests.length === 0 && release.tasks.length === 0) return null;
  return (
    <Card title={t("Dữ liệu đã gom")}>
      <div className="grid gap-4 text-sm md:grid-cols-2">
        <div>
          <div className="mb-1 text-xs font-semibold uppercase tracking-wide text-fg-subtle">{t("PR đã merge ({n})", { n: release.pullRequests.length })}</div>
          <ul className="space-y-1">
            {release.pullRequests.map((p) => (
              <li key={`${p.repo}#${p.number}`}><a className="mono text-xs text-primary hover:underline" href={p.url} target="_blank" rel="noopener noreferrer">{p.repo}#{p.number}</a> {p.title}</li>
            ))}
          </ul>
        </div>
        <div>
          <div className="mb-1 text-xs font-semibold uppercase tracking-wide text-fg-subtle">{t("Task thay đổi ({n})", { n: release.tasks.length })}</div>
          <ul className="space-y-1">
            {release.tasks.map((task) => (
              <li key={task.itemId}><Link to="/p/$projectId/i/$itemId" params={{ projectId, itemId: task.itemId }} className="mono text-xs text-primary hover:underline">{task.key}</Link> {task.summary}</li>
            ))}
          </ul>
        </div>
      </div>
    </Card>
  );
}

function Revisions({ release }: { release: TaskRelease }) {
  const ws = useWorkspaceId();
  const projectId = useProject().id;
  const list = useQuery({
    queryKey: ["task-releases", ws, "version", release.projectId, release.version],
    queryFn: () => api.tasksHistory.listTaskReleases({ workspaceId: ws, projectId: release.projectId, version: release.version, limit: 100 }),
    enabled: !!ws,
  });
  const rows = list.data?.releases ?? [];
  return (
    <Card title={t("Lịch sử sửa")}>
      <ErrorBox error={list.error ? errorMessage(list.error) : null} />
      {list.isLoading ? <Skeleton rows={3} /> : (
        <ol className="space-y-1 text-sm">
          {rows.map((r) => (
            <li key={r.id}>
              <Link to="/p/$projectId/releases/$releaseId" params={{ projectId, releaseId: r.id }}
                className={r.id === release.id ? "flex items-center gap-2 rounded-md bg-surface-2 px-2 py-1" : "flex items-center gap-2 rounded-md px-2 py-1 hover:bg-surface-2"}>
                <ReleaseBadge release={r} />
                <span className="ml-auto text-xs text-fg-subtle"><RelTime at={r.publishedAt ?? r.updatedAt} /></span>
              </Link>
            </li>
          ))}
        </ol>
      )}
    </Card>
  );
}

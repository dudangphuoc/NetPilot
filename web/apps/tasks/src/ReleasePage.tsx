import { useState } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Sparkles } from "lucide-react";
import { api, errorMessage, type TaskRelease } from "@copilot/client";
import { Card, ConfirmDialog, ErrorBox, Field, RelTime, Skeleton, t, useCan, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { MarkdownEditor } from "./MarkdownEditor";
import { timestampFromDate } from "@bufbuild/protobuf/wkt";
import { day, ReleaseBadge } from "./ReleasesPage";

function rangeStart(release: TaskRelease) {
  return release.rangeFrom ?? timestampFromDate(new Date(0));
}

export function ReleasePage({ releaseId }: { releaseId: string }) {
  const ws = useWorkspaceId();
  const release = useQuery({ queryKey: ["task-release", ws, releaseId], queryFn: () => api.tasksHistory.getTaskRelease({ workspaceId: ws, id: releaseId }), enabled: !!ws });
  const row = release.data?.release;
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <Link to="/releases" className="mb-2 inline-flex items-center gap-1 text-xs text-fg-muted hover:text-fg"><ArrowLeft size={14} />{t("Danh sách release")}</Link>
      <ErrorBox error={release.error ? errorMessage(release.error) : null} />
      {release.isLoading ? <Skeleton rows={8} /> : row && (
        <div className="grid gap-4 xl:grid-cols-[1fr_18rem]">
          <div className="min-w-0 space-y-4">
            <div>
              <div className="flex flex-wrap items-center gap-2"><span className="mono text-lg font-semibold">{row.version}</span><ReleaseBadge release={row} /></div>
              <div className="text-xs text-fg-muted">
                {day(row.rangeFrom)} → {day(row.rangeTo)} · {row.status === "published" ? <>{t("Publish")} <RelTime at={row.publishedAt} /></> : <>{t("Cập nhật")} <RelTime at={row.updatedAt} /></>}
              </div>
            </div>
            {row.status === "draft" ? <DraftEditor key={`${row.id}:${row.updatedAt?.seconds ?? 0n}`} release={row} /> : <Published release={row} />}
            <Sources release={row} />
          </div>
          <Revisions release={row} />
        </div>
      )}
    </div>
  );
}

function Published({ release }: { release: TaskRelease }) {
  const ws = useWorkspaceId();
  const can = useCan();
  const navigate = useNavigate();
  const revise = useMutation({
    mutationFn: () => api.tasksHistory.saveTaskReleaseDraft({
      workspaceId: ws, projectId: release.projectId, version: release.version, title: release.title, body: release.body, manualNotes: release.manualNotes,
      from: rangeStart(release), to: release.rangeTo,
    }),
    onSuccess: (r) => { if (r.release) void navigate({ to: "/releases/$releaseId", params: { releaseId: r.release.id } }); },
  });
  return (
    <Card title={release.title} actions={can("tasks.write") && <button className="btn-ghost" disabled={revise.isPending} onClick={() => revise.mutate()}>{t("Sửa (tạo bản sửa mới)")}</button>}>
      <ErrorBox error={revise.error ? errorMessage(revise.error) : null} />
      <Markdown text={release.body} />
      {release.manualNotes && <div className="mt-3 border-t border-line pt-3"><div className="mb-1 text-xs font-semibold text-fg-subtle">{t("Ghi chú tay")}</div><Markdown text={release.manualNotes} /></div>}
    </Card>
  );
}

function DraftEditor({ release }: { release: TaskRelease }) {
  const ws = useWorkspaceId();
  const can = useCan();
  const queries = useQueryClient();
  const navigate = useNavigate();
  const [title, setTitle] = useState(release.title);
  const [body, setBody] = useState(release.body);
  const [notes, setNotes] = useState(release.manualNotes);
  const [instructions, setInstructions] = useState("");
  const [confirming, setConfirming] = useState(false);
  const dirty = title !== release.title || body !== release.body || notes !== release.manualNotes;
  const base = { workspaceId: ws, projectId: release.projectId, version: release.version, from: rangeStart(release), to: release.rangeTo };
  const reload = (r: { release?: TaskRelease }) => {
    void queries.invalidateQueries({ queryKey: ["task-releases", ws] });
    if (r.release && r.release.id !== release.id) void navigate({ to: "/releases/$releaseId", params: { releaseId: r.release.id } });
    else void queries.invalidateQueries({ queryKey: ["task-release", ws, release.id] });
  };
  const save = useMutation({ mutationFn: () => api.tasksHistory.saveTaskReleaseDraft({ ...base, title, body, manualNotes: notes }), onSuccess: reload });
  const draft = useMutation({ mutationFn: () => api.tasksHistory.draftTaskRelease({ ...base, manualNotes: notes, instructions }), onSuccess: reload });
  const publish = useMutation({
    mutationFn: () => api.tasksHistory.publishTaskRelease({ workspaceId: ws, id: release.id }),
    onSuccess: (r) => { setConfirming(false); reload(r); },
  });
  const error = save.error ?? draft.error ?? publish.error;
  const busy = save.isPending || draft.isPending || publish.isPending;
  const writable = can("tasks.write");
  return (
    <Card title={t("Bản nháp")}>
      <ErrorBox error={error ? errorMessage(error) : null} />
      <fieldset disabled={!writable || busy} className="space-y-3">
        <Field label={t("Tiêu đề")}><input className="input" value={title} onChange={(e) => setTitle(e.target.value)} /></Field>
        <Field label={t("Nội dung (Markdown)")}><MarkdownEditor value={body} onChange={setBody} tall /></Field>
        <Field label={t("Ghi chú tay")}><textarea className="input min-h-20" value={notes} onChange={(e) => setNotes(e.target.value)} /></Field>
        <div className="flex flex-wrap items-end gap-2">
          <div className="min-w-48 flex-1"><Field label={t("Yêu cầu thêm cho Copilot (tuỳ chọn)")}><input className="input" value={instructions} onChange={(e) => setInstructions(e.target.value)} /></Field></div>
          <button className="btn-ghost" onClick={() => draft.mutate()}><Sparkles size={14} />{draft.isPending ? t("Copilot đang soạn…") : t("Nhờ Copilot soạn")}</button>
        </div>
      </fieldset>
      {draft.isIdle && dirty && <div className="mt-2 text-xs text-fg-subtle">{t("Nhờ Copilot soạn sẽ thay nội dung hiện tại.")}</div>}
      <div className="mt-3 flex flex-wrap justify-end gap-2">
        <button className="btn-ghost" disabled={!writable || !dirty || busy} onClick={() => { setTitle(release.title); setBody(release.body); setNotes(release.manualNotes); }}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!writable || !dirty || busy} onClick={() => save.mutate()}>{t("Lưu nháp")}</button>
        {can("tasks.admin") && (
          <button className="btn-danger" disabled={dirty || busy || !release.body.trim()} title={dirty ? t("Lưu trước khi publish") : undefined} onClick={() => setConfirming(true)}>{t("Publish")}</button>
        )}
      </div>
      {confirming && (
        <ConfirmDialog title={t("Publish release {v}?", { v: release.version })} action={t("Publish")} confirmText={release.version} busy={publish.isPending}
          onConfirm={() => publish.mutate()} onClose={() => setConfirming(false)}>
          {t("Bản publish không sửa được; muốn đổi về sau phải tạo bản sửa mới của cùng phiên bản.")}
        </ConfirmDialog>
      )}
    </Card>
  );
}

function Sources({ release }: { release: TaskRelease }) {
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
              <li key={task.itemId}><Link to="/i/$itemId" params={{ itemId: task.itemId }} className="mono text-xs text-primary hover:underline">{task.key}</Link> {task.summary}</li>
            ))}
          </ul>
        </div>
      </div>
    </Card>
  );
}

function Revisions({ release }: { release: TaskRelease }) {
  const ws = useWorkspaceId();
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
              <Link to="/releases/$releaseId" params={{ releaseId: r.id }}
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

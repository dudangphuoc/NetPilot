import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { timestampDate } from "@bufbuild/protobuf/wkt";
import { Pencil, Trash2 } from "lucide-react";
import { api, errorMessage, type TaskCommentV2 } from "@copilot/client";
import { Badge, Card, ConfirmDialog, cx, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { ActivityList, useTaskActivity } from "./task/TaskActivity";
import { Markdown } from "./Markdown";
import { RichTextEditor } from "./editor/RichTextEditor";
import { SourceBadge } from "./SourceBadge";

export function TaskComments({ itemId, version, canWrite }: { itemId: string; version: number; canWrite: boolean }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const key = ["task-comments", ws, itemId];
  const refresh = () => void queries.invalidateQueries({ queryKey: key });
  const comments = useQuery({ queryKey: key, queryFn: () => api.tasksDetail.listTaskCommentsV2({ workspaceId: ws, itemId, limit: 500 }), enabled: !!ws });
  const [body, setBody] = useState("");
  const add = useMutation({
    mutationFn: () => api.tasks.addTaskComment({ workspaceId: ws, itemId, body }),
    onSuccess: () => { setBody(""); refresh(); },
  });
  const rows = comments.data?.comments ?? [];
  const submit = () => { if (body.trim() && !add.isPending) add.mutate(); };
  const activity = useTaskActivity(itemId, version);
  const [tab, setTab] = useState<"comments" | "activity">("comments");
  const tabClass = (on: boolean) => cx("inline-flex h-9 items-center border-b-2 px-1 text-sm leading-none", on ? "border-primary font-semibold text-fg" : "border-transparent font-medium text-fg-muted hover:text-fg");
  const title = (
    <span role="tablist" className="flex h-9 items-center gap-4">
      <button type="button" role="tab" data-pc="tab" aria-selected={tab === "comments"} className={tabClass(tab === "comments")} onClick={() => setTab("comments")}>
        {rows.length > 0 ? t("Bình luận ({n})", { n: rows.length }) : t("Bình luận")}
      </button>
      <button type="button" role="tab" data-pc="tab" aria-selected={tab === "activity"} className={tabClass(tab === "activity")} onClick={() => setTab("activity")}>
        {t("Hoạt động ({n})", { n: activity.entries.length })}
      </button>
    </span>
  );
  if (tab === "activity") return <Card title={title}><ActivityList activity={activity} /></Card>;
  return (
    <Card title={title}>
      <ErrorBox error={comments.error ? errorMessage(comments.error) : null} />
      {comments.isLoading ? <Skeleton /> : rows.length === 0 ? <p className="text-sm text-fg-subtle">{t("Chưa có bình luận nào.")}</p> : (
        <ol className="space-y-3">{rows.map((c) => <Comment key={c.id} comment={c} onChanged={refresh} />)}</ol>
      )}
      {canWrite && (
        <form className="mt-4 space-y-2 border-t border-line pt-3" onSubmit={(e) => { e.preventDefault(); submit(); }}>
          <ErrorBox error={add.error ? errorMessage(add.error) : null} />
          <RichTextEditor value={body} onChange={setBody} placeholder={t("Viết bình luận (Markdown)…")} upload={{ workspaceId: ws, itemId }} onSubmit={submit} />
          <div className="flex justify-end"><button data-pc="send" className="btn-primary" disabled={!body.trim() || add.isPending}>{t("Gửi")}</button></div>
        </form>
      )}
    </Card>
  );
}

function Comment({ comment, onChanged }: { comment: TaskCommentV2; onChanged: () => void }) {
  const ws = useWorkspaceId();
  const [draft, setDraft] = useState<string | null>(null);
  const [asking, setAsking] = useState(false);
  const update = useMutation({
    mutationFn: (body: string) => api.tasksDetail.updateTaskComment({ workspaceId: ws, commentId: comment.id, body }),
    onSuccess: () => { setDraft(null); onChanged(); },
  });
  const remove = useMutation({
    mutationFn: () => api.tasksDetail.deleteTaskComment({ workspaceId: ws, commentId: comment.id }),
    onSuccess: onChanged,
  });
  const save = () => { if (draft !== null && draft.trim() && !update.isPending) update.mutate(draft); };
  const error = update.error ?? remove.error;
  return (
    <li className="border-t border-line pt-3 first:border-t-0 first:pt-0">
      <div className="mb-1 flex min-h-7 flex-wrap items-center gap-2 text-xs text-fg-muted">
        <span className="font-medium text-fg">{comment.authorName || t("Không rõ người viết")}</span>
        {comment.source === "jira" ? <Badge tone="sky">{t("Jira")}</Badge> : <SourceBadge source={comment.source} externalId={comment.externalId} />}
        <RelTime at={comment.at} />
        {comment.editedAt && !comment.deleted && <span className="text-fg-subtle" title={timestampDate(comment.editedAt).toLocaleString()}>{t("đã sửa")}</span>}
        {draft === null && !comment.deleted && (comment.canEdit || comment.canDelete) && (
          <span className="ml-auto flex gap-0.5">
            {comment.canEdit && <button type="button" className="btn-ghost h-7 px-1.5" title={t("Sửa bình luận")} aria-label={t("Sửa bình luận")}
              onClick={() => { update.reset(); setDraft(comment.body); }}><Pencil size={13} /></button>}
            {comment.canDelete && <button type="button" className="btn-ghost h-7 px-1.5" title={t("Xoá bình luận")} aria-label={t("Xoá bình luận")} disabled={remove.isPending}
              onClick={() => setAsking(true)}><Trash2 size={13} /></button>}
          </span>
        )}
      </div>
      {asking && (
        <ConfirmDialog title={t("Xoá bình luận")} action={t("OK")} busy={remove.isPending} onConfirm={() => { setAsking(false); remove.mutate(); }} onClose={() => setAsking(false)}>
          <p>{t("Xoá bình luận này?")}</p>
        </ConfirmDialog>
      )}
      <ErrorBox error={error ? errorMessage(error) : null} />
      {comment.deleted ? <p className="text-sm italic text-fg-subtle">{t("Bình luận đã xoá")}</p>
        : draft !== null ? (
          <div className="space-y-2">
            <RichTextEditor value={draft} onChange={setDraft} autoFocus upload={{ workspaceId: ws, itemId: comment.itemId }} onSubmit={save} />
            <div className="flex justify-end gap-2">
              <button type="button" className="btn-ghost" disabled={update.isPending} onClick={() => setDraft(null)}>{t("Huỷ")}</button>
              <button type="button" className="btn-primary" disabled={!draft.trim() || update.isPending} onClick={save}>{t("Lưu")}</button>
            </div>
          </div>
        ) : <Markdown text={comment.body} />}
      {!comment.deleted && <PushRefused error={comment.pushError} />}
    </li>
  );
}

export function PushRefused({ error }: { error: string }) {
  if (!error) return null;
  const reason = error.startsWith("jira ") ? error.slice(5) : error;
  return (
    <div className="mt-1 flex flex-wrap items-center gap-2 text-xs">
      <span className="badge bg-red-100 text-red-700">{t("Jira từ chối")}</span>
      <span className="text-fg-muted">{reason}</span>
    </div>
  );
}

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskComment } from "@copilot/client";
import { Empty, ErrorBox, RelTime, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "./Markdown";
import { MarkdownEditor } from "./MarkdownEditor";
import { SourceBadge } from "./SourceBadge";
import { useProjectCan } from "./projectCan";

export function TaskComments({ itemId }: { itemId: string }) {
  const ws = useWorkspaceId();
  const can = useProjectCan();
  const queries = useQueryClient();
  const key = ["task-comments", ws, itemId];
  const comments = useQuery({ queryKey: key, queryFn: () => api.tasks.listTaskComments({ workspaceId: ws, itemId, limit: 500 }), enabled: !!ws });
  const [body, setBody] = useState("");
  const add = useMutation({
    mutationFn: () => api.tasks.addTaskComment({ workspaceId: ws, itemId, body }),
    onSuccess: () => { setBody(""); void queries.invalidateQueries({ queryKey: key }); },
  });
  const rows = comments.data?.comments ?? [];
  return (
    <div>
      <ErrorBox error={comments.error ? errorMessage(comments.error) : add.error ? errorMessage(add.error) : null} />
      {comments.isLoading ? <Skeleton /> : rows.length === 0 ? <Empty>{t("Chưa có bình luận nào.")}</Empty> : (
        <ol className="space-y-3">{rows.map((c) => <Comment key={c.id} comment={c} />)}</ol>
      )}
      {can("tasks.write") && (
        <form className="mt-3 space-y-2" onSubmit={(e) => { e.preventDefault(); if (body.trim()) add.mutate(); }}>
          <MarkdownEditor value={body} onChange={setBody} placeholder={t("Viết bình luận (Markdown)…")} />
          <div className="flex justify-end"><button className="btn-primary" disabled={!body.trim() || add.isPending}>{t("Gửi")}</button></div>
        </form>
      )}
    </div>
  );
}

function Comment({ comment }: { comment: TaskComment }) {
  return (
    <li className="border-t border-line pt-2 first:border-t-0 first:pt-0">
      <div className="mb-1 flex flex-wrap items-center gap-2 text-xs text-fg-muted">
        <span className="font-medium text-fg">{comment.authorName || t("Không rõ người viết")}</span>
        <SourceBadge source={comment.source} externalId={comment.externalId} />
        <span className="ml-auto"><RelTime at={comment.at} /></span>
      </div>
      <Markdown text={comment.body} />
      <PushRefused error={comment.pushError} />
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

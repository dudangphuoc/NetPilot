import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { FileText, Loader2, Paperclip, Trash2 } from "lucide-react";
import { api, errorMessage, type TaskAttachment } from "@copilot/client";
import { Card, ConfirmDialog, ErrorBox, Skeleton, t, useWorkspaceId } from "@copilot/ui";
import { isImage, useUploads } from "../editor/useUploads";

function size(bytes: bigint): string {
  const n = Number(bytes);
  return n >= 1024 * 1024 ? `${(n / 1024 / 1024).toFixed(1)} MB` : n >= 1024 ? `${Math.round(n / 1024)} KB` : `${n} B`;
}

export function TaskAttachments({ itemId, canWrite }: { itemId: string; canWrite: boolean }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const picker = useRef<HTMLInputElement>(null);
  const key = ["task-attachments", ws, itemId];
  const list = useQuery({ queryKey: key, queryFn: () => api.tasksDetail.listTaskAttachments({ workspaceId: ws, itemId }), enabled: !!ws });
  const uploads = useUploads({ workspaceId: ws, itemId });
  const remove = useMutation({
    mutationFn: (attachmentId: string) => api.tasksDetail.deleteTaskAttachment({ workspaceId: ws, attachmentId }),
    onSettled: () => void queries.invalidateQueries({ queryKey: key }),
  });
  const rows = list.data?.attachments ?? [];
  const images = rows.filter((a) => isImage(a.mediaType));
  const files = rows.filter((a) => !isImage(a.mediaType));
  const add = async (picked: File[]) => { for (const f of picked) await uploads.upload(f, false); };
  const actions = canWrite && (
    <>
      <button type="button" className="btn-ghost h-7 px-2 text-xs" onClick={() => picker.current?.click()}><Paperclip size={12} />{t("Thêm tệp")}</button>
      <input ref={picker} type="file" multiple hidden onChange={(e) => { const picked = [...(e.target.files ?? [])]; e.target.value = ""; void add(picked); }} />
    </>
  );
  return (
    <Card title={rows.length > 0 ? t("Đính kèm ({n})", { n: rows.length }) : t("Đính kèm")} actions={actions}>
      <ErrorBox error={list.error ? errorMessage(list.error) : remove.error ? errorMessage(remove.error) : uploads.error} />
      {uploads.chips.length > 0 && (
        <div className="mb-2 flex flex-wrap gap-1">
          {uploads.chips.map((c) => <span key={c.id} className="badge inline-flex items-center gap-1 bg-sky-100 text-sky-700"><Loader2 size={12} className="animate-spin" />{c.name}</span>)}
        </div>
      )}
      {list.isLoading ? <Skeleton rows={2} /> : rows.length === 0 ? (
        <p className="text-sm text-fg-subtle">{canWrite ? t("Chưa có đính kèm. Dán hoặc kéo ảnh vào mô tả, bình luận, hoặc bấm Thêm tệp.") : t("Chưa có đính kèm.")}</p>
      ) : (
        <div className="space-y-3">
          {images.length > 0 && (
            <div className="grid grid-cols-[repeat(auto-fill,minmax(7rem,1fr))] gap-2">
              {images.map((a) => <Thumb key={a.id} attachment={a} busy={remove.isPending} onDelete={() => remove.mutate(a.id)} />)}
            </div>
          )}
          {files.length > 0 && (
            <ul className="divide-y divide-line rounded-md border border-line">
              {files.map((a) => (
                <li key={a.id} className="flex h-9 items-center gap-2 px-2 text-sm">
                  <FileText size={14} className="shrink-0 text-fg-muted" />
                  <a href={`/files/${a.fileId}`} target="_blank" rel="noopener noreferrer" className="min-w-0 flex-1 truncate hover:underline">{a.name}</a>
                  <span className="shrink-0 text-xs text-fg-subtle">{size(a.sizeBytes)}</span>
                  {a.canDelete && <DeleteButton busy={remove.isPending} onDelete={() => remove.mutate(a.id)} />}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </Card>
  );
}

function Thumb({ attachment, busy, onDelete }: { attachment: TaskAttachment; busy: boolean; onDelete: () => void }) {
  return (
    <figure className="group relative overflow-hidden rounded-md border border-line bg-surface-2">
      <a href={`/files/${attachment.fileId}`} target="_blank" rel="noopener noreferrer" title={attachment.name}>
        <img src={`/files/${attachment.fileId}`} alt={attachment.name} loading="lazy" className="aspect-square w-full object-cover" />
      </a>
      <figcaption className="truncate px-1.5 py-1 text-xs text-fg-muted">{attachment.name}</figcaption>
      {attachment.canDelete && (
        <span className="absolute right-1 top-1 hidden rounded bg-surface group-hover:block group-focus-within:block">
          <DeleteButton busy={busy} onDelete={onDelete} />
        </span>
      )}
    </figure>
  );
}

function DeleteButton({ busy, onDelete }: { busy: boolean; onDelete: () => void }) {
  const [asking, setAsking] = useState(false);
  return (
    <>
    <button type="button" className="btn-ghost h-7 px-1.5" disabled={busy} title={t("Xoá đính kèm")} aria-label={t("Xoá đính kèm")}
      onClick={() => setAsking(true)}><Trash2 size={14} /></button>
    {asking && (
      <ConfirmDialog title={t("Xoá đính kèm")} action={t("OK")} busy={busy} onConfirm={() => { setAsking(false); onDelete(); }} onClose={() => setAsking(false)}>
        <p>{t("Xoá đính kèm này?")}</p>
      </ConfirmDialog>
    )}
    </>
  );
}

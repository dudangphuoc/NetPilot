import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { MoreHorizontal, Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ConfirmDialog, ErrorBox, t } from "@copilot/ui";
import { useProject } from "../ProjectScope";
import { readStored, useInvalidateItems, viewKey } from "../taskData";

export function TaskMenu({ itemId, itemKey }: { itemId: string; itemKey: string }) {
  const project = useProject();
  const navigate = useNavigate();
  const invalidate = useInvalidateItems();
  const [open, setOpen] = useState(false);
  const [confirm, setConfirm] = useState(false);
  const remove = useMutation({
    mutationFn: () => api.tasks.deleteTaskItems({ projectId: project.id, ids: [itemId] }),
    onSuccess: () => {
      invalidate(itemId);
      const viewId = readStored(viewKey(project.id));
      if (viewId) void navigate({ to: "/p/$projectId/v/$viewId", params: { projectId: project.id, viewId } });
      else void navigate({ to: "/p/$projectId", params: { projectId: project.id } });
    },
  });
  return (
    <div className="relative">
      <button type="button" data-pc="hitem" className="btn-ghost h-8 px-2 py-0" aria-haspopup="menu" aria-expanded={open} aria-label={t("Thao tác khác")}
        title={t("Thao tác khác")} onClick={() => setOpen((v) => !v)}><MoreHorizontal size={16} /></button>
      {open && (
        <div role="menu" className="absolute right-0 top-9 z-20 min-w-40 rounded-md border border-line bg-overlay p-1 shadow-lg">
          <button type="button" role="menuitem" className="btn-ghost w-full justify-start text-sm text-danger" onClick={() => { setOpen(false); setConfirm(true); }}>
            <Trash2 size={14} />{t("Xoá task")}
          </button>
        </div>
      )}
      {confirm && (
        <ConfirmDialog title={t("Xoá task")} action={t("Xoá task")} busy={remove.isPending} onConfirm={() => remove.mutate()} onClose={() => setConfirm(false)}>
          <p>{t("Task {key} sẽ bị ẩn khỏi danh sách, bảng, trang công khai, báo cáo và tìm kiếm.", { key: itemKey })}</p>
          <ErrorBox error={remove.error ? errorMessage(remove.error) : null} />
        </ConfirmDialog>
      )}
    </div>
  );
}

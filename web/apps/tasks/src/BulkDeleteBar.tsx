import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ConfirmDialog, ErrorBox, t } from "@copilot/ui";
import { useInvalidateItems } from "./taskData";

export function useSelection() {
  const [selected, setSelected] = useState<ReadonlySet<string>>(new Set());
  const onSelect = (ids: string[], on: boolean) => setSelected((prev) => {
    const next = new Set(prev);
    for (const id of ids) if (on) next.add(id); else next.delete(id);
    return next;
  });
  return { selected, onSelect, clear: () => setSelected(new Set()) };
}

export function BulkDeleteBar({ projectId, selected, onDone }: { projectId: string; selected: ReadonlySet<string>; onDone: () => void }) {
  const invalidate = useInvalidateItems();
  const [confirm, setConfirm] = useState(false);
  const remove = useMutation({
    mutationFn: () => api.tasks.deleteTaskItems({ projectId, ids: [...selected] }),
    onSuccess: () => { setConfirm(false); onDone(); invalidate(); },
  });
  if (selected.size === 0) return null;
  return (
    <div className="flex items-center gap-2 rounded-md border border-line bg-surface-2/60 px-3 py-1.5 text-sm">
      <span>{t("Đã chọn {n} task", { n: selected.size })}</span>
      <button type="button" className="btn-ghost h-8 py-0" onClick={onDone}>{t("Bỏ chọn")}</button>
      <button type="button" className="btn-danger ml-auto h-8 py-0" onClick={() => setConfirm(true)}><Trash2 size={14} />{t("Xoá")}</button>
      {confirm && (
        <ConfirmDialog title={t("Xoá {n} task", { n: selected.size })} action={t("Xoá")} busy={remove.isPending} onConfirm={() => remove.mutate()}
          onClose={() => setConfirm(false)}>
          <p>{t("Các task đã chọn sẽ bị ẩn khỏi danh sách, bảng, trang công khai, báo cáo và tìm kiếm.")}</p>
          <ErrorBox error={remove.error ? errorMessage(remove.error) : null} />
        </ConfirmDialog>
      )}
    </div>
  );
}

import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Pencil, Plus } from "lucide-react";
import { api, errorMessage, type TaskSprint } from "@copilot/client";
import { ConfirmDialog, ErrorBox, t, useCan, useWorkspaceId } from "@copilot/ui";
import { BACKLOG, sprintRange, sprintStateLabel } from "./SprintData";
import { SprintSheet } from "./SprintSheet";

export function SprintBar({ sprints, value, onChange }: { sprints: TaskSprint[]; value: string; onChange: (id: string) => void }) {
  const can = useCan();
  const [editing, setEditing] = useState<"new" | "edit" | null>(null);
  const [closing, setClosing] = useState(false);
  const current = sprints.find((s) => s.id === value);
  const close = useClose(() => setClosing(false));
  const write = can("tasks.write");
  return (
    <div className="mb-3 space-y-2">
      <div className="flex flex-wrap items-center gap-2">
        <select className="input min-w-0 flex-1" value={value} onChange={(e) => onChange(e.target.value)} aria-label={t("Sprint")}>
          <option value={BACKLOG}>{t("Backlog")}</option>
          {sprints.map((s) => <option key={s.id} value={s.id}>{s.name} · {sprintStateLabel(s.state)}</option>)}
        </select>
        {write && <button className="btn-ghost px-2" onClick={() => setEditing("new")} aria-label={t("Sprint mới")} title={t("Sprint mới")}><Plus size={16} /></button>}
        {write && current && current.state !== "closed" && <>
          <button className="btn-ghost px-2" onClick={() => setEditing("edit")} aria-label={t("Sửa sprint")} title={t("Sửa sprint")}><Pencil size={14} /></button>
          <button className="btn-ghost" onClick={() => setClosing(true)}>{t("Đóng sprint")}</button>
        </>}
      </div>
      {current && <div className="px-1 text-xs text-fg-subtle">{sprintRange(current)} · {sprintStateLabel(current.state)}</div>}
      <ErrorBox error={close.error ? errorMessage(close.error) : null} />
      {editing && <SprintSheet sprint={editing === "edit" ? current : undefined} onClose={() => setEditing(null)} onSaved={onChange} />}
      {closing && current && (
        <ConfirmDialog title={t("Đóng sprint {name}?", { name: current.name })} action={t("Đóng sprint")} busy={close.isPending}
          onConfirm={() => close.mutate(current.id)} onClose={() => setClosing(false)}>
          {t("Task chưa xong vẫn nằm trong sprint đã đóng; chuyển chúng sang sprint khác hoặc Backlog từ thẻ task.")}
        </ConfirmDialog>
      )}
    </div>
  );
}

function useClose(done: () => void) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.tasks.closeTaskSprint({ workspaceId: ws, id }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["task-sprints", ws] }); done(); },
  });
}

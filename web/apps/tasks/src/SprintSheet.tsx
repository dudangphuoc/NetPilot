import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskSprint } from "@copilot/client";
import { ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { sprintStateLabel } from "./SprintData";

type Draft = { name: string; startsOn: string; endsOn: string; state: string; days: string };

export function SprintSheet({ sprint, projectId, fieldId, onClose }: { sprint?: TaskSprint; projectId: string; fieldId: string; onClose: () => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const [draft, setDraft] = useState<Draft>(() => sprint
    ? { name: sprint.name, startsOn: sprint.startsOn, endsOn: sprint.endsOn, state: sprint.state, days: String(sprint.durationDays) }
    : { name: "", startsOn: "", endsOn: "", state: "planned", days: "14" });
  const done = () => { void queries.invalidateQueries({ queryKey: ["task-sprints", ws] }); void queries.invalidateQueries({ queryKey: ["task-view-items"] }); onClose(); };
  const save = useMutation({
    mutationFn: async () => {
      if (!sprint) return api.tasks.addIteration({ projectId, fieldId, durationDays: Number(draft.days) || undefined });
      return api.tasks.updateTaskSprint({ workspaceId: ws, id: sprint.id, name: draft.name.trim(), startsOn: draft.startsOn, endsOn: draft.endsOn, state: draft.state });
    },
    onSuccess: done,
  });
  const close = useMutation({ mutationFn: () => api.tasks.closeTaskSprint({ workspaceId: ws, id: sprint?.id ?? "" }), onSuccess: done });
  const set = (k: keyof Draft) => (e: { target: { value: string } }) => setDraft((d) => ({ ...d, [k]: e.target.value }));
  const ready = sprint ? draft.name.trim() && draft.startsOn && draft.endsOn && draft.endsOn >= draft.startsOn : Number(draft.days) > 0;
  return (
    <Sheet title={sprint ? t("Sửa iteration") : t("Thêm iteration")} onClose={onClose} footer={<>
      {sprint && sprint.state !== "closed" && <button className="btn-ghost mr-auto" disabled={close.isPending} onClick={() => close.mutate()}>{t("Đóng iteration")}</button>}
      <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
      <button className="btn-primary" disabled={!ready || save.isPending} onClick={() => save.mutate()}>{t("Lưu")}</button>
    </>}>
      <ErrorBox error={save.error ? errorMessage(save.error) : close.error ? errorMessage(close.error) : null} />
      {sprint ? (
        <div className="grid gap-3">
          <Field label={t("Tên iteration")}><input className="input" value={draft.name} onChange={set("name")} autoFocus /></Field>
          <div className="grid grid-cols-2 gap-3">
            <Field label={t("Ngày bắt đầu")}><input className="input" type="date" value={draft.startsOn} onChange={set("startsOn")} /></Field>
            <Field label={t("Ngày kết thúc")}><input className="input" type="date" value={draft.endsOn} onChange={set("endsOn")} /></Field>
          </div>
          <Field label={t("Trạng thái iteration")}>
            <select className="input" value={draft.state} onChange={set("state")}>
              {["planned", "active"].map((s) => <option key={s} value={s}>{sprintStateLabel(s)}</option>)}
            </select>
          </Field>
        </div>
      ) : (
        <div className="grid gap-3">
          <p className="text-sm text-fg-muted">{t("Iteration mới bắt đầu ngay sau iteration cuối cùng.")}</p>
          <Field label={t("Số ngày")}><input className="input" type="number" min="1" value={draft.days} onChange={set("days")} autoFocus /></Field>
        </div>
      )}
    </Sheet>
  );
}

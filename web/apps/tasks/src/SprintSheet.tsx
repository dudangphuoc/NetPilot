import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskSprint } from "@copilot/client";
import { ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { useProjects } from "./taskData";
import { sprintStateLabel } from "./SprintData";

type Draft = { name: string; projectId: string; startsOn: string; endsOn: string; state: string };

function today(offsetDays: number): string {
  return new Date(Date.now() + offsetDays * 86_400_000).toISOString().slice(0, 10);
}

export function SprintSheet({ sprint, onClose, onSaved }: { sprint?: TaskSprint; onClose: () => void; onSaved: (id: string) => void }) {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  const projects = useProjects();
  const [draft, setDraft] = useState<Draft>(() => sprint
    ? { name: sprint.name, projectId: sprint.projectId, startsOn: sprint.startsOn, endsOn: sprint.endsOn, state: sprint.state }
    : { name: "", projectId: "", startsOn: today(0), endsOn: today(13), state: "planned" });
  const save = useMutation({
    mutationFn: async () => {
      const body = { workspaceId: ws, name: draft.name.trim(), startsOn: draft.startsOn, endsOn: draft.endsOn, state: draft.state };
      const r = sprint ? await api.tasks.updateTaskSprint({ ...body, id: sprint.id }) : await api.tasks.createTaskSprint({ ...body, projectId: draft.projectId });
      return r.sprint;
    },
    onSuccess: (s) => {
      void queries.invalidateQueries({ queryKey: ["task-sprints", ws] });
      if (s) onSaved(s.id);
      onClose();
    },
  });
  const set = (k: keyof Draft) => (e: { target: { value: string } }) => setDraft((d) => ({ ...d, [k]: e.target.value }));
  const ready = draft.name.trim() && draft.startsOn && draft.endsOn && draft.endsOn >= draft.startsOn;
  return (
    <Sheet title={sprint ? t("Sửa sprint") : t("Sprint mới")} onClose={onClose} footer={<>
      <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
      <button className="btn-primary" disabled={!ready || save.isPending} onClick={() => save.mutate()}>{t("Lưu")}</button>
    </>}>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="grid gap-3">
        <Field label={t("Tên sprint")}><input className="input" value={draft.name} onChange={set("name")} autoFocus /></Field>
        <Field label={t("Dự án")}>
          <select className="input" value={draft.projectId} onChange={set("projectId")} disabled={!!sprint}>
            <option value="">{t("Cả workspace")}</option>
            {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
          </select>
        </Field>
        <div className="grid grid-cols-2 gap-3">
          <Field label={t("Ngày bắt đầu")}><input className="input" type="date" value={draft.startsOn} onChange={set("startsOn")} /></Field>
          <Field label={t("Ngày kết thúc")}><input className="input" type="date" value={draft.endsOn} onChange={set("endsOn")} /></Field>
        </div>
        <Field label={t("Trạng thái sprint")}>
          <select className="input" value={draft.state} onChange={set("state")}>
            {["planned", "active"].map((s) => <option key={s} value={s}>{sprintStateLabel(s)}</option>)}
          </select>
        </Field>
      </div>
    </Sheet>
  );
}

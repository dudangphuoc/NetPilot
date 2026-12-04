import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { ErrorBox, Field, Sheet, t } from "@copilot/ui";

export function SaveTemplateDialog({ project, onClose }: { project: TaskProject; onClose: () => void }) {
  const [name, setName] = useState(project.name);
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: () => api.tasks.saveProjectAsTemplate({ projectId: project.id, name: name.trim() }),
    onSuccess: () => { void queries.invalidateQueries({ queryKey: ["task-project-templates"] }); onClose(); },
  });
  const footer = <>
    <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
    <button className="btn-primary" disabled={!name.trim() || save.isPending} onClick={() => save.mutate()}>{t("Lưu thành mẫu")}</button>
  </>;
  return (
    <Sheet title={t("Lưu thành mẫu")} subtitle={project.name} onClose={onClose} footer={footer}>
      <form className="flex flex-col gap-4 text-sm" onSubmit={(e) => { e.preventDefault(); if (name.trim()) save.mutate(); }}>
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        <Field label={t("Tên mẫu")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} maxLength={200} autoFocus /></Field>
      </form>
    </Sheet>
  );
}

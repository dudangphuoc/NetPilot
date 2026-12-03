import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { ErrorBox, Field, Sheet, t } from "@copilot/ui";

export function DuplicateProjectDialog({ project, onClose }: { project: TaskProject; onClose: () => void }) {
  const [name, setName] = useState(t("{name} (bản sao)", { name: project.name }));
  const [key, setKey] = useState("");
  const [copyMembers, setCopyMembers] = useState(true);
  const [copyOpenItems, setCopyOpenItems] = useState(false);
  const [copyConnections, setCopyConnections] = useState(false);
  const queries = useQueryClient();
  const navigate = useNavigate();
  const duplicate = useMutation({
    mutationFn: () => api.tasks.duplicateTaskProject({ projectId: project.id, name: name.trim(), key: key.trim(), copyMembers, copyOpenItems, copyConnections }),
    onSuccess: (r) => {
      void queries.invalidateQueries({ queryKey: ["task-projects"] });
      void queries.invalidateQueries({ queryKey: ["portfolio-projects"] });
      if (r.project) void navigate({ to: "/p/$projectId", params: { projectId: r.project.id } });
      onClose();
    },
  });
  const footer = <>
    <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
    <button className="btn-primary" disabled={!name.trim() || !key.trim() || duplicate.isPending} onClick={() => duplicate.mutate()}>{t("Nhân bản")}</button>
  </>;
  return (
    <Sheet title={t("Nhân bản project")} subtitle={project.name} onClose={onClose} footer={footer}>
      <form className="flex flex-col gap-4 text-sm" onSubmit={(e) => { e.preventDefault(); if (name.trim() && key.trim()) duplicate.mutate(); }}>
        <ErrorBox error={duplicate.error ? errorMessage(duplicate.error) : null} />
        <Field label={t("Tên project")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} maxLength={200} autoFocus /></Field>
        <Field label={t("Key")}><input className="input mono" value={key} placeholder={project.key} onChange={(e) => setKey(e.target.value.toUpperCase())} maxLength={10} /></Field>
        <div className="flex flex-col gap-2">
          <Check checked={copyMembers} onChange={setCopyMembers} label={t("Mời lại thành viên")} />
          <Check checked={copyOpenItems} onChange={setCopyOpenItems} label={t("Chép task đang mở")} />
          <Check checked={copyConnections} onChange={setCopyConnections} label={t("Chép kết nối")} />
        </div>
      </form>
    </Sheet>
  );
}

function Check({ checked, onChange, label }: { checked: boolean; onChange: (v: boolean) => void; label: string }) {
  return <label className="flex items-center gap-2"><input type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} />{label}</label>;
}

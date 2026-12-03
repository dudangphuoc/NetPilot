import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ProjectField, type ProjectWorkflow } from "@copilot/client";
import { Card, ErrorBox, RelTime, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { useProjectFields } from "./ProjectSettingsFields";

const triggers: { key: string; label: string }[] = [
  { key: "item_added", label: "Item được thêm vào project" },
  { key: "item_reopened", label: "Item được mở lại" },
  { key: "item_closed", label: "Item được đóng" },
  { key: "pr_linked", label: "Pull request được liên kết" },
  { key: "pr_merged", label: "Pull request được merge" },
  { key: "review_approved", label: "Review được duyệt" },
  { key: "changes_requested", label: "Review yêu cầu sửa" },
];

type Choice = { id: string; name: string };

export function ProjectSettingsWorkflows() {
  const project = useProject();
  const fields = useProjectFields(project.id);
  const flows = useQuery({ queryKey: ["task-project-workflows", project.id], queryFn: () => api.tasks.listProjectWorkflows({ projectId: project.id }) });
  const sprints = useQuery({
    queryKey: ["task-sprints", project.workspaceId, project.id, "workflows"],
    queryFn: () => api.tasks.listTaskSprints({ workspaceId: project.workspaceId, projectId: project.id }),
  });
  const targets = (fields.data?.fields ?? []).filter((f) => f.kind === "status" || f.kind === "single_select" || f.kind === "iteration");
  const choices = (f: ProjectField): Choice[] => f.kind === "iteration"
    ? (sprints.data?.sprints ?? []).filter((s) => s.fieldId === f.id).map((s) => ({ id: s.id, name: s.name }))
    : f.options.map((o) => ({ id: o.id, name: o.name }));
  const error = fields.error ?? flows.error ?? sprints.error;
  return (
    <Card title={t("Workflow")}>
      <div className="mb-3 text-xs text-fg-muted">{t("Mỗi workflow đặt một trường của item khi sự kiện xảy ra. Workflow chạy ngay trong lần ghi, không lặp lại chính nó.")}</div>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {fields.isLoading || flows.isLoading ? <Skeleton rows={5} /> : (
        <div className="divide-y divide-line">
          {triggers.map((tr) => (
            <WorkflowRow key={tr.key + (flows.data?.workflows.find((w) => w.trigger === tr.key)?.updatedAt?.seconds ?? "")} trigger={tr.key} label={tr.label}
              saved={flows.data?.workflows.find((w) => w.trigger === tr.key)} targets={targets} choices={choices} />
          ))}
        </div>
      )}
    </Card>
  );
}

function WorkflowRow({ trigger, label, saved, targets, choices }: {
  trigger: string; label: string; saved?: ProjectWorkflow; targets: ProjectField[]; choices: (f: ProjectField) => Choice[];
}) {
  const project = useProject();
  const queries = useQueryClient();
  const [enabled, setEnabled] = useState(saved?.enabled ?? false);
  const [fieldId, setFieldId] = useState(saved?.fieldId || targets.find((f) => f.kind === "status")?.id || "");
  const [optionId, setOptionId] = useState(saved?.optionId ?? "");
  const field = targets.find((f) => f.id === fieldId);
  const options = field ? choices(field) : [];
  const save = useMutation({
    mutationFn: () => api.tasks.saveProjectWorkflow({ projectId: project.id, trigger, fieldId, optionId, enabled }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["task-project-workflows", project.id] }),
  });
  return (
    <form className="space-y-2 py-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
      <div className="flex flex-wrap items-center gap-2">
        <label className="flex min-w-0 flex-1 items-center gap-2 font-medium">
          <input type="checkbox" checked={enabled} onChange={(e) => setEnabled(e.target.checked)} />{t(label)}
        </label>
        {saved?.updatedAt && <span className="text-xs text-fg-subtle"><RelTime at={saved.updatedAt} /></span>}
      </div>
      <div className="grid gap-2 sm:grid-cols-[auto_1fr_1fr_auto] sm:items-center">
        <span className="text-fg-muted">{t("Đặt")}</span>
        <select className="input" value={fieldId} onChange={(e) => { setFieldId(e.target.value); setOptionId(""); }} aria-label={t("Trường")}>
          <option value="">{t("Chọn trường")}</option>
          {targets.map((f) => <option key={f.id} value={f.id}>{f.name}</option>)}
        </select>
        <select className="input" value={optionId} onChange={(e) => setOptionId(e.target.value)} aria-label={t("Giá trị")}>
          <option value="">{t("Chọn giá trị")}</option>
          {options.map((o) => <option key={o.id} value={o.id}>{o.name}</option>)}
        </select>
        <button className="btn-primary" disabled={!fieldId || !optionId || save.isPending}>{t("Lưu")}</button>
      </div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
    </form>
  );
}

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useBlocker } from "@tanstack/react-router";
import { api, errorMessage, type ProjectWorkflowDefinition } from "@copilot/client";
import { Badge, Card, ErrorBox, InfoTip, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { WorkflowFlow } from "./workflow/WorkflowFlow";
import { TransitionMatrix } from "./workflow/TransitionMatrix";
import { RemovedStatuses } from "./workflow/RemovedStatuses";
import { applyTemplate, fromDefinition, restoreStatus, templates, toRequest, type WorkflowDraft } from "./workflow/workflowModel";

export function ProjectSettingsWorkflows() {
  const project = useProject();
  const def = useQuery({
    queryKey: ["task-project-workflow-definition", project.id],
    queryFn: () => api.tasks.getProjectWorkflowDefinition({ projectId: project.id }),
  });
  return (
    <Card title={<>{t("Quy trình")}<InfoTip label={t("Hướng dẫn")}>{t("Kéo thả thẻ để đổi thứ tự cột trên board. Mỗi thẻ là một trạng thái; quy tắc trên thẻ tự chuyển task vào trạng thái đó khi sự kiện xảy ra.")}</InfoTip></>}>
      <ErrorBox error={def.error ? errorMessage(def.error) : null} />
      {def.isLoading ? <Skeleton rows={4} /> : def.data && (
        <WorkflowEditor key={JSON.stringify(def.data.definition ?? {})} projectId={project.id} definition={def.data.definition} />
      )}
    </Card>
  );
}

function WorkflowEditor({ projectId, definition }: { projectId: string; definition?: ProjectWorkflowDefinition }) {
  const queries = useQueryClient();
  const initial = useMemo(() => fromDefinition(definition), [definition]);
  const [draft, setDraft] = useState<WorkflowDraft>(initial);
  const dirty = JSON.stringify(toRequest(projectId, draft)) !== JSON.stringify(toRequest(projectId, initial));
  useBlocker({ shouldBlockFn: () => dirty && !window.confirm(t("Quy trình có thay đổi chưa lưu. Rời trang và bỏ thay đổi?")), enableBeforeUnload: () => dirty });
  const save = useMutation({
    mutationFn: () => api.tasks.saveProjectWorkflowDefinition(toRequest(projectId, draft)),
    onSuccess: (r) => {
      queries.setQueryData(["task-project-workflow-definition", projectId], r);
      void queries.invalidateQueries({ predicate: (q) => q.queryKey[0] !== "task-project-workflow-definition" });
    },
  });
  const invalid = draft.statuses.length === 0 || draft.statuses.some((s) => !s.name.trim());
  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <select className="input h-8 w-auto py-0 text-sm" value="" aria-label={t("Bắt đầu từ mẫu")}
          onChange={(e) => { const tpl = templates[Number(e.target.value)]; if (tpl) setDraft(applyTemplate(draft, tpl)); }}>
          <option value="">{t("Bắt đầu từ mẫu…")}</option>
          {templates.map((tpl, i) => <option key={tpl.name} value={i}>{t(tpl.name)}</option>)}
        </select>
        <span className="flex-1" />
        {dirty && <Badge tone="amber">{t("Chưa lưu")}</Badge>}
        <button className="btn-ghost text-sm" disabled={!dirty || save.isPending} onClick={() => setDraft(initial)}>{t("Bỏ thay đổi")}</button>
        <button className="btn-primary" disabled={!dirty || invalid || save.isPending} onClick={() => save.mutate()}>{t("Lưu quy trình")}</button>
      </div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <WorkflowFlow draft={draft} onChange={setDraft} />
      <RemovedStatuses removed={draft.removed} statuses={draft.statuses}
        onTarget={(id, to) => setDraft({ ...draft, removed: draft.removed.map((r) => (r.id === id ? { ...r, to } : r)) })}
        onRestore={(id) => setDraft(restoreStatus(draft, id))} />
      <TransitionMatrix statuses={draft.statuses} restricted={draft.restricted} links={draft.links}
        onRestrict={(on) => setDraft({ ...draft, restricted: on, links: on && draft.links.length === 0 ? allLinks(draft) : draft.links })}
        onToggle={(from, to) => setDraft({ ...draft, links: toggle(draft, from, to) })} />
    </div>
  );
}

const allLinks = (d: WorkflowDraft) => d.statuses.flatMap((a) => d.statuses.filter((b) => b.key !== a.key).map((b) => ({ from: a.key, to: b.key })));

const toggle = (d: WorkflowDraft, from: string, to: string) => d.links.some((l) => l.from === from && l.to === to)
  ? d.links.filter((l) => !(l.from === from && l.to === to)) : [...d.links, { from, to }];

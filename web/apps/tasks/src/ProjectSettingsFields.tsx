import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Trash2 } from "lucide-react";
import { api, errorMessage, type ProjectField } from "@copilot/client";
import { Badge, Card, ErrorBox, Skeleton, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";

const kinds: Record<string, string> = {
  status: "Trạng thái", iteration: "Iteration", number: "Số", date: "Ngày", text: "Văn bản",
  single_select: "Chọn một", sub_issues_progress: "Tiến độ sub-issue", builtin: "Có sẵn",
};
const creatable = ["text", "number", "date", "single_select", "iteration"];
const fixed = new Set(["status", "builtin", "sub_issues_progress"]);
const categories = ["todo", "in_progress", "done"];
const categoryLabels: Record<string, string> = { todo: "Cần làm", in_progress: "Đang làm", done: "Xong" };

export function useProjectFields(projectId: string) {
  return useQuery({ queryKey: ["task-project-fields", projectId], queryFn: () => api.tasks.listProjectFields({ projectId }) });
}

export function ProjectSettingsFields() {
  const project = useProject();
  const fields = useProjectFields(project.id);
  const rows = fields.data?.fields ?? [];
  const publicHidden = usePublicHidden(project.id);
  const hidden = new Set(publicHidden.data?.fieldIds ?? []);
  return <>
    <Card title={t("Trường")}>
      <ErrorBox error={fields.error ? errorMessage(fields.error) : null} />
      {fields.isLoading ? <Skeleton rows={4} /> : (
        <div className="divide-y divide-line">{rows.map((f) => <FieldRow key={f.id} field={f} hidden={hidden.has(f.id)} />)}</div>
      )}
    </Card>
    <Card title={t("Thêm trường")}><NewField projectId={project.id} /></Card>
  </>;
}

function usePublicHidden(projectId: string) {
  return useQuery({ queryKey: ["project-public-hidden", projectId], queryFn: () => api.tasksAccess.listPublicHiddenFields({ projectId }) });
}

function PublicHiddenToggle({ field: f, hidden }: { field: ProjectField; hidden: boolean }) {
  const queries = useQueryClient();
  const set = useMutation({
    mutationFn: (value: boolean) => api.tasksAccess.setFieldPublicHidden({ projectId: f.projectId, fieldId: f.id, hidden: value }),
    onSuccess: (r) => queries.setQueryData(["project-public-hidden", f.projectId], { fieldIds: r.fieldIds }),
  });
  return (
    <label className="flex items-center gap-1 text-xs text-fg-muted" title={set.error ? errorMessage(set.error) : undefined}>
      <input type="checkbox" checked={hidden} disabled={set.isPending} onChange={(e) => set.mutate(e.target.checked)} />
      {t("Ẩn khi công khai")}
    </label>
  );
}

function useInvalidateFields(projectId: string) {
  const queries = useQueryClient();
  return () => void queries.invalidateQueries({ queryKey: ["task-project-fields", projectId] });
}

function NewField({ projectId }: { projectId: string }) {
  const refresh = useInvalidateFields(projectId);
  const [name, setName] = useState("");
  const [kind, setKind] = useState("text");
  const add = useMutation({ mutationFn: () => api.tasks.createProjectField({ projectId, name: name.trim(), kind }), onSuccess: () => { setName(""); refresh(); } });
  return (
    <form className="space-y-2 text-sm" onSubmit={(e) => { e.preventDefault(); add.mutate(); }}>
      <ErrorBox error={add.error ? errorMessage(add.error) : null} />
      <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_12rem_auto]">
        <input className="input" placeholder={t("Tên trường")} value={name} onChange={(e) => setName(e.target.value)} aria-label={t("Tên trường")} maxLength={100} />
        <select className="input" value={kind} onChange={(e) => setKind(e.target.value)} aria-label={t("Kiểu")}>
          {creatable.map((k) => <option key={k} value={k}>{t(kinds[k])}</option>)}
        </select>
        <button className="btn-primary" disabled={!name.trim() || add.isPending}><Plus size={14} />{t("Thêm")}</button>
      </div>
    </form>
  );
}

function FieldRow({ field: f, hidden }: { field: ProjectField; hidden: boolean }) {
  const refresh = useInvalidateFields(f.projectId);
  const [name, setName] = useState(f.name);
  const [open, setOpen] = useState(false);
  const rename = useMutation({ mutationFn: () => api.tasks.updateProjectField({ projectId: f.projectId, fieldId: f.id, name: name.trim() }), onSuccess: refresh });
  const remove = useMutation({ mutationFn: () => api.tasks.deleteProjectField({ projectId: f.projectId, fieldId: f.id }), onSuccess: refresh });
  const iteration = useMutation({ mutationFn: () => api.tasks.addIteration({ projectId: f.projectId, fieldId: f.id }), onSuccess: refresh });
  const hasOptions = f.kind === "status" || f.kind === "single_select";
  const error = rename.error ?? remove.error ?? iteration.error;
  return (
    <div className="space-y-2 py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        {f.kind === "builtin" ? <span className="min-w-0 flex-1">{f.name}</span> : (
          <input className="input min-w-0 flex-1" value={name} onChange={(e) => setName(e.target.value)} onBlur={() => { if (name.trim() && name.trim() !== f.name) rename.mutate(); }} aria-label={t("Tên trường")} />
        )}
        <Badge>{t(kinds[f.kind] ?? f.kind)}</Badge>
        <PublicHiddenToggle field={f} hidden={hidden} />
        {hasOptions && <button className="btn-ghost text-xs" onClick={() => setOpen(!open)}>{t("Lựa chọn ({n})", { n: f.options.length })}</button>}
        {f.kind === "iteration" && <button className="btn-ghost text-xs" disabled={iteration.isPending} onClick={() => iteration.mutate()}>{t("Thêm iteration")}</button>}
        {!fixed.has(f.kind) && <button className="btn-ghost px-2 text-danger" disabled={remove.isPending} onClick={() => remove.mutate()} aria-label={t("Xoá trường")}><Trash2 size={14} /></button>}
      </div>
      <ErrorBox error={error ? errorMessage(error) : null} />
      {open && hasOptions && <OptionsEditor key={f.options.map((o) => o.id).join()} field={f} onSaved={refresh} />}
    </div>
  );
}

type Draft = { id: string; name: string; color: string; category: string };

function OptionsEditor({ field: f, onSaved }: { field: ProjectField; onSaved: () => void }) {
  const status = f.kind === "status";
  const [rows, setRows] = useState<Draft[]>(f.options.map((o) => ({ id: o.id, name: o.name, color: o.color, category: o.category })));
  const save = useMutation({
    mutationFn: () => api.tasks.setFieldOptions({
      projectId: f.projectId, fieldId: f.id,
      options: rows.filter((r) => r.name.trim()).map((r, i) => ({ id: r.id, name: r.name.trim(), color: r.color, category: status ? r.category : "", position: i })),
    }),
    onSuccess: onSaved,
  });
  const patch = (i: number, p: Partial<Draft>) => setRows(rows.map((r, j) => (j === i ? { ...r, ...p } : r)));
  return (
    <div className="space-y-2 rounded-md border border-line bg-surface-2 p-3">
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {rows.map((r, i) => (
        <div key={r.id || `new-${i}`} className="flex flex-wrap items-center gap-2">
          <input type="color" className="h-8 w-8 rounded border border-line" value={r.color || "#8b949e"} onChange={(e) => patch(i, { color: e.target.value })} aria-label={t("Màu")} />
          <input className="input min-w-0 flex-1" value={r.name} onChange={(e) => patch(i, { name: e.target.value })} aria-label={t("Tên lựa chọn")} />
          {status && (
            <select className="input w-36" value={r.category} onChange={(e) => patch(i, { category: e.target.value })} aria-label={t("Nhóm")}>
              {categories.map((c) => <option key={c} value={c}>{t(categoryLabels[c])}</option>)}
            </select>
          )}
          <button className="btn-ghost px-2 text-danger" onClick={() => setRows(rows.filter((_, j) => j !== i))} aria-label={t("Xoá lựa chọn")}><Trash2 size={14} /></button>
        </div>
      ))}
      <div className="flex flex-wrap justify-between gap-2">
        <button className="btn-ghost text-xs" onClick={() => setRows([...rows, { id: "", name: "", color: "", category: "todo" }])}><Plus size={14} />{t("Thêm lựa chọn")}</button>
        <button className="btn-primary" disabled={save.isPending} onClick={() => save.mutate()}>{t("Lưu lựa chọn")}</button>
      </div>
    </div>
  );
}

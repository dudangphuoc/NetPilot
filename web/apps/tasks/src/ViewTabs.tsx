import { useState, type ReactNode } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Check, GanttChart, Kanban, Pencil, Plus, Table2, Trash2, X } from "lucide-react";
import { api, errorMessage, type ProjectView } from "@copilot/client";
import { ConfirmDialog, cx, ErrorBox, t } from "@copilot/ui";

export const LAYOUTS = ["table", "board", "roadmap"] as const;

export const layoutIcon: Record<string, ReactNode> = { table: <Table2 size={14} />, board: <Kanban size={14} />, roadmap: <GanttChart size={14} /> };

export function layoutLabel(layout: string): string {
  return layout === "board" ? t("Bảng") : layout === "roadmap" ? t("Lộ trình") : t("Bảng tính");
}

function useViewMutations(projectId: string) {
  const queries = useQueryClient();
  const navigate = useNavigate();
  const refresh = () => void queries.invalidateQueries({ queryKey: ["task-project-views", projectId] });
  const create = useMutation({
    mutationFn: (layout: string) => api.tasks.createProjectView({ projectId, name: layoutLabel(layout), layout }),
    onSuccess: (r) => { refresh(); if (r.view) void navigate({ to: "/p/$projectId/v/$viewId", params: { projectId, viewId: r.view.id } }); },
  });
  const rename = useMutation({ mutationFn: ({ id, name }: { id: string; name: string }) => api.tasks.updateProjectView({ projectId, viewId: id, name }), onSuccess: refresh });
  const remove = useMutation({
    mutationFn: (id: string) => api.tasks.deleteProjectView({ projectId, viewId: id }),
    onSuccess: () => { refresh(); void navigate({ to: "/p/$projectId", params: { projectId } }); },
  });
  return { create, rename, remove };
}

const rowClass = (on: boolean) => cx("group flex items-center gap-1 rounded-md pl-6 pr-1 text-xs hover:bg-surface-2", on ? "bg-surface-2 text-fg" : "text-fg-muted");

export function ViewNav({ projectId, views, current, admin, onPick }: { projectId: string; views: ProjectView[]; current: string; admin: boolean; onPick: (id: string) => void }) {
  const m = useViewMutations(projectId);
  const [adding, setAdding] = useState(false);
  const [editing, setEditing] = useState("");
  const [deleting, setDeleting] = useState<ProjectView | null>(null);
  const error = m.create.error ?? m.rename.error ?? m.remove.error;
  return <>
    {views.map((v) => editing === v.id ? (
      <RenameRow key={v.id} view={v} onCancel={() => setEditing("")} onSave={(name) => { setEditing(""); m.rename.mutate({ id: v.id, name }); }} />
    ) : (
      <div key={v.id} className={rowClass(v.id === current)}>
        <Link to="/p/$projectId/v/$viewId" params={{ projectId, viewId: v.id }} onClick={() => onPick(v.id)} className="flex min-w-0 flex-1 items-center gap-1.5 py-1" title={v.name}>
          {layoutIcon[v.layout]}<span className="truncate">{v.name}</span>
        </Link>
        {admin && <button className="btn-ghost hidden px-1 py-0.5 group-hover:inline-flex" title={t("Đổi tên")} aria-label={t("Đổi tên")} onClick={() => setEditing(v.id)}><Pencil size={12} /></button>}
        {admin && views.length > 1 && <button className="btn-ghost hidden px-1 py-0.5 text-danger group-hover:inline-flex" title={t("Xoá view")} aria-label={t("Xoá view")} onClick={() => setDeleting(v)}><Trash2 size={12} /></button>}
      </div>
    ))}
    {admin && (adding ? LAYOUTS.map((l) => (
      <button key={l} className={cx(rowClass(false), "w-full py-1")} disabled={m.create.isPending} onClick={() => { setAdding(false); m.create.mutate(l); }}>{layoutIcon[l]}{layoutLabel(l)}</button>
    )) : (
      <button className={cx(rowClass(false), "w-full py-1")} onClick={() => setAdding(true)}><Plus size={14} />{t("View mới")}</button>
    ))}
    <ErrorBox error={error ? errorMessage(error) : null} />
    {deleting && (
      <ConfirmDialog title={t("Xoá view {name}?", { name: deleting.name })} action={t("Xoá")} busy={m.remove.isPending}
        onConfirm={() => { m.remove.mutate(deleting.id); setDeleting(null); }} onClose={() => setDeleting(null)}>
        {t("Chỉ xoá cách hiển thị; task và giá trị trường giữ nguyên.")}
      </ConfirmDialog>
    )}
  </>;
}

function RenameRow({ view, onSave, onCancel }: { view: ProjectView; onSave: (name: string) => void; onCancel: () => void }) {
  const [name, setName] = useState(view.name);
  return (
    <form className="flex items-center gap-1 pl-6 pr-1" onSubmit={(e) => { e.preventDefault(); if (name.trim() && name.trim() !== view.name) onSave(name.trim()); else onCancel(); }}>
      <input className="input min-w-0 flex-1 py-0.5 text-xs" value={name} onChange={(e) => setName(e.target.value)} aria-label={t("Tên view")} autoFocus />
      <button className="btn-ghost px-1 py-0.5" title={t("Đổi tên")} aria-label={t("Đổi tên")}><Check size={12} /></button>
      <button type="button" className="btn-ghost px-1 py-0.5" title={t("Huỷ")} aria-label={t("Huỷ")} onClick={onCancel}><X size={12} /></button>
    </form>
  );
}

import { useState, type ReactNode } from "react";
import { Link, useNavigate } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { GanttChart, Kanban, MoreHorizontal, Plus, Table2 } from "lucide-react";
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

export function ViewTabs({ projectId, views, current, admin }: { projectId: string; views: ProjectView[]; current: string; admin: boolean }) {
  const m = useViewMutations(projectId);
  const [adding, setAdding] = useState(false);
  const [menu, setMenu] = useState("");
  const [deleting, setDeleting] = useState<ProjectView | null>(null);
  const error = m.create.error ?? m.rename.error ?? m.remove.error;
  return (
    <div className="mb-2">
      <div className="flex items-center gap-1 overflow-x-auto border-b border-line">
        {views.map((v) => (
          <div key={v.id} className={cx("relative -mb-px flex shrink-0 items-center border-b-2", v.id === current ? "border-primary text-fg" : "border-transparent text-fg-muted hover:text-fg")}>
            <Link to="/p/$projectId/v/$viewId" params={{ projectId, viewId: v.id }} className="flex items-center gap-1.5 px-3 py-2 text-sm">{layoutIcon[v.layout]}{v.name}</Link>
            {admin && v.id === current && <button className="btn-ghost px-1 py-0.5" aria-label={t("Thao tác view")} onClick={() => setMenu(menu ? "" : v.id)}><MoreHorizontal size={14} /></button>}
            {menu === v.id && <TabMenu view={v} canDelete={views.length > 1} onRename={(name) => { setMenu(""); m.rename.mutate({ id: v.id, name }); }} onDelete={() => { setMenu(""); setDeleting(v); }} />}
          </div>
        ))}
        {admin && <button className="btn-ghost shrink-0 px-2 py-1 text-xs" onClick={() => setAdding((a) => !a)}><Plus size={14} />{t("View mới")}</button>}
      </div>
      {adding && (
        <div className="mt-2 flex flex-wrap gap-2">
          {LAYOUTS.map((l) => <button key={l} className="btn-ghost text-xs" disabled={m.create.isPending} onClick={() => { setAdding(false); m.create.mutate(l); }}>{layoutIcon[l]}{layoutLabel(l)}</button>)}
        </div>
      )}
      <ErrorBox error={error ? errorMessage(error) : null} />
      {deleting && (
        <ConfirmDialog title={t("Xoá view {name}?", { name: deleting.name })} action={t("Xoá")} busy={m.remove.isPending}
          onConfirm={() => { m.remove.mutate(deleting.id); setDeleting(null); }} onClose={() => setDeleting(null)}>
          {t("Chỉ xoá cách hiển thị; task và giá trị trường giữ nguyên.")}
        </ConfirmDialog>
      )}
    </div>
  );
}

function TabMenu({ view, canDelete, onRename, onDelete }: { view: ProjectView; canDelete: boolean; onRename: (name: string) => void; onDelete: () => void }) {
  const [name, setName] = useState(view.name);
  return (
    <div className="absolute left-0 top-full z-20 mt-1 w-60 space-y-2 rounded-md border border-line bg-overlay p-2 text-xs shadow-lg">
      <form className="flex gap-1" onSubmit={(e) => { e.preventDefault(); if (name.trim()) onRename(name.trim()); }}>
        <input className="input flex-1 py-0.5 text-xs" value={name} onChange={(e) => setName(e.target.value)} aria-label={t("Tên view")} autoFocus />
        <button className="btn-ghost px-2 py-0.5 text-xs" disabled={!name.trim() || name.trim() === view.name}>{t("Đổi tên")}</button>
      </form>
      {canDelete && <button className="btn-ghost w-full justify-start text-xs text-danger" onClick={onDelete}>{t("Xoá view")}</button>}
    </div>
  );
}

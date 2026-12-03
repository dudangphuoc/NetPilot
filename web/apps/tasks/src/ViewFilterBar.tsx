import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Filter, SlidersHorizontal } from "lucide-react";
import { api, errorMessage, type ProjectField, type ProjectView, type ProjectViewConfig } from "@copilot/client";
import { ErrorBox, t } from "@copilot/ui";
import { ViewOptions } from "./ViewOptions";

export type ConfigPatch = Partial<Omit<ProjectViewConfig, "$typeName" | "$unknown">>;

export function useSaveViewConfig(projectId: string, view: ProjectView) {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (patch: ConfigPatch) => {
      const c = view.config;
      const base = { filter: c?.filter ?? "", sort: c?.sort ?? "", groupBy: c?.groupBy ?? "", columnField: c?.columnField ?? "", visibleFields: c?.visibleFields ?? [],
        startField: c?.startField ?? "", targetField: c?.targetField ?? "", zoom: c?.zoom ?? "" };
      return api.tasks.updateProjectView({ projectId, viewId: view.id, config: { ...base, ...patch } });
    },
    onSuccess: () => {
      void queries.invalidateQueries({ queryKey: ["task-project-views", projectId] });
      void queries.invalidateQueries({ queryKey: ["task-view-items", projectId, view.id] });
    },
  });
}

type Props = { projectId: string; view: ProjectView; fields: ProjectField[]; admin: boolean; search: string; onSearch: (v: string) => void };

export function ViewFilterBar({ projectId, view, fields, admin, search, onSearch }: Props) {
  const saved = view.config?.filter ?? "";
  const [draft, setDraft] = useState(saved);
  const [options, setOptions] = useState(false);
  const save = useSaveViewConfig(projectId, view);
  return (
    <div className="mb-3 space-y-2">
      <div className="flex flex-wrap items-center gap-2">
        {admin ? (
          <form className="flex min-w-0 flex-1 items-center gap-2" onSubmit={(e) => { e.preventDefault(); save.mutate({ filter: draft.trim() }); }}>
            <label className="relative min-w-0 flex-1">
              <Filter size={14} className="pointer-events-none absolute left-2 top-1/2 -translate-y-1/2 text-fg-subtle" />
              <input className="input mono w-full pl-7 text-xs" value={draft} maxLength={500} onChange={(e) => setDraft(e.target.value)}
                placeholder={t("Lọc: status:Todo assignee:@me iteration:@current label:bug")} aria-label={t("Bộ lọc của view")} />
            </label>
            {draft !== saved && <>
              <button type="button" className="btn-ghost text-xs" onClick={() => { setDraft(saved); save.reset(); }}>{t("Huỷ")}</button>
              <button className="btn-primary text-xs" disabled={save.isPending}>{t("Lưu bộ lọc")}</button>
            </>}
          </form>
        ) : (
          <div className="flex min-w-0 flex-1 items-center gap-2">
            <input className="input min-w-0 flex-1 text-xs" value={search} onChange={(e) => onSearch(e.target.value)} placeholder={t("Tìm trong view theo key, tiêu đề")} />
            {saved && <span className="mono truncate text-xs text-fg-subtle" title={saved}>{saved}</span>}
          </div>
        )}
        {admin && <button className="btn-ghost px-2 text-xs" onClick={() => setOptions((o) => !o)} aria-expanded={options}><SlidersHorizontal size={14} />{t("Tuỳ chọn view")}</button>}
      </div>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {options && <ViewOptions projectId={projectId} view={view} fields={fields} />}
    </div>
  );
}

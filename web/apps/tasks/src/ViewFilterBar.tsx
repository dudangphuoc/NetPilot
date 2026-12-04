import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Filter } from "lucide-react";
import { api, errorMessage, type ProjectField, type ProjectView, type ProjectViewConfig } from "@copilot/client";
import { ErrorBox, t } from "@copilot/ui";
import { ViewOptions } from "./ViewOptions";
import { ListFilterBar, type FilterSection } from "./ListFilterBar";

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

type Props = { projectId: string; view: ProjectView; fields: ProjectField[]; admin: boolean; sections: FilterSection[] };

export function ViewFilterBar({ projectId, view, fields, admin, sections }: Props) {
  const saved = view.config?.filter ?? "";
  const [draft, setDraft] = useState(saved);
  const save = useSaveViewConfig(projectId, view);
  return (
    <ListFilterBar sections={sections} options={admin ? <>
      <form className="space-y-2" onSubmit={(e) => { e.preventDefault(); save.mutate({ filter: draft.trim() }); }}>
        <label className="relative block min-w-0">
          <Filter size={14} className="pointer-events-none absolute left-2 top-1/2 -translate-y-1/2 text-fg-subtle" />
          <input className="input mono h-8 w-full py-0 pl-7 text-xs" value={draft} maxLength={500} onChange={(e) => setDraft(e.target.value)}
            placeholder={t("Lọc: status:Todo assignee:@me iteration:@current label:bug")} aria-label={t("Bộ lọc của view")} />
        </label>
        {draft !== saved && <div className="flex justify-end gap-2">
          <button type="button" className="btn-ghost h-8 text-xs" onClick={() => { setDraft(saved); save.reset(); }}>{t("Huỷ")}</button>
          <button className="btn-primary h-8 text-xs" disabled={save.isPending}>{t("Lưu bộ lọc")}</button>
        </div>}
      </form>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <ViewOptions projectId={projectId} view={view} fields={fields} />
    </> : undefined}>
      {!admin && saved && <span className="mono min-w-0 truncate text-xs leading-8 text-fg-subtle" title={saved}>{saved}</span>}
    </ListFilterBar>
  );
}

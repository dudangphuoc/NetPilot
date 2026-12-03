import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ProjectField, type ProjectView } from "@copilot/client";
import { ErrorBox, Field, t } from "@copilot/ui";
import { LAYOUTS, layoutLabel } from "./ViewTabs";
import { useSaveViewConfig } from "./ViewFilterBar";

const SORTS = ["created", "-created", "updated", "-updated", "title", "-title", "key", "-key"];
const ZOOMS = ["month", "quarter", "year"];

function sortLabel(s: string): string {
  const base = s.replace(/^-/, "");
  const name = base === "updated" ? t("Ngày cập nhật") : base === "title" ? t("Tiêu đề") : base === "key" ? t("Key") : t("Ngày tạo");
  return `${name} ${s.startsWith("-") ? "↓" : "↑"}`;
}

function zoomLabel(z: string): string {
  return z === "quarter" ? t("Quý") : z === "year" ? t("Năm") : t("Tháng");
}

export function ViewOptions({ projectId, view, fields }: { projectId: string; view: ProjectView; fields: ProjectField[] }) {
  const save = useSaveViewConfig(projectId, view);
  const layout = useLayout(projectId, view);
  const c = view.config;
  const groupable = fields.filter((f) => f.kind === "status" || f.kind === "single_select" || f.kind === "iteration");
  const dates = fields.filter((f) => f.kind === "date" || f.kind === "iteration");
  const pick = (label: string, value: string, onChange: (v: string) => void, choices: { id: string; name: string }[], empty: string) => (
    <Field label={label}>
      <select className="input text-xs" value={value} disabled={save.isPending} onChange={(e) => onChange(e.target.value)}>
        <option value="">{empty}</option>
        {choices.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}
      </select>
    </Field>
  );
  const groupChoices = [...groupable, { id: "assignee", name: t("Người làm") }];
  return (
    <div className="space-y-3 rounded-md border border-line bg-surface p-3">
      <ErrorBox error={save.error ? errorMessage(save.error) : layout.error ? errorMessage(layout.error) : null} />
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <Field label={t("Kiểu hiển thị")}>
          <select className="input text-xs" value={view.layout} onChange={(e) => layout.mutate(e.target.value)}>
            {LAYOUTS.map((l) => <option key={l} value={l}>{layoutLabel(l)}</option>)}
          </select>
        </Field>
        {view.layout === "board"
          ? pick(t("Cột theo"), c?.columnField ?? "", (v) => save.mutate({ columnField: v }), groupChoices, t("Trạng thái (mặc định)"))
          : pick(t("Nhóm theo"), c?.groupBy ?? "", (v) => save.mutate({ groupBy: v }), groupChoices, t("Không nhóm"))}
        {pick(t("Sắp xếp"), c?.sort ?? "", (v) => save.mutate({ sort: v }), SORTS.map((s) => ({ id: s, name: sortLabel(s) })), t("Mặc định"))}
        {view.layout === "roadmap" && <>
          {pick(t("Ngày bắt đầu"), c?.startField ?? "", (v) => save.mutate({ startField: v }), dates, t("Iteration (mặc định)"))}
          {pick(t("Ngày kết thúc"), c?.targetField ?? "", (v) => save.mutate({ targetField: v }), dates.filter((f) => f.kind === "date"), "—")}
          {pick(t("Thu phóng"), c?.zoom ?? "", (v) => save.mutate({ zoom: v }), ZOOMS.map((z) => ({ id: z, name: zoomLabel(z) })), zoomLabel("month"))}
        </>}
      </div>
      {view.layout !== "roadmap" && <VisibleFields fields={fields} chosen={c?.visibleFields ?? []} busy={save.isPending} onChange={(v) => save.mutate({ visibleFields: v })} />}
    </div>
  );
}

function useLayout(projectId: string, view: ProjectView) {
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (layout: string) => api.tasks.updateProjectView({ projectId, viewId: view.id, layout }),
    onSuccess: () => {
      void queries.invalidateQueries({ queryKey: ["task-project-views", projectId] });
      void queries.invalidateQueries({ queryKey: ["task-view-items", projectId, view.id] });
    },
  });
}

function VisibleFields({ fields, chosen, busy, onChange }: { fields: ProjectField[]; chosen: string[]; busy: boolean; onChange: (ids: string[]) => void }) {
  const shown = fields.filter((f) => f.name !== "Title");
  const toggle = (id: string) => onChange(chosen.includes(id) ? chosen.filter((x) => x !== id) : [...chosen, id]);
  return (
    <div>
      <div className="mb-1 text-xs font-semibold text-fg-subtle">{t("Trường hiển thị (bỏ trống = mặc định)")}</div>
      <div className="flex flex-wrap gap-x-4 gap-y-1">
        {shown.map((f) => (
          <label key={f.id} className="flex items-center gap-1.5 text-xs">
            <input type="checkbox" checked={chosen.includes(f.id)} disabled={busy} onChange={() => toggle(f.id)} />{f.name}
          </label>
        ))}
      </div>
    </div>
  );
}

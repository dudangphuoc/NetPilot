import { Field, t } from "@copilot/ui";
import { sprintStateLabel, useSprints } from "./SprintData";

export function SprintSelect({ value, projectId, onChange }: { value: string; projectId: string; onChange: (e: { target: { value: string } }) => void }) {
  const { sprints } = useSprints();
  const shown = sprints.filter((s) => s.id === value || (s.state !== "closed" && (!s.projectId || s.projectId === projectId)));
  return (
    <Field label={t("Sprint")}>
      <select className="input" value={value} onChange={onChange}>
        <option value="">{t("Backlog")}</option>
        {shown.map((s) => <option key={s.id} value={s.id}>{s.name} · {sprintStateLabel(s.state)}</option>)}
      </select>
    </Field>
  );
}

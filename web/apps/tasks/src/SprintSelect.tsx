import { Field, t } from "@copilot/ui";
import { useMaybeProject } from "./ProjectScope";
import { useFields } from "./taskData";
import { iterationField, iterationsOf, sprintStateLabel, useSprints } from "./SprintData";

export function SprintSelect({ value, projectId, onChange }: { value: string; projectId: string; onChange: (e: { target: { value: string } }) => void }) {
  const project = useMaybeProject();
  const { fields } = useFields(project?.id ?? "");
  const field = iterationField(fields);
  const { sprints } = useSprints(project?.id ?? "");
  const shown = iterationsOf(sprints, field).filter((s) => s.id === value || (s.state !== "closed" && (!s.projectId || !projectId || s.projectId === projectId)));
  return (
    <Field label={field?.name ?? t("Iteration")}>
      <select className="input" value={value} onChange={onChange}>
        <option value="">{t("Backlog")}</option>
        {shown.map((s) => <option key={s.id} value={s.id}>{s.name} · {sprintStateLabel(s.state)}</option>)}
      </select>
    </Field>
  );
}

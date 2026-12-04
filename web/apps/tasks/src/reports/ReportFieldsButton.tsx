import { useMutation, useQueryClient } from "@tanstack/react-query";
import { ListPlus } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { t } from "@copilot/ui";
import { useFields } from "../taskData";

const reportFields: { name: string; kind: string; options?: string[] }[] = [
  { name: "Status", kind: "status" },
  { name: "Health", kind: "single_select", options: ["On track", "At risk", "Late", "Needs update"] },
  { name: "Owner", kind: "text" },
  { name: "Commitment", kind: "date" },
  { name: "Forecast", kind: "date" },
  { name: "Forecast reason", kind: "text" },
  { name: "Decision", kind: "text" },
  { name: "Recommendation", kind: "text" },
  { name: "Decision due", kind: "date" },
  { name: "Workstream", kind: "text" },
];

export function ReportFieldsButton({ projectId, onError }: { projectId: string; onError: (message: string | null) => void }) {
  const { fields } = useFields(projectId);
  const queries = useQueryClient();
  const has = (name: string, kind: string) => fields.some((f) => f.name.toLowerCase() === name.toLowerCase() || (kind === "status" && f.kind === "status"));
  const missing = reportFields.filter((f) => !has(f.name, f.kind));
  const add = useMutation({
    mutationFn: async () => {
      for (const f of missing) {
        const created = await api.tasks.createProjectField({ projectId, name: f.name, kind: f.kind });
        if (f.options && created.field) {
          await api.tasks.setFieldOptions({ projectId, fieldId: created.field.id, options: f.options.map((name, position) => ({ id: "", name, color: "", category: "", position })) });
        }
      }
    },
    onMutate: () => onError(null),
    onError: (e) => onError(errorMessage(e)),
    onSettled: () => void queries.invalidateQueries({ queryKey: ["task-project-fields", projectId] }),
  });
  return (
    <button className="btn-ghost" disabled={missing.length === 0 || add.isPending} onClick={() => add.mutate()}
      title={missing.map((f) => f.name).join(", ")}>
      <ListPlus size={14} />{missing.length === 0 ? t("Đủ trường báo cáo") : t("Thêm trường báo cáo ({n})", { n: missing.length })}
    </button>
  );
}

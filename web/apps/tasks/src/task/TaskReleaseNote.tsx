import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, t } from "@copilot/ui";

export function TaskReleaseNote({ itemId, canWrite }: { itemId: string; canWrite: boolean }) {
  const qc = useQueryClient();
  const note = useQuery({ queryKey: ["task-release-note", itemId], queryFn: () => api.tasksReports.getTaskReleaseNote({ itemId }) });
  const [draft, setDraft] = useState("");
  useEffect(() => setDraft(note.data?.note ?? ""), [note.data?.note]);
  const save = useMutation({
    mutationFn: (value: string) => api.tasksReports.setTaskReleaseNote({ itemId, note: value }),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ["task-release-note", itemId] });
      void qc.invalidateQueries({ queryKey: ["sprint-report"] });
    },
  });
  if (note.error || (!canWrite && !note.data?.note)) return null;
  return (
    <Card title={t("Lý do chưa release")}>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {canWrite
        ? <textarea className="input min-h-16" value={draft} maxLength={2000} aria-label={t("Lý do chưa release")}
            placeholder={t("Ghi chú release hiện trong báo cáo sprint")}
            onChange={(e) => setDraft(e.target.value)} onBlur={() => draft !== (note.data?.note ?? "") && save.mutate(draft)} />
        : <div className="whitespace-pre-wrap text-sm">{note.data?.note}</div>}
    </Card>
  );
}

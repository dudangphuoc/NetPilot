import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, type CleanupProjectJiraResponse } from "@copilot/client";
import { Card, ConfirmDialog, ErrorBox, Field, t } from "@copilot/ui";
import { useInvalidateItems } from "../taskData";

export function JiraCleanup({ projectId }: { projectId: string }) {
  const invalidate = useInvalidateItems();
  const [keep, setKeep] = useState("");
  const [preview, setPreview] = useState<CleanupProjectJiraResponse | null>(null);
  const [done, setDone] = useState<number | null>(null);
  const count = useMutation({
    mutationFn: () => api.tasksJira.cleanupProjectJira({ projectId, keepKeys: keep, dryRun: true }),
    onSuccess: (r) => { setDone(null); setPreview(r); },
  });
  const run = useMutation({
    mutationFn: () => api.tasksJira.cleanupProjectJira({ projectId, keepKeys: keep, dryRun: false }),
    onSuccess: (r) => { setPreview(null); setDone(r.count); invalidate(); },
  });
  return (
    <Card title={t("Xoá task Jira ngoài phạm vi")}>
      <form className="flex flex-col gap-3 text-sm" onSubmit={(e) => { e.preventDefault(); count.mutate(); }}>
        <Field label={t("Key Jira cần giữ")}>
          <textarea className="input mono min-h-20" value={keep} onChange={(e) => setKeep(e.target.value)} placeholder="PS-1842, PS-1850" />
        </Field>
        <ErrorBox error={count.error ? errorMessage(count.error) : null} />
        {done !== null && <div className="text-xs text-success">{t("Đã xoá {n} task.", { n: done })}</div>}
        <div className="flex justify-end"><button className="btn-ghost" disabled={!keep.trim() || count.isPending}>{t("Đếm task sẽ xoá")}</button></div>
      </form>
      {preview && (
        <ConfirmDialog title={t("Xoá task Jira ngoài phạm vi")} action={t("Xoá {n} task", { n: preview.count })} busy={run.isPending || preview.count === 0}
          onConfirm={() => run.mutate()} onClose={() => setPreview(null)}>
          <p>{preview.count === 0 ? t("Không có task Jira nào ngoài danh sách key cần giữ.")
            : t("{n} task nhập từ Jira không nằm trong danh sách sẽ bị xoá và ngừng đồng bộ.", { n: preview.count })}</p>
          {preview.sampleKeys.length > 0 && <p className="mono mt-2 text-xs">{preview.sampleKeys.join(", ")}{preview.count > preview.sampleKeys.length ? ", …" : ""}</p>}
          <ErrorBox error={run.error ? errorMessage(run.error) : null} />
        </ConfirmDialog>
      )}
    </Card>
  );
}

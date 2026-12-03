import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { FileUp } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, Field, Sheet, t } from "@copilot/ui";

const ACCEPT = ".pdf,.docx,.pptx,.xlsx,.csv,.html,.htm,.md,.png,.jpg,.jpeg,.webp,.gif";

export function ImportLayoutDialog({ projectId, workspaceId, onClose, onImported }: {
  projectId: string; workspaceId: string; onClose: () => void; onImported: (name: string, body: string, warnings: string[]) => void;
}) {
  const [file, setFile] = useState<File | null>(null);
  const run = useMutation({
    mutationFn: async (f: File) => {
      const uploaded = await api.files.upload({ workspaceId, name: f.name, mediaType: f.type || "application/octet-stream", content: new Uint8Array(await f.arrayBuffer()) });
      return api.tasksReports.importReportLayout({ projectId, fileId: uploaded.file?.id ?? "" });
    },
    onSuccess: (r) => onImported(file?.name.replace(/\.[^.]+$/, "") ?? t("Layout mới"), r.bodyJson, r.warnings),
  });
  const footer = <>
    <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
    <button className="btn-primary" disabled={!file || !workspaceId || run.isPending} onClick={() => file && run.mutate(file)}>
      <FileUp size={14} />{run.isPending ? t("Đang nhập…") : t("Nhập")}
    </button>
  </>;
  return (
    <Sheet title={t("Nhập từ file")} onClose={onClose} footer={footer}>
      <div className="flex flex-col gap-4">
        <ErrorBox error={run.error ? errorMessage(run.error) : null} />
        <Field label={t("File")}>
          <input type="file" className="input" accept={ACCEPT} onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
        </Field>
      </div>
    </Sheet>
  );
}

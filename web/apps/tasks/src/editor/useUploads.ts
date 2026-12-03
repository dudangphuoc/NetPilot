import { useCallback, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { t } from "@copilot/ui";

export const MAX_ATTACHMENT_BYTES = 10 * 1024 * 1024;

export type UploadTarget = { workspaceId: string; itemId?: string };
export type UploadChip = { id: number; name: string };
export type Uploaded = { fileId: string; name: string; image: boolean };

let next = 0;

export function isImage(mediaType: string): boolean {
  return mediaType.startsWith("image/");
}

export function markdownFor(file: Uploaded): string {
  const name = file.name.replace(/[[\]]/g, "");
  return file.image ? `![${name}](/files/${file.fileId})` : `[${name}](/files/${file.fileId})`;
}

export function useUploads(target: UploadTarget | undefined) {
  const queries = useQueryClient();
  const [chips, setChips] = useState<UploadChip[]>([]);
  const [error, setError] = useState<string | null>(null);
  const upload = useCallback(async (file: File, inline: boolean): Promise<Uploaded | null> => {
    if (!target) return null;
    if (file.size > MAX_ATTACHMENT_BYTES) {
      setError(t("{name} lớn hơn 10 MB, không tải lên được.", { name: file.name }));
      return null;
    }
    const chip = { id: ++next, name: file.name };
    setChips((c) => [...c, chip]);
    setError(null);
    try {
      const mediaType = file.type || "application/octet-stream";
      const r = await api.files.upload({ workspaceId: target.workspaceId, name: file.name, mediaType, content: new Uint8Array(await file.arrayBuffer()) });
      const fileId = r.file?.id ?? "";
      if (!fileId) return null;
      if (target.itemId) {
        await api.tasksDetail.addTaskAttachment({ workspaceId: target.workspaceId, itemId: target.itemId, fileId, inline });
        void queries.invalidateQueries({ queryKey: ["task-attachments", target.workspaceId, target.itemId] });
      }
      return { fileId, name: file.name, image: isImage(mediaType) };
    } catch (e) {
      setError(errorMessage(e));
      return null;
    } finally {
      setChips((c) => c.filter((x) => x.id !== chip.id));
    }
  }, [target, queries]);
  return { chips, error, upload, clearError: () => setError(null) };
}

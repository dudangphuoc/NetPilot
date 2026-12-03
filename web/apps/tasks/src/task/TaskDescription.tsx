import { useState } from "react";
import { Pencil } from "lucide-react";
import type { TaskItem } from "@copilot/client";
import { Card, ErrorBox, t, useWorkspaceId } from "@copilot/ui";
import { Markdown } from "../Markdown";
import { RichTextEditor } from "../editor/RichTextEditor";
import { useUpdateItem } from "./useUpdateItem";

export function TaskDescription({ item, canWrite }: { item: TaskItem; canWrite: boolean }) {
  const ws = useWorkspaceId();
  const update = useUpdateItem(item);
  const [draft, setDraft] = useState<string | null>(null);
  const save = async () => {
    if (draft === null) return;
    if (draft === item.description) { setDraft(null); return; }
    try {
      await update.saveAsync({ description: draft });
      setDraft(null);
    } catch {
      return;
    }
  };
  const actions = canWrite && draft === null && (
    <button type="button" className="btn-ghost h-7 px-2 text-xs" onClick={() => { update.reset(); setDraft(item.description); }}><Pencil size={12} />{t("Sửa")}</button>
  );
  return (
    <Card title={t("Mô tả")} actions={actions}>
      {draft === null ? (
        item.description.trim()
          ? <Markdown text={item.description} />
          : <p className="text-sm text-fg-subtle">{canWrite ? t("Chưa có mô tả. Bấm Sửa để viết.") : t("Chưa có mô tả.")}</p>
      ) : (
        <div className="space-y-2">
          <ErrorBox error={update.error} />
          <RichTextEditor value={draft} onChange={setDraft} autoFocus upload={{ workspaceId: ws, itemId: item.id }} onSubmit={() => void save()} />
          <div className="flex justify-end gap-2">
            <button type="button" className="btn-ghost" disabled={update.pending} onClick={() => { update.reset(); setDraft(null); }}>{t("Huỷ")}</button>
            <button type="button" className="btn-primary" disabled={update.pending} onClick={() => void save()}>{t("Lưu")}</button>
          </div>
        </div>
      )}
    </Card>
  );
}

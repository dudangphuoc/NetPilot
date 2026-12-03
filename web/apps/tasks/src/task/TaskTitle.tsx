import { useState } from "react";
import type { TaskItem } from "@copilot/client";
import { ErrorBox, RelTime, t } from "@copilot/ui";
import { useUpdateItem } from "./useUpdateItem";

export function TaskTitle({ item, canWrite }: { item: TaskItem; canWrite: boolean }) {
  const update = useUpdateItem(item);
  const [draft, setDraft] = useState<string | null>(null);
  const commit = () => {
    const next = draft?.trim() ?? "";
    setDraft(null);
    if (next && next !== item.title) update.save({ title: next });
  };
  return (
    <div>
      {draft === null ? (
        <h1 className={canWrite ? "-mx-2 cursor-text rounded-md px-2 py-1 text-lg font-semibold hover:bg-surface-2" : "py-1 text-lg font-semibold"}
          onClick={() => { if (canWrite) setDraft(item.title); }}>{item.title}</h1>
      ) : (
        <input className="input h-9 text-lg font-semibold" autoFocus value={draft} aria-label={t("Tiêu đề")} onChange={(e) => setDraft(e.target.value)} onBlur={commit}
          onKeyDown={(e) => { if (e.key === "Enter") { e.preventDefault(); commit(); } if (e.key === "Escape") setDraft(null); }} />
      )}
      <div className="text-xs text-fg-subtle">{t("Cập nhật")} <RelTime at={item.updatedAt} /></div>
      {item.deletedRemoteAt && <div className="mt-2 rounded-md border border-line bg-surface-2 px-3 py-2 text-xs text-danger">{t("Issue gốc đã bị xoá ở hệ thống nguồn; task được giữ lại.")}</div>}
      <ErrorBox error={update.error} />
    </div>
  );
}

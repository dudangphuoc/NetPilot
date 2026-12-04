import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { cx, t, useWorkspaceId } from "@copilot/ui";
import { hoursOf, WorklogForm } from "../TaskWorklogs";
import { PropertyRow, VALUE_TEXT } from "./PropertyRow";

export function TimeRow({ itemId, canWrite }: { itemId: string; canWrite: boolean }) {
  const ws = useWorkspaceId();
  const [open, setOpen] = useState(false);
  const logs = useQuery({ queryKey: ["task-worklogs", ws, itemId], queryFn: () => api.tasks.listTaskWorklogs({ workspaceId: ws, itemId, limit: 1000 }), enabled: !!ws });
  const total = (logs.data?.worklogs ?? []).reduce((sum, w) => sum + w.seconds, 0);
  return (
    <PropertyRow label={t("Đã ghi giờ")} error={logs.error ? errorMessage(logs.error) : null}>
      <div className="flex h-8 items-center gap-2">
        <span data-pc="text" className={cx(VALUE_TEXT, "flex-1", total === 0 && "text-fg-subtle")}>{total > 0 ? t("{h} giờ", { h: hoursOf(total) }) : "—"}</span>
        {canWrite && (
          <button type="button" data-pc="control" className="btn-ghost h-8 shrink-0 px-2 py-0 text-xs" aria-expanded={open} onClick={() => setOpen((v) => !v)}>
            <Plus size={12} />{t("Ghi giờ")}
          </button>
        )}
      </div>
      {open && <div data-pc="skip" className="mb-1 rounded-md border border-line p-2"><WorklogForm itemId={itemId} onDone={() => setOpen(false)} /></div>}
    </PropertyRow>
  );
}

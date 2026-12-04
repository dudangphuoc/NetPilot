import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { t, useWorkspaceId } from "@copilot/ui";
import { hoursOf, WorklogForm } from "../TaskWorklogs";
import { PropertyRow } from "./PropertyRow";

export function TimeRow({ itemId, canWrite }: { itemId: string; canWrite: boolean }) {
  const ws = useWorkspaceId();
  const [open, setOpen] = useState(false);
  const logs = useQuery({ queryKey: ["task-worklogs", ws, itemId], queryFn: () => api.tasks.listTaskWorklogs({ workspaceId: ws, itemId, limit: 1000 }), enabled: !!ws });
  const total = (logs.data?.worklogs ?? []).reduce((sum, w) => sum + w.seconds, 0);
  return (
    <PropertyRow label={t("Đã ghi giờ")} error={logs.error ? errorMessage(logs.error) : null}>
      <div className="flex h-8 items-center gap-2 text-sm">
        <span className={total > 0 ? "" : "text-fg-subtle"}>{total > 0 ? t("{h} giờ", { h: hoursOf(total) }) : "—"}</span>
        {canWrite && (
          <button type="button" className="btn-ghost ml-auto h-7 px-2 text-xs" aria-expanded={open} onClick={() => setOpen((v) => !v)}>
            <Plus size={12} />{t("Ghi giờ")}
          </button>
        )}
      </div>
      {open && <div className="rounded-md border border-line p-2"><WorklogForm itemId={itemId} onDone={() => setOpen(false)} /></div>}
    </PropertyRow>
  );
}

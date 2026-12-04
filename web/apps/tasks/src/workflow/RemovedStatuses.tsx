import { t } from "@copilot/ui";
import type { Removed, StatusDraft } from "./workflowModel";

type Props = { removed: Removed[]; statuses: StatusDraft[]; onTarget: (id: string, to: string) => void; onRestore: (id: string) => void };

export function RemovedStatuses({ removed, statuses, onTarget, onRestore }: Props) {
  if (removed.length === 0) return null;
  return (
    <div className="space-y-1 rounded-md border border-line p-2 text-sm">
      <div className="font-medium">{t("Trạng thái sẽ xoá")}</div>
      {removed.map((r) => (
        <div key={r.id} className="flex flex-wrap items-center gap-2">
          <span className="line-through">{r.name}</span>
          {r.count > 0 && <>
            <span className="text-fg-muted">{t("{n} task chuyển sang", { n: r.count })}</span>
            <select className="input h-7 w-auto px-2 py-0 text-xs" value={statuses.some((s) => s.key === r.to) ? r.to : statuses[0]?.key ?? ""}
              onChange={(e) => onTarget(r.id, e.target.value)} aria-label={t("Chuyển task sang")}>
              {statuses.map((s) => <option key={s.key} value={s.key}>{s.name || t("(chưa đặt tên)")}</option>)}
            </select>
          </>}
          <button className="btn-ghost px-2 text-xs" onClick={() => onRestore(r.id)}>{t("Hoàn tác")}</button>
        </div>
      ))}
    </div>
  );
}

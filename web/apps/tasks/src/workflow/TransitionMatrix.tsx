import { InfoTip, t } from "@copilot/ui";
import type { LinkDraft, StatusDraft } from "./workflowModel";

type Props = { statuses: StatusDraft[]; restricted: boolean; links: LinkDraft[]; onRestrict: (on: boolean) => void; onToggle: (from: string, to: string) => void };

export function TransitionMatrix({ statuses, restricted, links, onRestrict, onToggle }: Props) {
  const has = (from: string, to: string) => links.some((l) => l.from === from && l.to === to);
  return (
    <div className="space-y-2 text-sm">
      <label className="flex items-center gap-2 font-medium">
        <input type="checkbox" checked={restricted} onChange={(e) => onRestrict(e.target.checked)} />
        {t("Giới hạn bước chuyển")}
        <InfoTip label={t("Hướng dẫn")}>{t("Tắt: mọi trạng thái chuyển được sang mọi trạng thái. Bật: chỉ các ô được chọn (hàng = từ, cột = tới). Đồng bộ Jira/GitHub và quy tắc tự động không bị giới hạn.")}</InfoTip>
      </label>
      {restricted && (
        <div className="overflow-x-auto">
          <table className="text-xs">
            <thead>
              <tr>
                <th className="px-2 py-1 text-left font-normal text-fg-subtle">{t("Từ / Tới")}</th>
                {statuses.map((s) => <th key={s.key} className="max-w-24 truncate px-2 py-1 font-medium" title={s.name}>{s.name}</th>)}
              </tr>
            </thead>
            <tbody>
              {statuses.map((from) => (
                <tr key={from.key} className="border-t border-line">
                  <th className="max-w-32 truncate px-2 py-1 text-left font-medium" title={from.name}>{from.name}</th>
                  {statuses.map((to) => (
                    <td key={to.key} className="px-2 py-1 text-center">
                      {from.key === to.key ? <span className="text-fg-subtle">·</span> : (
                        <input type="checkbox" checked={has(from.key, to.key)} onChange={() => onToggle(from.key, to.key)}
                          aria-label={`${from.name} → ${to.name}`} />
                      )}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

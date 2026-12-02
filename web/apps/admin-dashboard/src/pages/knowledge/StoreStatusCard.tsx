import { RotateCw } from "lucide-react";
import type { WorkspaceStoreStatus } from "@copilot/client";
import { Badge, Card, RelTime, t } from "@copilot/ui";
import { Meter } from "./Meter";

const tone = { active: "emerald", migrating: "sky", failed: "rose" } as const;

function stateLabel(state: string): string {
  return state === "migrating" ? t("Đang chuyển store") : state === "failed" ? t("Chuyển store thất bại") : t("Đang hoạt động");
}

export function StoreStatusCard({ status, fallbackName, canMove, retrying, onRetry }: {
  status: WorkspaceStoreStatus | undefined; fallbackName: string; canMove: boolean; retrying: boolean; onRetry: (storeId: string) => void;
}) {
  const state = status?.state || "active";
  const name = status?.storeName || fallbackName || "—";
  const done = status?.sourcesDone ?? 0;
  const total = status?.sourcesTotal ?? 0;
  return (
    <Card title={t("Store vector đang dùng")} actions={<Badge tone={tone[state as keyof typeof tone] ?? "slate"}>{stateLabel(state)}</Badge>}>
      <div className="text-base font-semibold break-words">{name}</div>
      <div className="mt-0.5 text-xs text-fg-muted">{t("Cập nhật")} <RelTime at={status?.updatedAt} /></div>
      {state === "migrating" && (
        <div className="mt-3 space-y-1.5">
          <div className="text-sm">{t("Đang chuyển sang {name}", { name: status?.targetStoreName || "—" })}</div>
          <Meter value={done} max={Math.max(total, 1)} label={t("Tiến độ chuyển store")} progress />
          <div className="text-xs tabular-nums text-fg-muted">{t("{done}/{total} nguồn", { done, total })}</div>
          <p className="text-xs text-fg-muted">{t("Tìm kiếm vẫn dùng store cũ cho tới khi chuyển xong; tài liệu mới được ghi vào cả hai store.")}</p>
        </div>
      )}
      {state === "failed" && (
        <div className="mt-3 space-y-2">
          <div className="text-sm">{t("Chuyển sang {name} thất bại; workspace vẫn dùng store cũ.", { name: status?.targetStoreName || "—" })}</div>
          {status?.error && <div className="rounded-md border border-danger/30 bg-danger/10 px-3 py-2 text-sm text-danger break-words">{status.error}</div>}
          {canMove && status?.targetStoreId && (
            <button className="btn-primary" disabled={retrying} onClick={() => onRetry(status.targetStoreId)}><RotateCw size={14} /> {t("Thử lại")}</button>
          )}
        </div>
      )}
    </Card>
  );
}

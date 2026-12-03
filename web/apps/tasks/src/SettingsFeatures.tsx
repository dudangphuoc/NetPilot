import { errorMessage } from "@copilot/client";
import { Card, ErrorBox, RelTime, Skeleton, StatusBadge, t } from "@copilot/ui";
import { usePolicies, useSetPolicy, type FeatureKey } from "./features";

const FEATURES: { key: FeatureKey; label: string; hint: string }[] = [
  { key: "tasks", label: "Quản lý task", hint: "Trang Task của workspace; các tính năng dưới đây cần mục này bật." },
  { key: "tasks-jira", label: "Jira", hint: "Đồng bộ issue với Jira." },
  { key: "tasks-github", label: "GitHub", hint: "Pull request, review và merge trên GitHub." },
  { key: "tasks-history", label: "Lịch sử và release", hint: "Dòng thời gian, ghi chú quyết định, release. Muốn nạp dòng thời gian vào Tri thức (mọi thành viên đọc được), tạo connector loại API đẩy tên tasks-history ở trang Tri thức." },
  { key: "tasks-reports", label: "Template và PDF", hint: "Template theo section và xuất PDF." },
  { key: "tasks-quality", label: "Thống kê chất lượng", hint: "Chỉ số theo tháng cho từng người." },
];

export function SettingsFeatures() {
  const { query } = usePolicies();
  const set = useSetPolicy();
  const byKey = new Map((query.data?.policies ?? []).map((p) => [p.feature, p]));
  const isOn = (key: FeatureKey) => byKey.get(key)?.enabled ?? true;
  const coreOn = isOn("tasks");
  const toggle = (key: FeatureKey) => {
    const enabled = !isOn(key);
    if (key === "tasks" && !enabled && !confirm(t("Tắt quản lý task cho cả workspace? Mọi người sẽ không mở được trang Task cho tới khi bật lại; dữ liệu vẫn được giữ."))) return;
    set.mutate({ feature: key, enabled, settingsJson: byKey.get(key)?.settingsJson ?? "" });
  };
  return (
    <Card title={t("Tính năng")}>
      <p className="mb-2 text-xs text-fg-muted">{t("Mọi tính năng bật sẵn. Tắt mục nào thì mục đó ẩn với cả workspace cho tới khi bật lại.")}</p>
      <ErrorBox error={set.error ? errorMessage(set.error) : null} />
      {query.isLoading ? <Skeleton rows={6} /> : (
        <div className="space-y-2">
          {FEATURES.map((f) => {
            const p = byKey.get(f.key);
            const on = isOn(f.key);
            return (
              <div key={f.key} className="flex items-center justify-between gap-3 rounded-md border border-line p-3" data-feature={f.key}>
                <div className="min-w-0">
                  <div className="flex items-center gap-2 font-medium">{t(f.label)}<span className="mono text-xs text-fg-subtle">{f.key}</span></div>
                  <div className="text-xs text-fg-muted">{t(f.hint)}{f.key !== "tasks" && !coreOn && on ? ` ${t("Chưa có hiệu lực vì Quản lý task đang tắt.")}` : ""}</div>
                  {p?.updatedAt && <div className="text-xs text-fg-subtle">{t("Sửa lần cuối")} <RelTime at={p.updatedAt} /></div>}
                </div>
                <div className="flex shrink-0 items-center gap-2">
                  <StatusBadge status={on ? "ok" : "cancelled"} />
                  <button className={on ? "btn-ghost" : "btn-primary"} disabled={set.isPending} onClick={() => toggle(f.key)}>{on ? t("Tắt") : t("Bật")}</button>
                </div>
              </div>
            );
          })}
        </div>
      )}
    </Card>
  );
}

import { Card, t } from "@copilot/ui";

export function SettingsFeatureOff({ title, name }: { title: string; name: string }) {
  return (
    <Card title={title}>
      <div className="text-sm text-fg-muted">{t("Tính năng {name} đang tắt, nhờ quản trị viên bật ở Admin Dashboard.", { name })}</div>
    </Card>
  );
}

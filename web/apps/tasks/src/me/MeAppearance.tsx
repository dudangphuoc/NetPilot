import { Card, LanguageSwitch, t, ThemeToggle } from "@copilot/ui";

export function MeAppearance() {
  return (
    <Card title={t("Giao diện")}>
      <div className="grid gap-2 text-sm sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div className="flex min-h-9 items-center justify-between gap-2"><span>{t("Sáng / tối")}</span><ThemeToggle /></div>
        <div className="flex min-h-9 items-center justify-between gap-2"><span>{t("Ngôn ngữ")}</span><LanguageSwitch /></div>
      </div>
    </Card>
  );
}

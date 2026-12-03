import { Empty, PageHeader, t } from "@copilot/ui";
import { overviewLabels, overviewSections, type OverviewSection } from "./features";

export function PendingPage({ title, overview }: { title?: string; overview?: string }) {
  const known = overview && (overviewSections as readonly string[]).includes(overview) ? overview as OverviewSection : null;
  const heading = title ?? (known ? overviewLabels[known] : "Tổng quan");
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t(heading)} />
        <Empty>{t("Đang làm")}</Empty>
      </div>
    </div>
  );
}

import { ReportsHome } from "../reports/ReportsHome";
import { LayoutEditor } from "../reports/LayoutEditor";

export function OverviewReports() {
  return <ReportsHome projectId="" />;
}

export function OverviewReport({ layoutId }: { layoutId: string }) {
  return <LayoutEditor key={layoutId} projectId="" layoutId={layoutId} />;
}

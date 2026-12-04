import { I18nRoot, Login, SessionProvider } from "@copilot/ui";
import { StrictMode, type ReactNode } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createRootRoute, createRoute, createRouter, Outlet, redirect, RouterProvider } from "@tanstack/react-router";
import "../../../packages/ui/src/index.css";
import "./tasks.css";
import { Shell } from "./Shell";
import { TasksPage } from "./TasksPage";
import { PrsPage } from "./PrsPage";
import { HistoryPage } from "./HistoryPage";
import { ReleasesPage } from "./ReleasesPage";
import { ReleasePage } from "./ReleasePage";
import { ProjectList } from "./ProjectList";
import { ProjectScope } from "./ProjectScope";
import { ProjectSettings } from "./ProjectSettings";
import { InsightsPage } from "./InsightsPage";
import { BotPage } from "./BotPage";
import { globalSections, lastProject } from "./features";
import { ItemsPage } from "./overview/ItemsPage";
import { MembersPage } from "./overview/MembersPage";
import { PerformancePage } from "./overview/PerformancePage";
import { QualityPage } from "./overview/QualityPage";
import { OverviewReport, OverviewReports } from "./overview/OverviewReports";
import { TemplatesPage } from "./overview/TemplatesPage";
import { ReportsHome } from "./reports/ReportsHome";
import { LayoutEditor } from "./reports/LayoutEditor";
import { SprintReportEditor } from "./reports/sprint/SprintReportEditor";
import { InvitePage } from "./access/InvitePage";
import { JoinPage } from "./access/JoinPage";
import { MePage } from "./me/MePage";
import { GlobalSettings } from "./GlobalSettings";
import { PublicProject } from "./public/PublicProject";
import { PublicItem } from "./public/PublicItem";
import { PublicItemGate } from "./public/PublicItemGate";
import { PublicHome } from "./public/PublicHome";
import { ItemRoute } from "./public/ItemRoute";

const root = createRootRoute({ component: () => <Outlet /> });
const app = createRoute({
  getParentRoute: () => root, id: "app",
  component: () => (
    <SessionProvider preferHost signedOut={<PublicHome login={<Login title="Copilot Projects" />} fallback={<PublicItemGate fallback={<Login title="Copilot Projects" />} />} />}>
      <Shell />
    </SessionProvider>
  ),
});
const projects = createRoute({ getParentRoute: () => app, path: "/", component: () => <ProjectList /> });
const overviewHome = createRoute({ getParentRoute: () => app, path: "/overview", beforeLoad: () => { throw redirect({ to: "/" }); } });
const overviewConnections = createRoute({
  getParentRoute: () => app, path: "/overview/connections",
  beforeLoad: () => { throw redirect({ to: "/settings/$section", params: { section: "connections" } }); },
});
const globalHome = createRoute({
  getParentRoute: () => app, path: "/settings",
  beforeLoad: () => { throw redirect({ to: "/settings/$section", params: { section: "ai" } }); },
});
const globalSettings = createRoute({
  getParentRoute: () => app, path: "/settings/$section",
  validateSearch: (s: Record<string, unknown>): { project?: string } => (typeof s.project === "string" ? { project: s.project } : {}),
  component: () => <GlobalSettings key={globalSettings.useParams().section} section={globalSettings.useParams().section} projectId={globalSettings.useSearch().project} />,
});
const overviewTemplate = createRoute({
  getParentRoute: () => app, path: "/overview/report-templates/$templateId",
  component: () => <SprintReportEditor projectId="" templateRef={overviewTemplate.useParams().templateId} />,
});
const overviewReport = createRoute({ getParentRoute: () => app, path: "/overview/reports/$layoutId", component: () => <OverviewReport layoutId={overviewReport.useParams().layoutId} /> });
const overviewPages: Record<string, () => ReactNode> = {
  items: () => <ItemsPage />, members: () => <MembersPage />, performance: () => <PerformancePage />, quality: () => <QualityPage />,
  reports: () => <OverviewReports />, templates: () => <TemplatesPage />,
};
const overview = createRoute({
  getParentRoute: () => app, path: "/overview/$section",
  beforeLoad: ({ params }) => { if (!overviewPages[params.section]) throw redirect({ to: "/" }); },
  component: () => overviewPages[overview.useParams().section]?.(),
});
const meHome = createRoute({
  getParentRoute: () => app, path: "/me",
  beforeLoad: () => { throw redirect({ to: "/me/$section", params: { section: "tasks" } }); },
});
const me = createRoute({ getParentRoute: () => app, path: "/me/$section", component: () => <MePage key={me.useParams().section} section={me.useParams().section} /> });
const join = createRoute({ getParentRoute: () => app, path: "/join/$code", component: () => <JoinPage code={join.useParams().code} /> });
const project = createRoute({
  getParentRoute: () => app, path: "/p/$projectId",
  component: () => { const { projectId } = project.useParams(); return <ProjectScope key={projectId} projectId={projectId}><Outlet /></ProjectScope>; },
});
const items = createRoute({ getParentRoute: () => project, path: "/", component: () => <TasksPage /> });
const view = createRoute({ getParentRoute: () => project, path: "/v/$viewId", component: () => <TasksPage viewId={view.useParams().viewId} /> });
const item = createRoute({
  getParentRoute: () => project, path: "/i/$itemId",
  component: () => <ItemRoute projectId={item.useParams().projectId} itemId={item.useParams().itemId} /> });
const itemFull = createRoute({
  getParentRoute: () => project, path: "/i/$itemId/full",
  component: () => <ItemRoute projectId={itemFull.useParams().projectId} itemId={itemFull.useParams().itemId} full /> });
const prs = createRoute({ getParentRoute: () => project, path: "/prs", component: () => <PrsPage /> });
const history = createRoute({ getParentRoute: () => project, path: "/history", component: () => <HistoryPage /> });
const reports = createRoute({ getParentRoute: () => project, path: "/reports", component: () => <ReportsHome projectId={reports.useParams().projectId} /> });
const report = createRoute({ getParentRoute: () => project, path: "/reports/$layoutId", component: () => { const { projectId, layoutId } = report.useParams(); return <LayoutEditor key={layoutId} projectId={projectId} layoutId={layoutId} />; } });
const sprintReport = createRoute({
  getParentRoute: () => project, path: "/sprint-report/$templateId",
  component: () => { const { projectId, templateId } = sprintReport.useParams(); return <SprintReportEditor key={templateId} projectId={projectId} templateRef={templateId} />; },
});
const releases = createRoute({ getParentRoute: () => project, path: "/releases", component: () => <ReleasesPage /> });
const release = createRoute({
  getParentRoute: () => project, path: "/releases/$releaseId",
  component: () => <ReleasePage key={release.useParams().releaseId} releaseId={release.useParams().releaseId} />,
});
const insights = createRoute({ getParentRoute: () => project, path: "/insights", component: () => <InsightsPage /> });
const bot = createRoute({ getParentRoute: () => project, path: "/bot", component: () => <BotPage /> });
const settingsHome = createRoute({
  getParentRoute: () => project, path: "/settings",
  beforeLoad: ({ params }) => { throw redirect({ to: "/p/$projectId/settings/$section", params: { projectId: params.projectId, section: "general" } }); },
});
const settings = createRoute({
  getParentRoute: () => project, path: "/settings/$section",
  beforeLoad: ({ params }) => {
    if ((globalSections as readonly string[]).includes(params.section))
      throw redirect({ to: "/settings/$section", params: { section: params.section }, search: { project: params.projectId } });
  },
  component: () => <ProjectSettings key={settings.useParams().section} section={settings.useParams().section} />,
});

function toProject(): string {
  const id = lastProject();
  if (!id) throw redirect({ to: "/" });
  return id;
}

const legacyItem = createRoute({
  getParentRoute: () => app, path: "/i/$itemId",
  beforeLoad: ({ params }) => { throw redirect({ to: "/p/$projectId/i/$itemId", params: { projectId: toProject(), itemId: params.itemId } }); },
});
const legacyReleases = createRoute({
  getParentRoute: () => app, path: "/releases",
  beforeLoad: () => { throw redirect({ to: "/p/$projectId/releases", params: { projectId: toProject() } }); },
});
const legacyRelease = createRoute({
  getParentRoute: () => app, path: "/releases/$releaseId",
  beforeLoad: ({ params }) => { throw redirect({ to: "/p/$projectId/releases/$releaseId", params: { projectId: toProject(), releaseId: params.releaseId } }); },
});

const invite = createRoute({ getParentRoute: () => root, path: "/invite/$token", component: () => <InvitePage token={invite.useParams().token} /> });
const publicProject = createRoute({ getParentRoute: () => root, path: "/public/$slug", component: () => <PublicProject slug={publicProject.useParams().slug} /> });
const publicItem = createRoute({
  getParentRoute: () => root, path: "/public/$slug/i/$number",
  component: () => <PublicItem slug={publicItem.useParams().slug} number={publicItem.useParams().number} />,
});

const router = createRouter({
  routeTree: root.addChildren([
    app.addChildren([
      projects, overviewHome, overviewConnections, globalHome, globalSettings, overviewReport, overviewTemplate, overview, meHome, me, join,
      project.addChildren([items, view, item, itemFull, prs, history, reports, report, sprintReport, releases, release, insights, bot, settingsHome, settings]),
      legacyItem, legacyReleases, legacyRelease,
    ]),
    invite, publicProject, publicItem,
  ]),
  basepath: "/projects",
});
declare module "@tanstack/react-router" { interface Register { router: typeof router } }

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <I18nRoot><QueryClientProvider client={queries}><RouterProvider router={router} /></QueryClientProvider></I18nRoot>
  </StrictMode>,
);

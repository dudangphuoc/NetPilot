import { I18nRoot, Login, SessionProvider } from "@copilot/ui";
import { StrictMode } from "react";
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
import { TemplatesPage } from "./TemplatesPage";
import { StatsPage } from "./StatsPage";
import { ProjectList } from "./ProjectList";
import { ProjectScope } from "./ProjectScope";
import { ProjectSettings } from "./ProjectSettings";
import { InsightsPage } from "./InsightsPage";
import { BotPage } from "./BotPage";
import { lastProject } from "./features";

const root = createRootRoute({ component: () => <SessionProvider preferHost signedOut={<Login title="Copilot Tasks" />}><Shell /></SessionProvider> });
const projects = createRoute({ getParentRoute: () => root, path: "/", component: () => <ProjectList /> });
const project = createRoute({
  getParentRoute: () => root, path: "/p/$projectId",
  component: () => { const { projectId } = project.useParams(); return <ProjectScope key={projectId} projectId={projectId}><Outlet /></ProjectScope>; },
});
const items = createRoute({ getParentRoute: () => project, path: "/", component: () => <TasksPage /> });
const view = createRoute({ getParentRoute: () => project, path: "/v/$viewId", component: () => <TasksPage viewId={view.useParams().viewId} /> });
const item = createRoute({ getParentRoute: () => project, path: "/i/$itemId", component: () => <TasksPage itemId={item.useParams().itemId} /> });
const prs = createRoute({ getParentRoute: () => project, path: "/prs", component: () => <PrsPage /> });
const history = createRoute({ getParentRoute: () => project, path: "/history", component: () => <HistoryPage /> });
const releases = createRoute({ getParentRoute: () => project, path: "/releases", component: () => <ReleasesPage /> });
const release = createRoute({
  getParentRoute: () => project, path: "/releases/$releaseId",
  component: () => <ReleasePage key={release.useParams().releaseId} releaseId={release.useParams().releaseId} />,
});
const templates = createRoute({ getParentRoute: () => project, path: "/templates", component: () => <TemplatesPage /> });
const stats = createRoute({ getParentRoute: () => project, path: "/stats", component: () => <StatsPage /> });
const insights = createRoute({ getParentRoute: () => project, path: "/insights", component: () => <InsightsPage /> });
const bot = createRoute({ getParentRoute: () => project, path: "/bot", component: () => <BotPage /> });
const settingsHome = createRoute({
  getParentRoute: () => project, path: "/settings",
  beforeLoad: ({ params }) => { throw redirect({ to: "/p/$projectId/settings/$section", params: { projectId: params.projectId, section: "general" } }); },
});
const settings = createRoute({
  getParentRoute: () => project, path: "/settings/$section",
  component: () => <ProjectSettings key={settings.useParams().section} section={settings.useParams().section} />,
});

function toProject(): string {
  const id = lastProject();
  if (!id) throw redirect({ to: "/" });
  return id;
}

const legacyItem = createRoute({
  getParentRoute: () => root, path: "/i/$itemId",
  beforeLoad: ({ params }) => { throw redirect({ to: "/p/$projectId/i/$itemId", params: { projectId: toProject(), itemId: params.itemId } }); },
});
const legacyReleases = createRoute({
  getParentRoute: () => root, path: "/releases",
  beforeLoad: () => { throw redirect({ to: "/p/$projectId/releases", params: { projectId: toProject() } }); },
});
const legacyRelease = createRoute({
  getParentRoute: () => root, path: "/releases/$releaseId",
  beforeLoad: ({ params }) => { throw redirect({ to: "/p/$projectId/releases/$releaseId", params: { projectId: toProject(), releaseId: params.releaseId } }); },
});

const router = createRouter({
  routeTree: root.addChildren([
    projects,
    project.addChildren([items, view, item, prs, history, releases, release, templates, stats, insights, bot, settingsHome, settings]),
    legacyItem, legacyReleases, legacyRelease,
  ]),
  basepath: "/tasks",
});
declare module "@tanstack/react-router" { interface Register { router: typeof router } }

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <I18nRoot><QueryClientProvider client={queries}><RouterProvider router={router} /></QueryClientProvider></I18nRoot>
  </StrictMode>,
);

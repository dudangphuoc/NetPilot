import { I18nRoot, Login, SessionProvider } from "@copilot/ui";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createRootRoute, createRoute, createRouter, RouterProvider } from "@tanstack/react-router";
import "../../../packages/ui/src/index.css";
import "./tasks.css";
import { FeatureGate, Shell } from "./Shell";
import { TasksPage } from "./TasksPage";
import { PrsPage } from "./PrsPage";
import { HistoryPage } from "./HistoryPage";
import { ReleasesPage } from "./ReleasesPage";
import { ReleasePage } from "./ReleasePage";
import { TemplatesPage } from "./TemplatesPage";
import { StatsPage } from "./StatsPage";
import { SettingsPage } from "./SettingsPage";

const root = createRootRoute({ component: () => <SessionProvider preferHost signedOut={<Login title="Copilot Tasks" />}><Shell /></SessionProvider> });
const list = createRoute({ getParentRoute: () => root, path: "/", component: () => <TasksPage /> });
const item = createRoute({ getParentRoute: () => root, path: "/i/$itemId", component: () => <TasksPage itemId={item.useParams().itemId} /> });
const prs = createRoute({ getParentRoute: () => root, path: "/prs", component: () => <FeatureGate feature="tasks-github"><PrsPage /></FeatureGate> });
const history = createRoute({ getParentRoute: () => root, path: "/history", component: () => <FeatureGate feature="tasks-history"><HistoryPage /></FeatureGate> });
const releases = createRoute({ getParentRoute: () => root, path: "/releases", component: () => <FeatureGate feature="tasks-history"><ReleasesPage /></FeatureGate> });
const release = createRoute({
  getParentRoute: () => root, path: "/releases/$releaseId",
  component: () => <FeatureGate feature="tasks-history"><ReleasePage key={release.useParams().releaseId} releaseId={release.useParams().releaseId} /></FeatureGate>,
});
const templates = createRoute({ getParentRoute: () => root, path: "/templates", component: () => <FeatureGate feature="tasks-reports"><TemplatesPage /></FeatureGate> });
const stats = createRoute({ getParentRoute: () => root, path: "/stats", component: () => <FeatureGate feature="tasks-quality"><StatsPage /></FeatureGate> });
const settings = createRoute({ getParentRoute: () => root, path: "/settings", component: () => <SettingsPage /> });
const router = createRouter({ routeTree: root.addChildren([list, item, prs, history, releases, release, templates, stats, settings]), basepath: "/tasks" });
declare module "@tanstack/react-router" { interface Register { router: typeof router } }

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <I18nRoot><QueryClientProvider client={queries}><RouterProvider router={router} /></QueryClientProvider></I18nRoot>
  </StrictMode>,
);

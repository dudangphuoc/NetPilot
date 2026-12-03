import { I18nRoot, Login, SessionProvider } from "@copilot/ui";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createRootRoute, createRoute, createRouter, RouterProvider } from "@tanstack/react-router";
import "../../../packages/ui/src/index.css";
import "./tasks.css";
import { Shell } from "./Shell";
import { TasksPage } from "./TasksPage";

const root = createRootRoute({ component: () => <SessionProvider preferHost signedOut={<Login title="Copilot Tasks" />}><Shell /></SessionProvider> });
const list = createRoute({ getParentRoute: () => root, path: "/", component: () => <TasksPage /> });
const item = createRoute({ getParentRoute: () => root, path: "/i/$itemId", component: () => <TasksPage itemId={item.useParams().itemId} /> });
const router = createRouter({ routeTree: root.addChildren([list, item]), basepath: "/tasks" });
declare module "@tanstack/react-router" { interface Register { router: typeof router } }

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <I18nRoot><QueryClientProvider client={queries}><RouterProvider router={router} /></QueryClientProvider></I18nRoot>
  </StrictMode>,
);

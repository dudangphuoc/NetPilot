import { createRootRoute, createRoute, createRouter, lazyRouteComponent } from "@tanstack/react-router";
import { Login, SessionProvider } from "@copilot/ui";
import { Shell } from "./Shell";
import { Overview } from "./pages/Overview";

const Sessions = lazyRouteComponent(() => import("./pages/Sessions"), "Sessions");
const Approvals = lazyRouteComponent(() => import("./pages/Approvals"), "Approvals");
const KillSwitch = lazyRouteComponent(() => import("./pages/KillSwitch"), "KillSwitch");
const Providers = lazyRouteComponent(() => import("./pages/Providers"), "Providers");
const Agents = lazyRouteComponent(() => import("./pages/Agents"), "Agents");
const Tools = lazyRouteComponent(() => import("./pages/Tools"), "Tools");
const Policies = lazyRouteComponent(() => import("./pages/Policies"), "Policies");
const Environments = lazyRouteComponent(() => import("./pages/Environments"), "Environments");
const Members = lazyRouteComponent(() => import("./pages/Members"), "Members");
const Playground = lazyRouteComponent(() => import("./pages/Playground"), "Playground");
const Decision = lazyRouteComponent(() => import("./pages/Decision"), "Decision");
const Audit = lazyRouteComponent(() => import("./pages/Audit"), "Audit");
const Infra = lazyRouteComponent(() => import("./pages/Infra"), "Infra");
const Evals = lazyRouteComponent(() => import("./pages/Evals"), "Evals");
const Usage = lazyRouteComponent(() => import("./pages/Usage"), "Usage");
const Knowledge = lazyRouteComponent(() => import("./pages/Knowledge"), "Knowledge");
const DataFlow = lazyRouteComponent(() => import("./pages/DataFlow"), "DataFlow");
const Users = lazyRouteComponent(() => import("./pages/Users"), "Users");
const Workspaces = lazyRouteComponent(() => import("./pages/Workspaces"), "Workspaces");
const AssistantProfile = lazyRouteComponent(() => import("./pages/AssistantProfile"), "AssistantProfile");
const Roles = lazyRouteComponent(() => import("./pages/Roles"), "Roles");
const Tasks = lazyRouteComponent(() => import("./pages/Tasks"), "Tasks");

const root = createRootRoute({ component: () => <SessionProvider signedOut={<Login title="Copilot Admin" />}><Shell /></SessionProvider> });
const page = <P extends string>(path: P, component: Parameters<typeof createRoute>[0]["component"]) => createRoute({ getParentRoute: () => root, path, component });
const sessionView = createRoute({ getParentRoute: () => root, path: "/sessions/$runId", component: lazyRouteComponent(() => import("./pages/SessionView").then((m) => ({ default: () => <m.SessionView runId={sessionView.useParams().runId} /> }))) });

const tree = root.addChildren([
  page("/", Overview), page("/sessions", Sessions), sessionView, page("/approvals", Approvals), page("/kill-switch", KillSwitch),
  page("/providers", Providers), page("/agents", Agents), page("/tools", Tools), page("/policies", Policies), page("/environments", Environments), page("/members", Members),
  page("/playground", Playground), page("/decision", Decision), page("/audit", Audit), page("/infra", Infra), page("/evals", Evals), page("/usage", Usage), page("/knowledge", Knowledge), page("/flow", DataFlow), page("/users", Users), page("/workspaces", Workspaces), page("/profile", AssistantProfile), page("/roles", Roles), page("/tasks", Tasks),
]);

export const router = createRouter({ routeTree: tree, basepath: "/admin-dashboard" });

declare module "@tanstack/react-router" {
  interface Register { router: typeof router }
}

import { createRootRoute, createRoute, createRouter } from "@tanstack/react-router";
import { Login, SessionProvider } from "@copilot/ui";
import { Shell } from "./Shell";
import { Overview } from "./pages/Overview";
import { Sessions } from "./pages/Sessions";
import { SessionView } from "./pages/SessionView";
import { Approvals } from "./pages/Approvals";
import { KillSwitch } from "./pages/KillSwitch";
import { Providers } from "./pages/Providers";
import { Agents } from "./pages/Agents";
import { Tools } from "./pages/Tools";
import { Policies } from "./pages/Policies";
import { Members } from "./pages/Members";
import { Playground } from "./pages/Playground";
import { Decision } from "./pages/Decision";
import { Audit } from "./pages/Audit";
import { Infra } from "./pages/Infra";
import { Evals } from "./pages/Evals";
import { Usage } from "./pages/Usage";

const root = createRootRoute({ component: () => <SessionProvider signedOut={<Login title="Copilot DevTools" />}><Shell /></SessionProvider> });
const page = <P extends string>(path: P, component: () => React.ReactNode) => createRoute({ getParentRoute: () => root, path, component });
const sessionView = createRoute({ getParentRoute: () => root, path: "/sessions/$runId", component: () => <SessionView runId={sessionView.useParams().runId} /> });

const tree = root.addChildren([
  page("/", Overview), page("/sessions", Sessions), sessionView, page("/approvals", Approvals), page("/kill-switch", KillSwitch),
  page("/providers", Providers), page("/agents", Agents), page("/tools", Tools), page("/policies", Policies), page("/members", Members),
  page("/playground", Playground), page("/decision", Decision), page("/audit", Audit), page("/infra", Infra), page("/evals", Evals), page("/usage", Usage),
]);

export const router = createRouter({ routeTree: tree, basepath: "/devtools" });

declare module "@tanstack/react-router" {
  interface Register { router: typeof router }
}

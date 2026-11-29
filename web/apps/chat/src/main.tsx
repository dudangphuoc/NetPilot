import { I18nRoot } from "@copilot/ui";
import { StrictMode, useState } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createRootRoute, createRoute, createRouter, Outlet, RouterProvider, useParams } from "@tanstack/react-router";
import "../../../packages/ui/src/index.css";
import "./chat.css";
import { Login, SessionProvider, cx } from "@copilot/ui";
import { Sidebar } from "./Sidebar";
import { Conversation } from "./Conversation";
import { CommandPalette } from "./CommandPalette";
import { McpApprovals } from "./McpApprovals";
import { McpConnect } from "./McpConnect";
import { InviteJoin } from "./InviteJoin";

function Layout() {
  const [open, setOpen] = useState(false);
  const params = useParams({ strict: false }) as { threadId?: string };
  return (
    <SessionProvider preferHost signedOut={<Login title="Copilot" allowSignup />}>
      <div className="chat-app flex h-full bg-bg text-fg">
        <aside className={cx("chat-side fixed inset-y-0 left-0 z-30 w-72 border-r border-line transition-transform md:static md:translate-x-0", open ? "translate-x-0" : "-translate-x-full")}>
          <Sidebar activeId={params.threadId} onNavigate={() => setOpen(false)} />
        </aside>
        {open && <div className="fixed inset-0 z-20 bg-black/40 md:hidden" onClick={() => setOpen(false)} />}
        <main className="min-w-0 flex-1"><Outlet /></main>
      </div>
      <MenuBridge set={setOpen} />
      <CommandPalette />
      <McpApprovals />
      <InviteJoin />
    </SessionProvider>
  );
}

let openMenu: () => void = () => undefined;
function MenuBridge({ set }: { set: (v: boolean) => void }) { openMenu = () => set(true); return null; }

const root = createRootRoute({ component: Layout });
const home = createRoute({ getParentRoute: () => root, path: "/", component: () => <Conversation onMenu={() => openMenu()} /> });
const thread = createRoute({ getParentRoute: () => root, path: "/t/$threadId", component: () => <Conversation threadId={thread.useParams().threadId} onMenu={() => openMenu()} /> });
const connect = createRoute({ getParentRoute: () => root, path: "/connect", component: McpConnect });
const router = createRouter({ routeTree: root.addChildren([home, thread, connect]), basepath: "/chat" });
declare module "@tanstack/react-router" { interface Register { router: typeof router } }

const queries = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } });
createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <I18nRoot><QueryClientProvider client={queries}><RouterProvider router={router} /></QueryClientProvider></I18nRoot>
  </StrictMode>,
);

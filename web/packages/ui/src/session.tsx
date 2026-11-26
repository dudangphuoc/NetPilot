import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { setLanguage, t, type Lang } from "./i18n";
import { useQuery } from "@tanstack/react-query";
import { api, errorReason, type GetMeResponse, type Membership } from "@copilot/client";

type Session = { me: GetMeResponse; workspace: Membership | undefined; setWorkspace: (id: string) => void };
const SessionContext = createContext<Session | null>(null);

function stored(): string {
  try { return localStorage.getItem("copilot.workspace") ?? ""; } catch { return ""; }
}

/** Who is signed in and which workspace the app works on (remembered per browser, shared by Chatbox and DevTools). */
export function SessionProvider({ children, signedOut }: { children: ReactNode; signedOut: ReactNode }) {
  const me = useQuery({ queryKey: ["me"], queryFn: () => api.identity.getMe({}), retry: false });
  const [chosen, setChosen] = useState(stored);
  const lang = me.data?.language;
  useEffect(() => { if (lang === "vi" || lang === "en") setLanguage(lang as Lang); }, [lang]);
  if (me.isLoading) return <div className="p-6 text-fg-muted">{t("Đang tải…")}</div>;
  if (me.error) return errorReason(me.error) === "IAM_UNAUTHENTICATED" ? <>{signedOut}</> : <div className="p-6 text-danger">{String(me.error)}</div>;
  const workspaces = me.data!.workspaces;
  const workspace = workspaces.find((w) => w.workspaceId === chosen) ?? workspaces[0];
  const setWorkspace = (id: string) => {
    setChosen(id);
    try { localStorage.setItem("copilot.workspace", id); } catch { /* private mode */ }
  };
  return <SessionContext.Provider value={{ me: me.data!, workspace, setWorkspace }}>{children}</SessionContext.Provider>;
}

export function useSession(): Session {
  const s = useContext(SessionContext);
  if (!s) throw new Error("useSession outside SessionProvider");
  return s;
}

/** Current workspace id (empty when the user has none). */
export function useWorkspaceId(): string {
  return useSession().workspace?.workspaceId ?? "";
}

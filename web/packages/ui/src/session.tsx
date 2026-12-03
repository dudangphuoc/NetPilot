import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { languages, setLanguage, t, useLanguage, type Lang } from "./i18n";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { create } from "@bufbuild/protobuf";
import { api, errorReason, MembershipSchema, type GetMeResponse, type Membership } from "@copilot/client";

let appliedFor: string | null = null;

type Session = { me: GetMeResponse; workspace: Membership | undefined; setWorkspace: (id: string) => void };
const SessionContext = createContext<Session | null>(null);

function stored(): string {
  try { return localStorage.getItem("copilot.workspace") ?? ""; } catch { return ""; }
}

export function SessionProvider({ children, signedOut, preferHost }: { children: ReactNode; signedOut: ReactNode; preferHost?: boolean }) {
  const me = useQuery({ queryKey: ["me"], queryFn: () => api.identity.getMe({}), retry: false });
  const [chosen, setChosen] = useState(stored);
  const lang = me.data?.language;
  const userId = me.data?.userId;
  useEffect(() => {
    if (!userId || appliedFor === userId) return;
    appliedFor = userId;
    if (lang === "vi" || lang === "en") setLanguage(lang as Lang);
  }, [lang, userId]);
  if (me.isLoading) return <div className="p-6 text-fg-muted">{t("Đang tải…")}</div>;
  if (me.error) return errorReason(me.error) === "IAM_UNAUTHENTICATED" ? <>{signedOut}</> : <div className="p-6 text-danger">{String(me.error)}</div>;
  const workspaces = me.data!.workspaces;
  const byHost = preferHost ? workspaces.find((w) => w.slug === me.data!.hostWorkspace) : undefined;
  const workspace = byHost ?? workspaces.find((w) => w.workspaceId === chosen) ?? workspaces[0];
  const setWorkspace = (id: string) => {
    setChosen(id);
    try { localStorage.setItem("copilot.workspace", id); } catch { }
  };
  return <SessionContext.Provider value={{ me: me.data!, workspace, setWorkspace }}>{children}</SessionContext.Provider>;
}

export function useSession(): Session {
  const s = useContext(SessionContext);
  if (!s) throw new Error("useSession outside SessionProvider");
  return s;
}

export function WorkspaceScope({ workspaceId, name, role, permissions, children }: { workspaceId: string; name: string; role: string; permissions: string[]; children: ReactNode }) {
  const outer = useSession();
  const workspace = create(MembershipSchema, { workspaceId, slug: "", name, role, permissions });
  return <SessionContext.Provider value={{ ...outer, workspace }}>{children}</SessionContext.Provider>;
}

export function useCan(): (permission: string) => boolean {
  const { me, workspace } = useSession();
  return (p) => me.isInstanceAdmin || (workspace?.permissions ?? []).some((x) => x === p || x === "*");
}

export function useWorkspaceId(): string {
  return useSession().workspace?.workspaceId ?? "";
}

export function LanguageSwitch() {
  const lang = useLanguage();
  const session = useContext(SessionContext);
  const queries = useQueryClient();
  const pick = (code: Lang) => {
    setLanguage(code);
    const me = session?.me;
    if (!me || me.language === code) return;
    void api.identity.updateProfile({ name: me.name, language: code, timezone: me.timezone || "Asia/Ho_Chi_Minh", jobTitle: me.jobTitle, instructions: me.instructions,
      avatarFileId: me.avatarUrl ? me.avatarUrl.replace("/files/", "") : "" }).then(() => queries.invalidateQueries({ queryKey: ["me"] })).catch(() => undefined);
  };
  return (
    <span className="inline-flex gap-0.5 rounded-md border border-line p-0.5 text-[11px] font-medium" role="group" aria-label="Language">
      {languages.map((l) => (
        <button key={l.code} onClick={() => pick(l.code)} aria-pressed={lang === l.code}
          className={lang === l.code ? "rounded-[4px] bg-surface-2 px-1.5 py-0.5 text-fg" : "rounded-[4px] px-1.5 py-0.5 text-fg-subtle transition-colors hover:text-fg"}>{l.code.toUpperCase()}</button>
      ))}
    </span>
  );
}

import { useEffect, useRef, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage, errorReason } from "@copilot/client";
import { ErrorBox, LanguageSwitch, Login, LogoMark, Skeleton, t } from "@copilot/ui";
import { roleLabel } from "../ProjectList";

type Mode = "choose" | "login" | "register";

export function InvitePage({ token }: { token: string }) {
  const navigate = useNavigate();
  const me = useQuery({ queryKey: ["me"], queryFn: () => api.identity.getMe({}), retry: false });
  const preview = useQuery({ queryKey: ["project-invite", token], queryFn: () => api.auth.getProjectInvite({ token }), retry: false, staleTime: Infinity });
  const [mode, setMode] = useState<Mode>("choose");
  const [redeemed, setRedeemed] = useState(false);
  const signedIn = !!me.data;
  const accept = useMutation({
    mutationFn: () => api.tasksAccess.acceptProjectInvite({ token }),
    onSuccess: (r) => void navigate({ to: "/p/$projectId", params: { projectId: r.projectId } }),
  });
  const started = useRef(false);
  useEffect(() => {
    if (!signedIn || !preview.data || started.current) return;
    started.current = true;
    if (redeemed) {
      void api.tasks.listTaskProjects({ workspaceId: "" }).then((r) => {
        const found = r.projects.find((p) => p.key === preview.data.projectKey);
        void navigate(found ? { to: "/p/$projectId", params: { projectId: found.id } } : { to: "/" });
      });
      return;
    }
    accept.mutate();
  }, [signedIn, preview.data, redeemed, accept, navigate]);
  const p = preview.data;
  if (mode !== "choose" && !signedIn && p) {
    return (
      <Login title={p.projectName} allowSignup projectInviteToken={token} startRegister={mode === "register"}
        prefill={{ name: p.name, email: p.email }} onRegistered={() => setRedeemed(true)} />
    );
  }
  const loading = me.isLoading || preview.isLoading || (signedIn && !!p && !accept.error);
  const previewError = preview.error ? (errorReason(preview.error) === "TASKS_INVITE_EXPIRED" ? errorMessage(preview.error) : t("Lời mời không tồn tại, đã dùng hoặc đã bị thu hồi.")) : null;
  return (
    <div className="flex h-full items-center justify-center p-4">
      <div className="card flex w-full max-w-sm flex-col gap-3">
        <div className="flex items-center justify-between"><LogoMark size={26} /><LanguageSwitch /></div>
        <h1 className="text-lg font-semibold">{p ? p.projectName : t("Lời mời vào project")}</h1>
        <ErrorBox error={previewError ?? (accept.error ? errorMessage(accept.error) : null)} />
        {p && <p className="text-sm text-fg-muted">{t("{name} được mời với vai trò {role}.", { name: p.name, role: roleLabel(p.role) })}</p>}
        {loading ? <Skeleton rows={2} /> : !signedIn && p ? (
          <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
            <button className="btn-ghost" onClick={() => setMode("login")}>{t("Đăng nhập")}</button>
            <button className="btn-primary" onClick={() => setMode("register")}>{t("Đăng ký")}</button>
          </div>
        ) : signedIn && <button className="btn-ghost" onClick={() => void navigate({ to: "/" })}>{t("Về tổng quan")}</button>}
      </div>
    </div>
  );
}

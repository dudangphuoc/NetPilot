import { useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, Field, PageHeader, Skeleton, t } from "@copilot/ui";
import { roleLabel } from "../ProjectList";

export function JoinPage({ code }: { code: string }) {
  const target = useQuery({ queryKey: ["join-target", code], queryFn: () => api.tasksAccess.getJoinTarget({ joinCode: code }), retry: false });
  const [role, setRole] = useState("write");
  const [message, setMessage] = useState("");
  const send = useMutation({ mutationFn: () => api.tasksAccess.requestProjectJoin({ joinCode: code, role, message: message.trim() }) });
  const p = target.data;
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="flex flex-col gap-4">
        <PageHeader title={t("Xin tham gia project")} />
        <ErrorBox error={target.error ? t("Mã tham gia không đúng hoặc đã bị tắt.") : null} />
        {target.isLoading ? <Skeleton rows={2} /> : p && (
          <Card title={<><span className="mono mr-2 text-xs text-fg-subtle">{p.projectKey}</span>{p.projectName}</>}>
            {send.isSuccess ? (
              <div className="flex flex-wrap items-center gap-2 text-sm">
                <span className="flex-1 text-success">{t("Đã gửi yêu cầu. Chủ project sẽ duyệt.")}</span>
                <Link to="/me/$section" params={{ section: "invites" }} className="btn-ghost">{t("Xem yêu cầu của tôi")}</Link>
              </div>
            ) : (
              <form className="flex flex-col gap-3 text-sm" onSubmit={(e) => { e.preventDefault(); send.mutate(); }}>
                <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
                  <Field label={t("Vai trò")}>
                    <select className="input" value={role} onChange={(e) => setRole(e.target.value)}>
                      {(["write", "read"] as const).map((r) => <option key={r} value={r}>{roleLabel(r)}</option>)}
                    </select>
                  </Field>
                  <Field label={t("Lời nhắn")}><input className="input" value={message} onChange={(e) => setMessage(e.target.value)} maxLength={500} /></Field>
                </div>
                <ErrorBox error={send.error ? errorMessage(send.error) : null} />
                <div className="flex justify-end"><button className="btn-primary" disabled={send.isPending}>{t("Gửi yêu cầu")}</button></div>
              </form>
            )}
          </Card>
        )}
      </div>
    </div>
  );
}

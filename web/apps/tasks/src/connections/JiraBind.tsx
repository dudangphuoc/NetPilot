import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, Field, Skeleton, t } from "@copilot/ui";
import { isProjectAdmin } from "../features";
import { JiraScopeField, type JiraSyncScope } from "./JiraScope";

export function JiraPullKeys({ globalConnectionId, projectId, initial = "" }: { globalConnectionId?: string; projectId?: string; initial?: string }) {
  const queries = useQueryClient();
  const [keys, setKeys] = useState(initial);
  const pull = useMutation({
    mutationFn: () => api.tasksJira.pullJiraIssues({ globalConnectionId: globalConnectionId ?? "", projectId: projectId ?? "", keys: keys.trim() }),
    onSuccess: () => void queries.invalidateQueries(),
  });
  const r = pull.data;
  return (
    <form className="flex flex-col gap-1 text-sm" onSubmit={(e) => { e.preventDefault(); pull.mutate(); }}>
      <div className="flex flex-wrap items-end gap-2">
        <Field label={t("Kéo issue theo key")}><input className="input mono" value={keys} onChange={(e) => setKeys(e.target.value)} placeholder="PS-1842, PS-1843" /></Field>
        <button className="btn-ghost" disabled={!keys.trim() || pull.isPending}>{pull.isPending ? t("Đang kéo…") : t("Kéo")}</button>
      </div>
      <ErrorBox error={pull.error ? errorMessage(pull.error) : r && r.error ? r.error : null} />
      {r && <div className="text-xs text-success" role="status">{t("Đã kéo {n} key: tạo {c}, sửa {u}, không đổi {k}, lỗi {f}, không thấy {m}", { n: r.requested, c: r.created, u: r.updated, k: r.unchanged, f: r.failed, m: r.missing })}</div>}
      {r && r.items.length > 0 && (
        <ul className="flex flex-col gap-0.5 text-xs">
          {r.items.map((i, n) => (
            <li key={`${i.key}-${n}`} className={i.outcome === "error" ? "text-danger" : "text-fg-muted"}>
              <span className="mono">{i.key}</span> · {outcomeLabel(i.outcome)}{i.reason ? ` · ${i.reason}` : ""}
            </li>
          ))}
        </ul>
      )}
    </form>
  );
}

function outcomeLabel(outcome: string) {
  if (outcome === "created") return t("đã tạo");
  if (outcome === "updated") return t("đã cập nhật");
  if (outcome === "unchanged") return t("không đổi");
  return t("lỗi");
}

export function JiraProjectBinder({ globalConnectionId, onDone }: { globalConnectionId: string; onDone: () => void }) {
  const queries = useQueryClient();
  const jira = useQuery({ queryKey: ["global-jira-projects", globalConnectionId], queryFn: () => api.tasksJira.listGlobalJiraProjects({ id: globalConnectionId }) });
  const mine = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const owned = (mine.data?.projects ?? []).filter((p) => isProjectAdmin(p.myRole) && !p.closedAt);
  const [f, setF] = useState({ jiraKey: "", target: "new", key: "", name: "" });
  const [scope, setScope] = useState<JiraSyncScope>("selected");
  const picked = jira.data?.projects.find((p) => p.key === f.jiraKey);
  const bind = useMutation({
    mutationFn: async () => {
      const projectId = f.target !== "new" ? f.target : (await api.tasks.createTaskProject({
        key: (f.key.trim() || f.jiraKey).toUpperCase(), name: f.name.trim() || picked?.name || f.jiraKey, shortDescription: "", template: "blank_board",
      })).project?.id ?? "";
      await api.tasksJira.setProjectJira({
        projectId, globalConnectionId, jiraProjectKey: f.jiraKey, jql: "", issueType: "Task", storyPointField: "", cron: "", timezone: "Asia/Ho_Chi_Minh", enabled: true,
        syncScope: scope,
      });
    },
    onSuccess: () => { void queries.invalidateQueries(); onDone(); },
  });
  if (jira.isLoading || mine.isLoading) return <Skeleton rows={2} />;
  return (
    <form className="flex flex-col gap-2 rounded border border-line p-3 text-sm" onSubmit={(e) => { e.preventDefault(); bind.mutate(); }}>
      <ErrorBox error={jira.error ? errorMessage(jira.error) : mine.error ? errorMessage(mine.error) : bind.error ? errorMessage(bind.error) : null} />
      <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Field label={t("Jira project")}>
          <select className="input" value={f.jiraKey} onChange={(e) => setF({ ...f, jiraKey: e.target.value })}>
            <option value="">{t("Chọn…")}</option>
            {(jira.data?.projects ?? []).map((p) => <option key={p.key} value={p.key}>{p.key} · {p.name}</option>)}
          </select>
        </Field>
        <Field label={t("Project Copilot")}>
          <select className="input" value={f.target} onChange={(e) => setF({ ...f, target: e.target.value })}>
            <option value="new">{t("Tạo project mới")}</option>
            {owned.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
          </select>
        </Field>
        {f.target === "new" && <>
          <Field label={t("Key project mới")}><input className="input mono" value={f.key} onChange={(e) => setF({ ...f, key: e.target.value })} placeholder={f.jiraKey} /></Field>
          <Field label={t("Tên project mới")}><input className="input" value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} placeholder={picked?.name ?? ""} /></Field>
        </>}
      </div>
      <JiraScopeField value={scope} onChange={setScope} source={{ globalConnectionId, jiraProjectKey: f.jiraKey }} />
      <div className="flex justify-end gap-2">
        <button type="button" className="btn-ghost" onClick={onDone}>{t("Huỷ")}</button>
        <button className="btn-primary" disabled={!f.jiraKey || bind.isPending}>{f.target === "new" ? t("Tạo và gắn") : t("Gắn")}</button>
      </div>
    </form>
  );
}

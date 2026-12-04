import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, RefreshCw } from "lucide-react";
import { api, errorMessage, type JiraSyncRun, type PullJiraStatusResponse } from "@copilot/client";
import { Empty, ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { useProjects } from "./taskData";
import { useProject } from "./ProjectScope";
import { JiraPullKeys } from "./connections/JiraBind";

export function JiraButtons() {
  const [sheet, setSheet] = useState<"import" | "pull" | null>(null);
  return <>
    <button className="btn-ghost text-xs" onClick={() => setSheet("import")}><Download size={14} />{t("Nhập từ Jira")}</button>
    <button className="btn-ghost text-xs" onClick={() => setSheet("pull")}><RefreshCw size={14} />{t("Kéo trạng thái Jira")}</button>
    {sheet === "import" && <ImportSheet onClose={() => setSheet(null)} />}
    {sheet === "pull" && <PullSheet onClose={() => setSheet(null)} />}
  </>;
}

function useRefreshTasks() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return () => {
    for (const key of ["task-items", "task-item", "task-jira-link", "task-projects", "jira-conflicts"]) void queries.invalidateQueries({ queryKey: [key, ws] });
  };
}

function ImportSheet({ onClose }: { onClose: () => void }) {
  const project = useProject();
  const refresh = useRefreshTasks();
  const jira = useQuery({ queryKey: ["project-jira", project.id], queryFn: async () => (await api.tasksJira.getProjectJira({ projectId: project.id })).jira });
  const [jql, setJql] = useState("");
  const bound = !!jira.data?.connectionId;
  const run = useMutation({ mutationFn: () => api.tasksJira.importProjectJira({ projectId: project.id, jql: jql.trim() }), onSuccess: refresh });
  const footer = (
    <>
      <button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button>
      <button className="btn-primary" disabled={!bound || run.isPending} onClick={() => run.mutate()}>{run.isPending ? t("Đang nhập…") : t("Nhập ngay")}</button>
    </>
  );
  return (
    <Sheet title={t("Nhập từ Jira")} onClose={onClose} footer={footer} help={t("Issue mới thành task, trạng thái board lấy theo nhóm trạng thái Jira lúc nhập; issue đã có chỉ cập nhật trường đồng bộ. Không đổi mốc đồng bộ định kỳ.")}>
      <ErrorBox error={jira.error ? errorMessage(jira.error) : run.error ? errorMessage(run.error) : null} />
      <div className="space-y-3">
        {jira.data && !bound && <BindInline />}
        {bound && jira.data && <>
          <div className="text-sm">{t("Kết nối")}: <span className="font-medium">{jira.data.globalName}</span> · <span className="mono">{jira.data.jiraProjectKey || "—"}</span></div>
          <Field label={t("JQL (để trống = JQL của kết nối)")}>
            <textarea className="input mono min-h-20" value={jql} placeholder={jira.data.jql} onChange={(e) => setJql(e.target.value)} maxLength={2000} />
          </Field>
          {run.data?.run && <RunResult run={run.data.run} />}
          <JiraPullKeys projectId={project.id} />
        </>}
      </div>
    </Sheet>
  );
}

function BindInline() {
  const project = useProject();
  const queries = useQueryClient();
  const globals = useQuery({ queryKey: ["global-jira"], queryFn: () => api.tasksJira.listGlobalJiraConnections({}) });
  const list = globals.data?.connections ?? [];
  const [picked, setPicked] = useState("");
  const [key, setKey] = useState("");
  const globalConnectionId = picked || list[0]?.id || "";
  const bind = useMutation({
    mutationFn: () => api.tasksJira.setProjectJira({
      projectId: project.id, globalConnectionId, jiraProjectKey: key.trim(), jql: "", issueType: "Task", storyPointField: "", cron: "", timezone: "Asia/Ho_Chi_Minh", enabled: true,
    }),
    onSuccess: () => void queries.invalidateQueries({ queryKey: ["project-jira", project.id] }),
  });
  if (!globals.isLoading && list.length === 0) return <Empty>{t("Chưa có kết nối Jira chung. Nhờ quản trị tích hợp thêm ở Cài đặt chung › Kết nối.")}</Empty>;
  return (
    <form className="space-y-2 rounded-md border border-line p-3" onSubmit={(e) => { e.preventDefault(); bind.mutate(); }}>
      <ErrorBox error={globals.error ? errorMessage(globals.error) : bind.error ? errorMessage(bind.error) : null} />
      <Field label={t("Kết nối")}>
        <select className="input" value={globalConnectionId} onChange={(e) => setPicked(e.target.value)}>
          {list.map((c) => <option key={c.id} value={c.id}>{c.name} · {c.baseUrl}</option>)}
        </select>
      </Field>
      <Field label={t("Jira project key")}><input className="input mono" value={key} onChange={(e) => setKey(e.target.value)} placeholder="PS" /></Field>
      <div className="flex justify-end"><button className="btn-primary" disabled={!globalConnectionId || !key.trim() || bind.isPending}>{t("Gắn project")}</button></div>
    </form>
  );
}

function RunResult({ run }: { run: JiraSyncRun }) {
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div>{t("Kết quả: {status}", { status: run.status })}</div>
      <div className="text-xs tabular-nums text-fg-muted">{t("Tạo {c} · cập nhật {u} · không đổi {n} · lỗi {f}", { c: run.created, u: run.updated, n: run.unchanged, f: run.failed })}</div>
      {run.error && <div className="mt-1 break-words text-xs text-danger">{run.error}</div>}
    </div>
  );
}

function PullSheet({ onClose }: { onClose: () => void }) {
  const ws = useWorkspaceId();
  const refresh = useRefreshTasks();
  const projects = useProjects();
  const [projectId, setProjectId] = useState(useProject().id);
  const pull = useMutation({ mutationFn: () => api.tasksJira.pullJiraStatus({ workspaceId: ws, projectId }), onSuccess: refresh });
  const footer = (
    <>
      <button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button>
      <button className="btn-primary" disabled={pull.isPending} onClick={() => pull.mutate()}>{pull.isPending ? t("Đang kéo…") : t("Kéo ngay")}</button>
    </>
  );
  return (
    <Sheet title={t("Kéo trạng thái Jira")} onClose={onClose} footer={footer} help={t("Đọc lại issue từ Jira (tối đa 500 task mỗi lần, task lâu chưa đọc trước), cập nhật trạng thái Jira và các trường đồng bộ. Trạng thái board không đổi.")}>
      <ErrorBox error={pull.error ? errorMessage(pull.error) : null} />
      <div className="space-y-3">
        <Field label={t("Phạm vi")}>
          <select className="input" value={projectId} onChange={(e) => setProjectId(e.target.value)}>
            <option value="">{t("Mọi task đã nối Jira")}</option>
            {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
          </select>
        </Field>
        {pull.data && <PullResult result={pull.data} />}
      </div>
    </Sheet>
  );
}

function PullResult({ result }: { result: PullJiraStatusResponse }) {
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div>{t("Đã đọc {n} task", { n: result.requested })}</div>
      <div className="text-xs tabular-nums text-fg-muted">{t("Cập nhật {u} · không đổi {n} · lỗi {f} · Jira không trả về {m}", { u: result.updated, n: result.unchanged, f: result.failed, m: result.missing })}</div>
      {result.error && <div className="mt-1 break-words text-xs text-danger">{result.error}</div>}
    </div>
  );
}

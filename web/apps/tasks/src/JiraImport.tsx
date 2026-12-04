import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, RefreshCw } from "lucide-react";
import { ConnectError } from "@connectrpc/connect";
import { api, errorMessage, errorReason, type JiraSyncRun, type PullJiraStatusResponse } from "@copilot/client";
import { Empty, ErrorBox, Field, Sheet, t, useWorkspaceId } from "@copilot/ui";
import { useProjects } from "./taskData";
import { useProject } from "./ProjectScope";
import { JiraPullKeys } from "./connections/JiraBind";
import { JiraScopeField, type JiraSyncScope } from "./connections/JiraScope";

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
  const [issue, setIssue] = useState("");
  const bound = !!jira.data?.connectionId;
  const whole = jira.data?.syncScope === "all";
  const run = useMutation({ mutationFn: () => api.tasksJira.importProjectJira({ projectId: project.id, jql: jql.trim() }), onSuccess: refresh });
  const footer = (
    <>
      <button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button>
      {whole && <button className="btn-primary" disabled={!bound || run.isPending} onClick={() => run.mutate()}>{run.isPending ? t("Đang nhập…") : t("Nhập ngay toàn bộ theo JQL")}</button>}
    </>
  );
  return (
    <Sheet title={t("Nhập từ Jira")} onClose={onClose} footer={footer} help={t("Issue mới thành task, trạng thái board lấy theo nhóm trạng thái Jira lúc nhập; issue đã có chỉ cập nhật trường đồng bộ. Không đổi mốc đồng bộ định kỳ.")}>
      <ErrorBox error={jira.error ? errorMessage(jira.error) : run.error ? errorMessage(run.error) : null} />
      <div className="space-y-3">
        {jira.data && !bound && <BindInline onBound={setIssue} />}
        {bound && jira.data && <>
          <div className="text-sm">{t("Kết nối")}: <span className="font-medium">{jira.data.globalName}</span> · <span className="mono">{jira.data.jiraProjectKey || "—"}</span></div>
          {whole ? <Field label={t("JQL (để trống = JQL của kết nối)")}>
            <textarea className="input mono min-h-20" value={jql} placeholder={jira.data.jql} onChange={(e) => setJql(e.target.value)} maxLength={2000} />
          </Field> : <div className="text-sm" role="status">{t("Project chỉ đồng bộ issue đã kéo theo key.")}</div>}
          {run.data?.run && <RunResult run={run.data.run} />}
          <JiraPullKeys key={issue} projectId={project.id} initial={issue} />
        </>}
      </div>
    </Sheet>
  );
}

const issueKey = /^([A-Z][A-Z0-9_]{0,19})-[0-9]{1,10}$/;

export function jiraProjectKeyOf(text: string): { key: string; issue: string } {
  const raw = text.split("·")[0].trim().toUpperCase();
  const m = issueKey.exec(raw);
  return m ? { key: m[1], issue: raw } : { key: raw, issue: "" };
}

function bindError(e: unknown): string {
  if (errorReason(e) !== "VALIDATION_FAILED") return errorMessage(e);
  if (e instanceof ConnectError && e.metadata.get("x-error-field-jira_project_key")) return t("Jira project key không hợp lệ. Chọn một project trong danh sách (ví dụ QOR), không nhập key của issue.");
  return t("Thông tin gắn Jira chưa hợp lệ. Chọn kết nối và Jira project trong danh sách rồi thử lại.");
}

function BindInline({ onBound }: { onBound: (issue: string) => void }) {
  const project = useProject();
  const queries = useQueryClient();
  const globals = useQuery({ queryKey: ["global-jira"], queryFn: () => api.tasksJira.listGlobalJiraConnections({}) });
  const list = globals.data?.connections ?? [];
  const [picked, setPicked] = useState("");
  const [text, setText] = useState("");
  const [scope, setScope] = useState<JiraSyncScope>("selected");
  const globalConnectionId = picked || list[0]?.id || "";
  const options = useQuery({
    queryKey: ["global-jira-projects", globalConnectionId, project.id],
    queryFn: () => api.tasksJira.listGlobalJiraProjects({ id: globalConnectionId, projectId: project.id }),
    enabled: !!globalConnectionId,
  });
  const { key, issue } = jiraProjectKeyOf(text);
  const bind = useMutation({
    mutationFn: () => api.tasksJira.setProjectJira({
      projectId: project.id, globalConnectionId, jiraProjectKey: key, jql: "", issueType: "Task", storyPointField: "", cron: "", timezone: "Asia/Ho_Chi_Minh", enabled: true,
      syncScope: scope,
    }),
    onSuccess: () => { onBound(issue); void queries.invalidateQueries({ queryKey: ["project-jira", project.id] }); },
  });
  if (!globals.isLoading && list.length === 0) return <Empty>{t("Chưa có kết nối Jira chung. Nhờ quản trị tích hợp thêm ở Cài đặt chung › Kết nối.")}</Empty>;
  return (
    <form className="space-y-2 rounded-md border border-line p-3" onSubmit={(e) => { e.preventDefault(); bind.mutate(); }}>
      <ErrorBox error={globals.error ? errorMessage(globals.error) : bind.error ? bindError(bind.error) : null} />
      <Field label={t("Kết nối")}>
        <select className="input" value={globalConnectionId} onChange={(e) => setPicked(e.target.value)}>
          {list.map((c) => <option key={c.id} value={c.id}>{c.name} · {c.baseUrl}</option>)}
        </select>
      </Field>
      <Field label={t("Jira project")}>
        <input className="input mono" list="jira-project-options" value={text} onChange={(e) => setText(e.target.value)} placeholder={options.isLoading ? t("Đang tải danh sách project Jira…") : t("Gõ để tìm, ví dụ QOR")} />
        <datalist id="jira-project-options">
          {(options.data?.projects ?? []).map((o) => <option key={o.key} value={`${o.key} · ${o.name}`} />)}
        </datalist>
      </Field>
      <ErrorBox error={options.error ? t("Không tải được danh sách project Jira: {e}", { e: errorMessage(options.error) }) : null} />
      <JiraScopeField value={scope} onChange={setScope} source={{ globalConnectionId, projectId: project.id, jiraProjectKey: key }} />
      {issue && <div className="text-xs text-success" role="status">{t("Đây là key của issue, sẽ gắn Jira project {k}", { k: key })}</div>}
      <div className="flex justify-end"><button className="btn-primary" disabled={!globalConnectionId || !key || bind.isPending}>{t("Gắn project")}</button></div>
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

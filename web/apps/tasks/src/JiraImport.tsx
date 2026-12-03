import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, RefreshCw } from "lucide-react";
import { api, errorMessage, type JiraSyncRun, type PullJiraStatusResponse } from "@copilot/client";
import { ErrorBox, Field, Sheet, t, useCan, useWorkspaceId } from "@copilot/ui";
import { usePolicies } from "./features";
import { useProjects } from "./taskData";

export function JiraToolbar() {
  const can = useCan();
  const { on } = usePolicies();
  const [sheet, setSheet] = useState<"import" | "pull" | null>(null);
  if (!can("tasks.admin") || !on("tasks-jira")) return null;
  return (
    <div className="flex flex-wrap gap-2 border-b border-line px-3 py-2">
      <button className="btn-ghost text-xs" onClick={() => setSheet("import")}><Download size={14} />{t("Nhập từ Jira")}</button>
      <button className="btn-ghost text-xs" onClick={() => setSheet("pull")}><RefreshCw size={14} />{t("Kéo trạng thái Jira")}</button>
      {sheet === "import" && <ImportSheet onClose={() => setSheet(null)} />}
      {sheet === "pull" && <PullSheet onClose={() => setSheet(null)} />}
    </div>
  );
}

function useRefreshTasks() {
  const ws = useWorkspaceId();
  const queries = useQueryClient();
  return () => {
    for (const key of ["task-items", "task-item", "task-jira-link", "task-projects", "jira-conflicts"]) void queries.invalidateQueries({ queryKey: [key, ws] });
  };
}

function ImportSheet({ onClose }: { onClose: () => void }) {
  const ws = useWorkspaceId();
  const refresh = useRefreshTasks();
  const connections = useQuery({ queryKey: ["jira-connections", ws], queryFn: () => api.tasksJira.listJiraConnections({ workspaceId: ws }), enabled: !!ws });
  const list = connections.data?.connections ?? [];
  const [picked, setPicked] = useState("");
  const [jql, setJql] = useState("");
  const connectionId = picked || list[0]?.id || "";
  const current = list.find((c) => c.id === connectionId);
  const run = useMutation({ mutationFn: () => api.tasksJira.importJiraIssues({ workspaceId: ws, connectionId, jql: jql.trim() }), onSuccess: refresh });
  const footer = (
    <>
      <button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button>
      <button className="btn-primary" disabled={!connectionId || run.isPending} onClick={() => run.mutate()}>{run.isPending ? t("Đang nhập…") : t("Nhập ngay")}</button>
    </>
  );
  return (
    <Sheet title={t("Nhập từ Jira")} onClose={onClose} footer={footer}>
      <ErrorBox error={connections.error ? errorMessage(connections.error) : run.error ? errorMessage(run.error) : null} />
      {list.length === 0 && !connections.isLoading && <p className="text-sm text-fg-muted">{t("Chưa có kết nối Jira. Quản trị viên thêm ở Admin Dashboard → Task.")}</p>}
      <div className="space-y-3">
        <Field label={t("Kết nối")}>
          <select className="input" value={connectionId} onChange={(e) => setPicked(e.target.value)}>
            {list.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </Field>
        <Field label={t("JQL (để trống = JQL của kết nối)")}>
          <textarea className="input mono min-h-20" value={jql} placeholder={current?.jql ?? ""} onChange={(e) => setJql(e.target.value)} maxLength={2000} />
        </Field>
        <p className="text-xs text-fg-muted">{t("Issue mới thành task, trạng thái board lấy theo nhóm trạng thái Jira lúc nhập; issue đã có chỉ cập nhật trường đồng bộ. Không đổi mốc đồng bộ định kỳ.")}</p>
        {run.data?.run && <RunResult run={run.data.run} />}
      </div>
    </Sheet>
  );
}

function RunResult({ run }: { run: JiraSyncRun }) {
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div>{t("Kết quả: {status}", { status: run.status })}</div>
      <div className="text-xs text-fg-muted">{t("Tạo {c} · cập nhật {u} · không đổi {n} · lỗi {f}", { c: run.created, u: run.updated, n: run.unchanged, f: run.failed })}</div>
      {run.error && <div className="mt-1 break-words text-xs text-danger">{run.error}</div>}
    </div>
  );
}

function PullSheet({ onClose }: { onClose: () => void }) {
  const ws = useWorkspaceId();
  const refresh = useRefreshTasks();
  const projects = useProjects();
  const [projectId, setProjectId] = useState("");
  const pull = useMutation({ mutationFn: () => api.tasksJira.pullJiraStatus({ workspaceId: ws, projectId }), onSuccess: refresh });
  const footer = (
    <>
      <button className="btn-ghost" onClick={onClose}>{t("Đóng")}</button>
      <button className="btn-primary" disabled={pull.isPending} onClick={() => pull.mutate()}>{pull.isPending ? t("Đang kéo…") : t("Kéo ngay")}</button>
    </>
  );
  return (
    <Sheet title={t("Kéo trạng thái Jira")} onClose={onClose} footer={footer}>
      <ErrorBox error={pull.error ? errorMessage(pull.error) : null} />
      <div className="space-y-3">
        <Field label={t("Phạm vi")}>
          <select className="input" value={projectId} onChange={(e) => setProjectId(e.target.value)}>
            <option value="">{t("Mọi task đã nối Jira")}</option>
            {projects.map((p) => <option key={p.id} value={p.id}>{p.key} · {p.name}</option>)}
          </select>
        </Field>
        <p className="text-xs text-fg-muted">{t("Đọc lại issue từ Jira (tối đa 500 task mỗi lần, task lâu chưa đọc trước), cập nhật trạng thái Jira và các trường đồng bộ. Trạng thái board không đổi.")}</p>
        {pull.data && <PullResult result={pull.data} />}
      </div>
    </Sheet>
  );
}

function PullResult({ result }: { result: PullJiraStatusResponse }) {
  return (
    <div className="rounded-md border border-line p-3 text-sm">
      <div>{t("Đã đọc {n} task", { n: result.requested })}</div>
      <div className="text-xs text-fg-muted">{t("Cập nhật {u} · không đổi {n} · lỗi {f} · Jira không trả về {m}", { u: result.updated, n: result.unchanged, f: result.failed, m: result.missing })}</div>
      {result.error && <div className="mt-1 break-words text-xs text-danger">{result.error}</div>}
    </div>
  );
}

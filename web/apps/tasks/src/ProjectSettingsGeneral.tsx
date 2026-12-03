import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { Card, ConfirmDialog, ErrorBox, Field, InfoTip, Skeleton, t } from "@copilot/ui";
import { RichTextEditor } from "./editor/RichTextEditor";
import { useProject } from "./ProjectScope";
import { splitRepo } from "./settingsRepo";
import { DuplicateProjectDialog } from "./DuplicateProjectDialog";
import { SaveTemplateDialog } from "./SaveTemplateDialog";

function useRefreshProject() {
  const queries = useQueryClient();
  return (p?: TaskProject) => {
    if (p) queries.setQueryData(["task-project", p.id], p);
    void queries.invalidateQueries({ queryKey: ["task-projects"] });
  };
}

export function ProjectSettingsGeneral() {
  const project = useProject();
  return <>
    <ProjectDetails key={project.updatedAt?.seconds.toString()} project={project} />
    <ProjectPublish projectId={project.id} />
    <ProjectReuse project={project} />
    <ProjectDanger project={project} />
  </>;
}

function ProjectDetails({ project }: { project: TaskProject }) {
  const refresh = useRefreshProject();
  const [name, setName] = useState(project.name);
  const [description, setDescription] = useState(project.shortDescription);
  const [readme, setReadme] = useState(project.readme);
  const [repo, setRepo] = useState(project.defaultRepoOwner ? `${project.defaultRepoOwner}/${project.defaultRepoName}` : "");
  const parsed = splitRepo(repo);
  const repoOk = !repo.trim() || !!parsed;
  const save = useMutation({
    mutationFn: () => api.tasks.updateTaskProject({
      projectId: project.id, name: name.trim(), shortDescription: description.trim(), readme,
      ...(parsed ? { defaultRepoOwner: parsed.owner, defaultRepoName: parsed.name } : { clearDefaultRepo: true }),
    }),
    onSuccess: (r) => refresh(r.project),
  });
  return (
    <Card title={t("Chung")}>
      <form className="space-y-3 text-sm" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
        <ErrorBox error={save.error ? errorMessage(save.error) : null} />
        <div className="form-grid">
          <Field label={t("Tên project")}><input className="input" value={name} onChange={(e) => setName(e.target.value)} maxLength={200} /></Field>
          <Field label={t("Repo mặc định (owner/repo)")}>
            <input className="input mono" value={repo} placeholder="owner/repo" onChange={(e) => setRepo(e.target.value)} />
          </Field>
        </div>
        <Field label={t("Mô tả ngắn")}><input className="input" value={description} onChange={(e) => setDescription(e.target.value)} maxLength={300} /></Field>
        <Field label={t("README")}><RichTextEditor value={readme} onChange={setReadme} tall placeholder={t("Mục tiêu, cách làm việc, liên kết quan trọng của project…")} /></Field>
        {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu.")}</div>}
        <div className="flex justify-end"><button className="btn-primary" disabled={!name.trim() || !repoOk || save.isPending}>{t("Lưu")}</button></div>
      </form>
    </Card>
  );
}

function ProjectReuse({ project }: { project: TaskProject }) {
  const [open, setOpen] = useState<"duplicate" | "template" | null>(null);
  return (
    <Card title={t("Tái sử dụng")}>
      <div className="flex flex-wrap items-center gap-2 text-sm">
        <button className="btn-ghost" onClick={() => setOpen("duplicate")}>{t("Nhân bản")}</button>
        <button className="btn-ghost" onClick={() => setOpen("template")}>{t("Lưu thành mẫu")}</button>
      </div>
      {open === "duplicate" && <DuplicateProjectDialog project={project} onClose={() => setOpen(null)} />}
      {open === "template" && <SaveTemplateDialog project={project} onClose={() => setOpen(null)} />}
    </Card>
  );
}

function ProjectDanger({ project }: { project: TaskProject }) {
  const refresh = useRefreshProject();
  const navigate = useNavigate();
  const queries = useQueryClient();
  const [confirm, setConfirm] = useState(false);
  const closed = !!project.closedAt;
  const close = useMutation({
    mutationFn: () => api.tasks.closeTaskProject({ projectId: project.id, closed: !closed }),
    onSuccess: (r) => refresh(r.project),
  });
  const remove = useMutation({
    mutationFn: () => api.tasks.deleteTaskProject({ projectId: project.id }),
    onSuccess: () => { queries.removeQueries({ queryKey: ["task-project", project.id] }); refresh(); void navigate({ to: "/" }); },
  });
  return (
    <Card title={t("Vùng nguy hiểm")}>
      <div className="space-y-3 text-sm">
        <ErrorBox error={close.error ? errorMessage(close.error) : remove.error ? errorMessage(remove.error) : null} />
        <div className="flex flex-wrap items-center gap-2">
          <button className="btn-ghost" disabled={close.isPending} onClick={() => close.mutate()}>{closed ? t("Mở lại project") : t("Đóng project")}</button>
          <InfoTip label={t("Hướng dẫn")}>{closed ? t("Project đang đóng. Mở lại để tiếp tục làm việc.") : t("Đóng project: dữ liệu giữ nguyên, mở lại được bất cứ lúc nào.")}</InfoTip>
        </div>
        {project.myRole === "owner" && (
          <div className="flex flex-wrap items-center gap-2">
            <button className="btn-danger" onClick={() => setConfirm(true)}>{t("Xoá project")}</button>
            <InfoTip label={t("Hướng dẫn")}>{t("Xoá project cùng task, kết nối, khoá và tri thức của nó. Không hoàn tác được.")}</InfoTip>
          </div>
        )}
      </div>
      {confirm && (
        <ConfirmDialog title={t("Xoá project")} confirmText={project.key} action={t("Xoá project")} busy={remove.isPending}
          onConfirm={() => remove.mutate()} onClose={() => setConfirm(false)}>
          {t("Mọi thành viên mất quyền truy cập ngay lập tức.")}
        </ConfirmDialog>
      )}
    </Card>
  );
}

function ProjectPublish({ projectId }: { projectId: string }) {
  const queries = useQueryClient();
  const state = useQuery({ queryKey: ["project-publish", projectId], queryFn: () => api.tasksAccess.getProjectPublish({ projectId }) });
  const save = useMutation({
    mutationFn: (v: { enabled: boolean; showComments: boolean }) => api.tasksAccess.setProjectPublish({ projectId, ...v }),
    onSuccess: (r) => queries.setQueryData(["project-publish", projectId], r),
  });
  const s = state.data;
  const link = s?.enabled && s.slug ? `${location.origin}/tasks/public/${s.slug}` : "";
  return (
    <Card title={t("Công khai")}>
      <ErrorBox error={state.error ? errorMessage(state.error) : save.error ? errorMessage(save.error) : null} />
      {!s ? <Skeleton rows={2} /> : (
        <div className="flex flex-col gap-2 text-sm">
          <div className="flex flex-wrap items-center gap-4">
            <label className="flex items-center gap-2">
              <input type="checkbox" checked={s.enabled} disabled={save.isPending} onChange={(e) => save.mutate({ enabled: e.target.checked, showComments: s.showComments })} />
              {t("Công khai project")}
            </label>
            <label className="flex items-center gap-2">
              <input type="checkbox" checked={s.showComments} disabled={save.isPending || !s.enabled} onChange={(e) => save.mutate({ enabled: s.enabled, showComments: e.target.checked })} />
              {t("Hiện bình luận")}
            </label>
          </div>
          {link && (
            <div className="flex flex-wrap items-center gap-2">
              <code className="input mono w-auto min-w-0 flex-1 select-all break-all text-xs">{link}</code>
              <button type="button" className="btn-ghost" onClick={() => void navigator.clipboard.writeText(link)}>{t("Chép link")}</button>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}

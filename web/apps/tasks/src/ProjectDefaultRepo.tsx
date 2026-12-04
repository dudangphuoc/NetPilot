import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskProject } from "@copilot/client";
import { Card, ErrorBox, Field, t } from "@copilot/ui";
import { useProject } from "./ProjectScope";
import { splitRepo } from "./settingsRepo";

export function ProjectDefaultRepo() {
  const project = useProject();
  return <RepoForm key={`${project.id}:${project.updatedAt?.seconds.toString()}`} project={project} />;
}

function RepoForm({ project }: { project: TaskProject }) {
  const queries = useQueryClient();
  const [repo, setRepo] = useState(project.defaultRepoOwner ? `${project.defaultRepoOwner}/${project.defaultRepoName}` : "");
  const parsed = splitRepo(repo);
  const save = useMutation({
    mutationFn: () => api.tasks.updateTaskProject({
      projectId: project.id,
      ...(parsed ? { defaultRepoOwner: parsed.owner, defaultRepoName: parsed.name } : { clearDefaultRepo: true }),
    }),
    onSuccess: (r) => { if (r.project) queries.setQueryData(["task-project", project.id], r.project); },
  });
  return (
    <Card title={t("Repo mặc định")}>
      <form className="grid gap-2 text-sm sm:grid-cols-[minmax(0,1fr)_auto]" onSubmit={(e) => { e.preventDefault(); save.mutate(); }}>
        <Field label={t("Repo mặc định (owner/repo)")}>
          <input className="input mono" value={repo} placeholder="owner/repo" onChange={(e) => setRepo(e.target.value)} />
        </Field>
        <button className="btn-primary self-end" disabled={(!!repo.trim() && !parsed) || save.isPending}>{t("Lưu")}</button>
      </form>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && <div className="text-xs text-success">{t("Đã lưu.")}</div>}
    </Card>
  );
}

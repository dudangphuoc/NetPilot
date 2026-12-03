import { useState, type ReactNode } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { KanbanSquare, Map as MapIcon, Table2 } from "lucide-react";
import { api, errorMessage, type TaskProjectTemplate } from "@copilot/client";
import { cx, ErrorBox, Field, Sheet, Skeleton, t } from "@copilot/ui";

const blankIcons: Record<string, ReactNode> = {
  blank_table: <Table2 size={16} />, blank_board: <KanbanSquare size={16} />, blank_roadmap: <MapIcon size={16} />,
};

function suggestKey(name: string): string {
  const words = name.normalize("NFD").replace(/[^A-Za-z0-9 ]/g, "").trim().split(/\s+/).filter(Boolean);
  const key = words.length > 1 ? words.map((w) => w[0]).join("") : (words[0] ?? "").slice(0, 4);
  return key.toUpperCase().slice(0, 10);
}

export function CreateProjectDialog({ onClose }: { onClose: () => void }) {
  const templates = useQuery({ queryKey: ["task-project-templates"], queryFn: () => api.tasks.listTaskProjectTemplates({}), staleTime: 300_000 });
  const [template, setTemplate] = useState("team_planning");
  const [name, setName] = useState("");
  const [key, setKey] = useState("");
  const [description, setDescription] = useState("");
  const queries = useQueryClient();
  const navigate = useNavigate();
  const finalKey = key.trim() || suggestKey(name);
  const create = useMutation({
    mutationFn: () => api.tasks.createTaskProject({
      name: name.trim(), key: finalKey, shortDescription: description.trim(),
      ...(mine.some((x) => x.id === template) ? { userTemplateId: template } : { template }),
    }),
    onSuccess: (r) => {
      void queries.invalidateQueries({ queryKey: ["task-projects"] });
      if (r.project) void navigate({ to: "/p/$projectId", params: { projectId: r.project.id } });
    },
  });
  const all = (templates.data?.templates ?? []).filter((x) => x.id !== "none");
  const mine = all.filter((x) => x.kind === "user");
  const starters = all.filter((x) => x.kind !== "user" && !x.id.startsWith("blank_"));
  const blanks = all.filter((x) => x.id.startsWith("blank_"));
  const footer = <>
    <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
    <button className="btn-primary" disabled={!name.trim() || !finalKey || create.isPending} onClick={() => create.mutate()}>{t("Tạo project")}</button>
  </>;
  return (
    <Sheet title={t("Tạo project")} onClose={onClose} wide footer={footer}>
      <div className="space-y-4 text-sm">
        <ErrorBox error={templates.error ? errorMessage(templates.error) : create.error ? errorMessage(create.error) : null} />
        <section>
          <div className="mb-2 font-medium">{t("Bắt đầu từ mẫu")}</div>
          {templates.isLoading ? <Skeleton rows={2} /> : (
            <div className="grid gap-2 sm:grid-cols-2">
              {starters.map((x) => <TemplateCard key={x.id} template={x} chosen={template === x.id} onPick={() => setTemplate(x.id)} />)}
            </div>
          )}
        </section>
        {mine.length > 0 && (
          <section>
            <div className="mb-2 font-medium">{t("Mẫu của bạn")}</div>
            <div className="grid gap-2 sm:grid-cols-2">
              {mine.map((x) => <TemplateCard key={x.id} template={x} chosen={template === x.id} onPick={() => setTemplate(x.id)} />)}
            </div>
          </section>
        )}
        <section>
          <div className="mb-2 font-medium">{t("Trống")}</div>
          <div className="grid gap-2 sm:grid-cols-3">
            {blanks.map((x) => (
              <button key={x.id} type="button" onClick={() => setTemplate(x.id)}
                className={cx("flex items-center gap-2 rounded-lg border p-3 text-left", template === x.id ? "border-primary bg-surface-2" : "border-line hover:bg-surface-2")}>
                {blankIcons[x.id]}<span className="font-medium">{x.name}</span>
              </button>
            ))}
          </div>
        </section>
        <Field label={t("Tên project")}>
          <input className="input" value={name} onChange={(e) => setName(e.target.value)} maxLength={200} autoFocus />
        </Field>
        <Field label={t("Key (tiền tố của task, ví dụ WEB)")}>
          <input className="input mono" value={key} placeholder={suggestKey(name)} onChange={(e) => setKey(e.target.value.toUpperCase())} maxLength={10} />
        </Field>
        <Field label={t("Mô tả ngắn")}>
          <input className="input" value={description} onChange={(e) => setDescription(e.target.value)} maxLength={300} />
        </Field>
      </div>
    </Sheet>
  );
}

function TemplateCard({ template: x, chosen, onPick }: { template: TaskProjectTemplate; chosen: boolean; onPick: () => void }) {
  return (
    <button type="button" onClick={onPick}
      className={cx("space-y-1 rounded-lg border p-3 text-left", chosen ? "border-primary bg-surface-2" : "border-line hover:bg-surface-2")}>
      <div className="font-medium">{x.name}</div>
      <div className="text-xs text-fg-muted">{x.description}</div>
      <div className="text-xs text-fg-subtle">{t("{n} trường · {v} view · {w} workflow", { n: x.fields.length, v: x.views.length, w: x.workflowCount })}</div>
    </button>
  );
}

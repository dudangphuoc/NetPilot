import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { Plus } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Badge, Empty, ErrorBox, PageHeader, RelTime, Skeleton, t } from "@copilot/ui";
import { CreateProjectDialog } from "./CreateProjectDialog";

const roleLabels: Record<string, string> = { owner: "Chủ sở hữu", admin: "Quản trị", write: "Ghi", read: "Đọc" };

export function ProjectList() {
  const list = useQuery({ queryKey: ["task-projects"], queryFn: () => api.tasks.listTaskProjects({ workspaceId: "" }) });
  const [creating, setCreating] = useState(false);
  const rows = list.data?.projects ?? [];
  return (
    <div className="min-h-0 flex-1 overflow-y-auto p-4">
      <div className="mx-auto max-w-4xl">
        <PageHeader title={t("Project")} actions={<button className="btn-primary" onClick={() => setCreating(true)}><Plus size={14} />{t("Tạo project")}</button>}>
          {t("Các project bạn được chia sẻ. Mỗi project có trường, view, workflow, kết nối và BOT riêng.")}
        </PageHeader>
        <ErrorBox error={list.error ? errorMessage(list.error) : null} />
        {list.isLoading ? <Skeleton rows={4} /> : rows.length === 0 ? <Empty>{t("Bạn chưa có project nào. Bấm Tạo project để bắt đầu.")}</Empty> : (
          <div className="grid gap-3 sm:grid-cols-2">
            {rows.map((p) => (
              <Link key={p.id} to="/p/$projectId" params={{ projectId: p.id }} className="block space-y-1 rounded-xl border border-line bg-surface p-4 hover:bg-surface-2">
                <div className="flex items-center gap-2">
                  <span className="mono text-xs text-fg-subtle">{p.key}</span>
                  <span className="min-w-0 flex-1 truncate font-medium">{p.name}</span>
                  {p.closedAt && <Badge tone="amber">{t("Đã đóng")}</Badge>}
                  <Badge>{t(roleLabels[p.myRole] ?? "Đọc")}</Badge>
                </div>
                {p.shortDescription && <div className="line-clamp-2 text-sm text-fg-muted">{p.shortDescription}</div>}
                <div className="text-xs text-fg-subtle">{t("Cập nhật")} <RelTime at={p.updatedAt} /></div>
              </Link>
            ))}
          </div>
        )}
      </div>
      {creating && <CreateProjectDialog onClose={() => setCreating(false)} />}
    </div>
  );
}

export function roleLabel(role: string): string {
  return t(roleLabels[role] ?? "Đọc");
}

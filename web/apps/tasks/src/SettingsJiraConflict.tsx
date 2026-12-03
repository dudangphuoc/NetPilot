import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type TaskFeaturePolicy } from "@copilot/client";
import { Card, ErrorBox, t, useCan, useWorkspaceId } from "@copilot/ui";

const CONFLICT_POLICIES = ["manual", "jira_wins", "copilot_wins"] as const;

function conflictLabel(policy: string): string {
  return policy === "jira_wins" ? t("Jira thắng") : policy === "copilot_wins" ? t("Copilot thắng") : t("Thủ công (người dùng chọn trong task)");
}

function readSettings(json: string): Record<string, unknown> {
  try {
    const parsed: unknown = JSON.parse(json || "{}");
    return parsed && typeof parsed === "object" && !Array.isArray(parsed) ? parsed as Record<string, unknown> : {};
  } catch {
    return {};
  }
}

export function SettingsJiraConflict({ policy }: { policy?: TaskFeaturePolicy }) {
  const ws = useWorkspaceId();
  const can = useCan();
  const queries = useQueryClient();
  const settings = readSettings(policy?.settingsJson ?? "");
  const current = typeof settings.conflict === "string" && (CONFLICT_POLICIES as readonly string[]).includes(settings.conflict) ? settings.conflict : "manual";
  const save = useMutation({
    mutationFn: (conflict: string) => api.tasks.setTaskPolicy({
      workspaceId: ws, feature: "tasks-jira", enabled: !!policy?.enabled, settingsJson: JSON.stringify({ ...settings, conflict }),
    }),
    onSettled: () => queries.invalidateQueries({ queryKey: ["task-policies", ws] }),
  });
  return (
    <Card title={t("Chính sách xung đột Jira")}>
      <p className="mb-2 text-xs text-fg-muted">{t("Khi cùng một trường bị sửa ở cả Copilot và Jira giữa hai lần đồng bộ.")}</p>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="flex flex-wrap gap-3">
        {CONFLICT_POLICIES.map((p) => (
          <label key={p} className="flex items-center gap-2 text-sm">
            <input type="radio" name="jira-conflict" checked={current === p} disabled={!policy || !can("tasks.admin") || save.isPending} onChange={() => save.mutate(p)} />
            {conflictLabel(p)}
          </label>
        ))}
      </div>
    </Card>
  );
}

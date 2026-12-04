import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ConfirmDialog, Field, t } from "@copilot/ui";

export type JiraSyncScope = "selected" | "all";

export const jiraScopeOf = (scope?: string): JiraSyncScope => (scope === "all" ? "all" : "selected");

type CountSource = { globalConnectionId: string; projectId?: string; jiraProjectKey: string; jql?: string };

export function JiraScopeField({ value, onChange, source }: { value: JiraSyncScope; onChange: (scope: JiraSyncScope) => void; source: CountSource }) {
  const [asking, setAsking] = useState(false);
  const total = useQuery({
    queryKey: ["jira-issue-count", source.globalConnectionId, source.projectId ?? "", source.jiraProjectKey, source.jql ?? ""],
    queryFn: () => api.tasksJira.countGlobalJiraIssues({ id: source.globalConnectionId, projectId: source.projectId ?? "", jiraProjectKey: source.jiraProjectKey, jql: source.jql ?? "" }),
    enabled: asking,
  });
  const pick = (next: string) => (next === "all" ? setAsking(true) : onChange("selected"));
  const body = total.isLoading ? t("Đang đếm issue trên Jira…")
    : total.error ? t("Không đếm được issue trên Jira: {e}", { e: errorMessage(total.error) })
    : t("Jira có khoảng {n} issue khớp. Tất cả và mọi issue mới sau này sẽ được nhập thành task.", { n: total.data?.count ?? 0 });
  return (
    <Field label={t("Phạm vi đồng bộ")}>
      <select className="input" value={value} onChange={(e) => pick(e.target.value)} disabled={!source.globalConnectionId || !(source.jiraProjectKey || source.jql)}>
        <option value="selected">{t("Chỉ issue đã kéo theo key")}</option>
        <option value="all">{t("Đồng bộ toàn bộ project Jira")}</option>
      </select>
      {asking && (
        <ConfirmDialog title={t("Đồng bộ toàn bộ project Jira?")} action={t("Đồng bộ toàn bộ")} busy={total.isLoading || !!total.error}
          onConfirm={() => { onChange("all"); setAsking(false); }} onClose={() => setAsking(false)}>
          {body}
        </ConfirmDialog>
      )}
    </Field>
  );
}

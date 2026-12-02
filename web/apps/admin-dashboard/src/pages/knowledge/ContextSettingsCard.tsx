import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, type ContextSettings } from "@copilot/client";
import { Card, ErrorBox, Field, Skeleton, t } from "@copilot/ui";

type Key = "sharedTokens" | "workspaceTokens" | "personalTokens" | "mcpTokens" | "summaryTokens" | "staleDays" | "keepVersions";

function fields(): { key: Key; label: string; min: number; max: number }[] {
  return [
    { key: "sharedTokens", label: t("Token lớp Chung"), min: 0, max: 20000 },
    { key: "workspaceTokens", label: t("Token lớp Workspace"), min: 0, max: 20000 },
    { key: "personalTokens", label: t("Token lớp Cá nhân"), min: 0, max: 20000 },
    { key: "mcpTokens", label: t("Token mỗi MCP server được gắn"), min: 0, max: 20000 },
    { key: "summaryTokens", label: t("Token tóm tắt mỗi item"), min: 50, max: 1000 },
    { key: "staleDays", label: t("Số ngày coi là lâu không dùng"), min: 0, max: 3650 },
    { key: "keepVersions", label: t("Số phiên bản giữ lại"), min: 1, max: 50 },
  ];
}

function Editor({ settings, admin }: { settings: ContextSettings; admin: boolean }) {
  const queries = useQueryClient();
  const [values, setValues] = useState<Record<Key, string>>(() => Object.fromEntries(fields().map((f) => [f.key, String(settings[f.key])])) as Record<Key, string>);
  const save = useMutation({
    mutationFn: () => api.context.setContextSettings({ settings: Object.fromEntries(fields().map((f) => [f.key, Number(values[f.key].trim())])) as Record<Key, number> }),
    onSuccess: () => queries.invalidateQueries({ queryKey: ["context-settings"] }),
  });
  const ok = (f: ReturnType<typeof fields>[number]) => {
    const raw = values[f.key].trim();
    return /^\d+$/.test(raw) && Number(raw) >= f.min && Number(raw) <= f.max;
  };
  const all = fields();
  const valid = all.every(ok);
  return (
    <div className="space-y-3">
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <div className="grid gap-3 sm:grid-cols-2">
        {all.map((f) => (
          <Field key={f.key} label={f.label}>
            <input className={ok(f) ? "input tabular-nums" : "input tabular-nums border-danger"} inputMode="numeric" readOnly={!admin} value={values[f.key]}
              onChange={(e) => setValues((v) => ({ ...v, [f.key]: e.target.value }))} />
            <span className="mt-0.5 block text-[11px] text-fg-subtle tabular-nums">{f.min}–{f.max}</span>
          </Field>
        ))}
      </div>
      <p className="text-xs text-fg-muted">{t("Token ước lượng theo số ký tự ÷ 3. 0 token = tắt lớp đó; 0 ngày = không đánh dấu lâu không dùng.")}</p>
      {admin ? <button className="btn-primary" disabled={!valid || save.isPending} onClick={() => save.mutate()}>{save.isPending ? t("Đang lưu…") : t("Lưu")}</button>
        : <p className="text-xs text-fg-muted">{t("Chỉ quản trị hệ thống sửa được ngân sách.")}</p>}
    </div>
  );
}

export function ContextSettingsCard({ admin }: { admin: boolean }) {
  const q = useQuery({ queryKey: ["context-settings"], queryFn: () => api.context.getContextSettings({}) });
  const s = q.data?.settings;
  return (
    <Card title={t("Ngân sách ngữ cảnh")}>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      {q.isLoading ? <Skeleton /> : s && <Editor key={fields().map((f) => s[f.key]).join("-")} settings={s} admin={admin} />}
    </Card>
  );
}

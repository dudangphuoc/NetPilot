import { t } from "@copilot/ui";

export function WebhookUrl({ path }: { path: string }) {
  if (!path) return null;
  const url = `${location.origin}${path}`;
  return (
    <div className="flex flex-wrap items-center gap-2 text-xs">
      <span className="text-fg-subtle">{t("Webhook URL")}</span>
      <code className="mono min-w-0 flex-1 select-all break-all">{url}</code>
      <button type="button" className="btn-ghost px-2 py-0.5" onClick={() => void navigator.clipboard.writeText(url)}>{t("Chép")}</button>
    </div>
  );
}

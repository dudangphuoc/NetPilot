import { t } from "@copilot/ui";

export function SourceBadge({ source, externalId }: { source: string; externalId: string }) {
  const pushedTo = source === "copilot" && externalId.includes(":") ? externalId.slice(0, externalId.indexOf(":")) : "";
  return (
    <>
      <span className="badge bg-slate-200 text-slate-700">{source}</span>
      {pushedTo && <span className="text-fg-subtle">{t("đã gửi sang {s}", { s: pushedTo })}</span>}
    </>
  );
}

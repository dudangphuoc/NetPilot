import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, ErrorBox, Skeleton, t } from "@copilot/ui";

function useDebounced<T>(value: T, ms: number): T {
  const [v, setV] = useState(value);
  useEffect(() => {
    const id = setTimeout(() => setV(value), ms);
    return () => clearTimeout(id);
  }, [value, ms]);
  return v;
}

export function LayoutPreview({ projectId, body, periodEnd, periodDays, language, onSelect }: {
  projectId: string; body: string; periodEnd: string; periodDays: number; language: string; onSelect: (blockId: string) => void;
}) {
  const frame = useRef<HTMLIFrameElement>(null);
  const navigate = useNavigate();
  const args = useDebounced({ body, periodEnd, periodDays, language }, 400);
  const render = useQuery({
    queryKey: ["report-layout-render", projectId, args],
    queryFn: () => api.tasksReports.renderReportLayout({ projectId, bodyJson: args.body, periodEnd: args.periodEnd, periodDays: args.periodDays, preview: true, language: args.language }),
    placeholderData: (prev) => prev,
  });
  useEffect(() => {
    const onMessage = (e: MessageEvent) => {
      if (e.source !== frame.current?.contentWindow) return;
      const data = e.data as { blockId?: unknown; itemId?: unknown; projectId?: unknown } | null;
      const owner = projectId || (typeof data?.projectId === "string" ? data.projectId : "");
      if (data && typeof data.itemId === "string" && owner) {
        void navigate({ to: "/p/$projectId/i/$itemId", params: { projectId: owner, itemId: data.itemId } });
        return;
      }
      if (data && typeof data.blockId === "string") onSelect(data.blockId);
    };
    window.addEventListener("message", onMessage);
    return () => window.removeEventListener("message", onMessage);
  }, [navigate, onSelect, projectId]);
  const html = render.data ? render.data.html.replace("</head>", `<style>${render.data.css}</style></head>`) : "";
  const warnings = render.data?.warnings ?? [];
  return (
    <Card title={t("Xem trước")} fill actions={render.isFetching && <span className="text-xs text-fg-subtle">{t("Đang dựng…")}</span>}>
      <div className="flex min-h-0 flex-1 flex-col gap-2">
        <ErrorBox error={render.error ? errorMessage(render.error) : null} />
        {warnings.length > 0 && <div className="flex flex-wrap gap-1">{warnings.map((w) => <Badge key={w} tone="amber">{w}</Badge>)}</div>}
        {render.isLoading ? <Skeleton rows={6} /> : (
          <iframe ref={frame} title={t("Xem trước")} sandbox="allow-scripts" srcDoc={html} className="min-h-[640px] w-full flex-1 rounded-md border border-line bg-white" />
        )}
      </div>
    </Card>
  );
}

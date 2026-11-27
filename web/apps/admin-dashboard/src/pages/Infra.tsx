import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, ErrorBox, PageHeader, RelTime, Skeleton, StatusBadge, t } from "@copilot/ui";
import { useSession } from "@copilot/ui";

/** C-27: this node's view of the infra — database, model endpoint and the WireGuard link to the hub. */
export function Infra() {
  const { me } = useSession();
  const q = useQuery({ queryKey: ["infra"], queryFn: () => api.ops.getInfraStatus({}), refetchInterval: 10_000, enabled: !!me?.isInstanceAdmin });
  if (!me?.isInstanceAdmin) return <><PageHeader title={t("Hạ tầng")} /><ErrorBox error={t("Chỉ quản trị instance xem được trang này.")} /></>;
  const d = q.data;
  const age = d ? Number(d.handshakeAgeSeconds) : -1;
  const wgOk = age >= 0 && age < 180;
  return (
    <>
      <PageHeader title={t("Hạ tầng")}>Node <span className="mono">{d?.node ?? "…"}</span> {t("· khởi động")} <RelTime at={d?.startedAt} /> {t("· tự làm mới 10 giây")}</PageHeader>
      <ErrorBox error={q.error ? errorMessage(q.error) : null} />
      {!d ? <Skeleton rows={4} /> : (
        <div className="grid gap-4 md:grid-cols-3">
          <Card title="WireGuard" actions={<StatusBadge status={d.overlayAddress ? (wgOk ? "ok" : "failed") : "cancelled"} />}>
            <div className="space-y-1 text-sm">
              <div>Overlay <span className="mono">{d.overlayAddress || t("— (không bật)")}</span></div>
              <div>Hub <span className="mono">{d.hubEndpoint || "—"}</span></div>
              <div>Handshake {age < 0 ? "—" : t("{n}s trước", { n: age })}</div>
            </div>
          </Card>
          <Card title="PostgreSQL" actions={<StatusBadge status={d.database?.ok ? "ok" : "failed"} />}>
            <div className="space-y-1 text-sm">
              <div>{d.database?.latencyMs.toString()} ms · {d.migrationsApplied} migration</div>
              {d.database?.detail && <div className="mono text-xs text-fg-muted">{d.database.detail}</div>}
            </div>
          </Card>
          <Card title="Model" actions={<StatusBadge status={d.model?.ok ? "ok" : "failed"} />}>
            <div className="space-y-1 text-sm">
              <div className="mono text-xs break-all">{d.modelEndpoint}</div>
              <div className="flex flex-wrap gap-1">{d.models.map((m) => <Badge key={m} tone="sky">{m}</Badge>)}</div>
              {d.model?.detail && <div className="mono text-xs text-fg-muted">{d.model.detail}</div>}
            </div>
          </Card>
          {d.services.map((s) => (
            <Card key={s.name} title={s.name} actions={<StatusBadge status={s.result?.ok ? "ok" : "failed"} />}>
              <div className="space-y-1 text-sm">
                <div className="mono text-xs break-all text-fg-muted">{s.endpoint}</div>
                <div className={s.result?.ok ? "text-xs" : "text-xs text-danger"}>{s.result?.detail}</div>
                {s.result && Number(s.result.latencyMs) > 0 && <div className="text-xs text-fg-subtle">{String(s.result.latencyMs)} ms</div>}
              </div>
            </Card>
          ))}
          <Card title="Modules" className="md:col-span-3"><div className="flex flex-wrap gap-1">{d.modules.map((m) => <Badge key={m}>{m}</Badge>)}</div></Card>
        </div>
      )}
    </>
  );
}

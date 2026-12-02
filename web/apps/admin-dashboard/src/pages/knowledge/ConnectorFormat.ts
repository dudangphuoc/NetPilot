import type { Timestamp } from "@bufbuild/protobuf/wkt";
import type { ConnectorRun, KnowledgeConnector, SaveConnectorRequest } from "@copilot/client";
import { locale, t } from "@copilot/ui";

export type ConnectorKind = "s3" | "git" | "web" | "push";
export type ConnectorScope = "workspace" | "private" | "instance";
export type ConnectorTest = { ok: boolean; message: string; sample: string[] };
export type ConnectorDraft = Omit<SaveConnectorRequest, "$typeName" | "$unknown">;

export const connectorKinds: ConnectorKind[] = ["s3", "git", "web", "push"];
export const connectorExtensions = [".md", ".txt", ".csv", ".json", ".html", ".pdf", ".docx", ".xlsx", ".pptx"];
export const fallbackZone = "Asia/Ho_Chi_Minh";
export const commonZones = ["Asia/Ho_Chi_Minh", "Asia/Bangkok", "Asia/Singapore", "Asia/Tokyo", "Asia/Shanghai", "Europe/London", "Europe/Paris", "America/New_York", "America/Los_Angeles", "UTC"];

export function connectorKindLabel(kind: string): string {
  return kind === "s3" ? "S3 / MinIO" : kind === "git" ? "Git" : kind === "web" ? t("Trang web / sitemap") : kind === "push" ? t("API đẩy") : kind;
}

export function connectorScopeLabel(scope: string): string {
  return scope === "workspace" ? t("Dùng chung") : scope === "private" ? t("Riêng tư") : scope === "instance" ? t("Toàn hệ thống") : scope;
}

export const runTone = { running: "sky", succeeded: "emerald", partial: "amber", failed: "rose" } as const;

export function runStatusLabel(status: string): string {
  return status === "running" ? t("Đang chạy") : status === "succeeded" ? t("Thành công") : status === "partial" ? t("Một phần") : status === "failed" ? t("Thất bại") : status;
}

export function runTriggerLabel(trigger: string): string {
  return trigger === "manual" ? t("Chạy tay") : trigger === "schedule" ? t("Theo lịch") : trigger;
}

export function runCounts(r: ConnectorRun): string {
  return t("+{a} mới · {u} đổi · {d} xoá · {s} bỏ qua · {f} lỗi", { a: r.added, u: r.updated, d: r.deleted, s: r.skipped, f: r.failed });
}

export function zoneTime(at: Timestamp | undefined, zone: string): string {
  if (!at) return "—";
  const date = new Date(Number(at.seconds) * 1000);
  const opts: Intl.DateTimeFormatOptions = { weekday: "short", year: "numeric", month: "2-digit", day: "2-digit", hour: "2-digit", minute: "2-digit" };
  try {
    return date.toLocaleString(locale(), { ...opts, timeZone: zone || "UTC" });
  } catch {
    return date.toLocaleString(locale(), opts);
  }
}

export function draftOf(c: KnowledgeConnector): ConnectorDraft {
  return {
    workspaceId: c.workspaceId, id: c.id, name: c.name, kind: c.kind, scope: c.scope, config: { ...c.config }, secret: "",
    cron: c.cron, timezone: c.timezone, enabled: c.enabled, keepDeleted: c.keepDeleted, maxDocuments: c.maxDocuments,
    target: c.target, contextPackId: c.contextPackId,
  };
}

export function shorten(text: string, max = 48): string {
  return text.length <= max ? text : `…${text.slice(text.length - max + 1)}`;
}

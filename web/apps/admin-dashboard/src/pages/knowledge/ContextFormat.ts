import type { ContextPack } from "@copilot/client";
import { t } from "@copilot/ui";

export type ContextLayer = "shared" | "workspace" | "personal";

export const contextLayers: ContextLayer[] = ["shared", "workspace", "personal"];
export const contextKinds = ["skill", "agent", "hook", "style", "tool", "rule", "doc"];
export const packNamePattern = /^[a-z0-9][a-z0-9-]{0,63}$/;
export const serverNamePattern = /^[a-z0-9][a-z0-9-]{0,23}$/;
export const maxContentBytes = 262_144;

export const embedTone: Record<string, string> = { queued: "pending", processing: "running", ready: "completed", failed: "failed" };

export function layerLabel(layer: string): string {
  return layer === "shared" ? t("Chung") : layer === "workspace" ? t("Workspace") : layer === "personal" ? t("Cá nhân") : layer;
}

export function layerHint(layer: string): string {
  return layer === "shared" ? t("Mọi workspace đều đọc được; chỉ quản trị hệ thống sửa.")
    : layer === "workspace" ? t("Thành viên workspace này đọc được; người có quyền quản lý tri thức sửa.")
    : t("Chỉ bạn đọc và sửa, trong workspace này.");
}

export function estimateTokens(text: string): number {
  return Math.floor((text.length + 2) / 3);
}

export function utf8Bytes(text: string): number {
  return new TextEncoder().encode(text).length;
}

export function packLabel(p: ContextPack): string {
  return `${layerLabel(p.layer)} / ${p.title || p.name}`;
}

export function connectorLayer(scope: string): ContextLayer {
  return scope === "instance" ? "shared" : scope === "private" ? "personal" : "workspace";
}

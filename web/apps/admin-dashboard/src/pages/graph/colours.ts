import { t } from "@copilot/ui";

const known: Record<string, string> = {
  person: "#f59e0b", organization: "#3b82f6", product: "#10b981", place: "#ef4444", concept: "#8b5cf6", event: "#ec4899", document: "#64748b",
};

const extra = ["#14b8a6", "#f97316", "#6366f1", "#84cc16", "#06b6d4", "#d946ef", "#a16207", "#0891b2"];

export function colourOf(type: string): string {
  const hit = known[type.toLowerCase()];
  if (hit) return hit;
  if (!type) return "#94a3b8";
  let h = 0;
  for (let i = 0; i < type.length; i++) h = (h * 31 + type.charCodeAt(i)) >>> 0;
  return extra[h % extra.length];
}

export function typeLabel(type: string): string {
  switch (type.toLowerCase()) {
    case "person": return t("Người");
    case "organization": return t("Tổ chức");
    case "product": return t("Sản phẩm");
    case "place": return t("Địa điểm");
    case "concept": return t("Khái niệm");
    case "event": return t("Sự kiện");
    case "document": return t("Tài liệu");
    default: return type || "—";
  }
}

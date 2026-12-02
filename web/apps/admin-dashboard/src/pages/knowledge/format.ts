import { t } from "@copilot/ui";

const KB = 1024;
const MB = KB * 1024;
const GB = MB * 1024;

export function formatBytes(value: number | bigint): string {
  const n = Number(value);
  if (n >= GB) return `${(n / GB).toFixed(n >= 10 * GB ? 1 : 2)} GB`;
  if (n >= MB) return `${(n / MB).toFixed(n >= 10 * MB ? 1 : 2)} MB`;
  if (n >= KB) return `${(n / KB).toFixed(1)} KB`;
  return `${n} B`;
}

export function bytesToMb(value: number | bigint): string {
  const n = Number(value) / MB;
  if (n === 0) return "0";
  return n < 0.01 ? String(Number(n.toPrecision(3))) : String(Math.round(n * 100) / 100);
}

export function mbToBytes(mb: string): bigint {
  return BigInt(Math.round(Number(mb) * MB));
}

export function kindLabel(kind: string): string {
  return kind === "builtin" ? t("Postgres tích hợp") : kind === "pgvector" ? t("Postgres ngoài (pgvector)") : kind === "qdrant" ? "Qdrant" : kind;
}

export function maskHint(hint: string): string {
  return hint ? `••••${hint}` : "";
}

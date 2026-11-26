import type { Compaction, GetThreadInsightsResponse, RunInsight } from "@copilot/client";
import { locale } from "@copilot/ui";

/** One slice of the context window (Claude-style context view). */
export type Part = { key: "system" | "tools" | "summary" | "messages"; label: string; tokens: number; color: string };

export type ContextView = {
  window: number;
  used: number;
  parts: Part[];
  buffer: number;
  free: number;
  model: string;
  /** True when a finished compaction after the last turn makes the next request smaller than the last one. */
  compacted: boolean;
};

export const PART_COLORS = { system: "#d97706", tools: "#0d9488", summary: "#8b5cf6", messages: "#3b82f6" } as const;

/** Splits the last model call of a turn into system prompt, tool schemas, compaction summary and messages: the provider's
 * input token count is shared by the characters each part had in that request; the answer joins the messages. */
export function contextOf(run: RunInsight | undefined, insights: GetThreadInsightsResponse | undefined, after: Compaction | undefined,
  labels: Record<Part["key"], string>): ContextView | null {
  if (!run || !insights) return null;
  const window = Number(run.contextWindow || insights.defaultContextWindow) || 32768;
  const input = Number(run.lastInputTokens), output = Number(run.lastOutputTokens);
  const chars = { system: Number(run.systemChars), tools: Number(run.toolChars), summary: Number(run.summaryChars), messages: Number(run.messageChars) };
  const total = chars.system + chars.tools + chars.summary + chars.messages;
  const k = total > 0 ? input / total : 0;
  let tokens = total > 0
    ? { system: chars.system * k, tools: chars.tools * k, summary: chars.summary * k, messages: chars.messages * k + output }
    : { system: 0, tools: 0, summary: 0, messages: input + output };
  const compacted = after?.status === "done";
  if (compacted) tokens = { ...tokens, summary: Number(after.tokensAfter), messages: 0 };
  const parts = (Object.keys(tokens) as Part["key"][]).map((key) => ({ key, label: labels[key], tokens: Math.round(tokens[key]), color: PART_COLORS[key] }));
  const used = parts.reduce((a, p) => a + p.tokens, 0);
  const buffer = insights.autoCompactPercent > 0 ? Math.round((window * (100 - insights.autoCompactPercent)) / 100) : 0;
  return { window, used, parts, buffer, free: Math.max(0, window - used - buffer), model: run.model, compacted };
}

/** 12.3K style token counts. */
export function compact(n: number | bigint): string {
  return new Intl.NumberFormat(locale(), { notation: "compact", maximumFractionDigits: 1 }).format(Number(n));
}

export function percent(part: number, whole: number): string {
  return whole > 0 ? `${((part * 100) / whole).toFixed(part * 100 < whole ? 1 : 0)}%` : "0%";
}

export function seconds(ms: number | bigint): string {
  const s = Number(ms) / 1000;
  return s < 10 ? `${s.toFixed(1)}s` : s < 90 ? `${Math.round(s)}s` : `${Math.floor(s / 60)}m ${Math.round(s % 60)}s`;
}

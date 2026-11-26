import type { ActivityTool } from "./Activity";

/** A passage an answer can cite as [n] (knowledge_search results of the same turn). */
export type Cite = { n: number; source: string; text: string; score: number };

/** [n] → passage, from the results of the turn's knowledge_search calls (the latest call wins a number). */
export function citesOf(tools: ActivityTool[]): Map<number, Cite> {
  const cites = new Map<number, Cite>();
  for (const t of tools) {
    if (!t.result || t.isError || !t.tool.startsWith("knowledge_")) continue;
    try {
      const parsed = JSON.parse(t.result) as { results?: { n?: number; source?: string; text?: string; score?: number }[] };
      for (const r of parsed.results ?? [])
        if (typeof r.n === "number") cites.set(r.n, { n: r.n, source: r.source ?? "", text: r.text ?? "", score: r.score ?? 0 });
    } catch { /* not JSON */ }
  }
  return cites;
}

/** Turns [n] markers that match a passage into links the Markdown renderer draws as citation chips. */
export function linkCites(text: string, cites: Map<number, Cite>): string {
  if (cites.size === 0) return text;
  return text.replace(/\[(\d{1,3})\](?!\()/g, (m, n) => (cites.has(Number(n)) ? `[${n}](#cite-${n})` : m));
}

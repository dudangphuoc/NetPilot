export type PublicProjectData = { key: string; name: string; short_description: string; readme: string };
export type PublicViewData = { name: string; kind: string; config: string };
export type PublicItemData = {
  number: number; title: string; body: string; status: string; closed: boolean; created_at: string; updated_at: string;
  closed_at: string | null; assignee: string | null; fields: Record<string, string>;
};
export type PublicCommentData = { author: string; body: string; created_at: string };
export type PublicItemDetailData = { item: PublicItemData; comments: PublicCommentData[] };
export type PublicInsightsData = {
  burnup: { day: string; scope: number; done: number }[];
  breakdown: { label: string; total: number; todo: number; in_progress: number; done: number }[];
};
export type PublicReportData = { id: string; layout_key: string; period_start: string; period_end: string; published_at: string };

export class PublicNotFound extends Error {}

export function publicPath(slug: string, rest = ""): string {
  return `/api/public/p/${encodeURIComponent(slug)}${rest}`;
}

export async function publicGet<T>(slug: string, rest = ""): Promise<T> {
  const r = await fetch(publicPath(slug, rest), { credentials: "omit" });
  if (r.status === 404) throw new PublicNotFound();
  if (!r.ok) throw new Error(`${r.status}`);
  return await r.json() as T;
}

export type PublicLocationData = { slug: string; number: number };

export async function publicLocate(projectId: string, itemId: string): Promise<PublicLocationData | null> {
  const r = await fetch(`/api/public/locate/${encodeURIComponent(projectId)}/${encodeURIComponent(itemId)}`, { credentials: "omit" }).catch(() => null);
  return r?.ok ? await r.json() as PublicLocationData : null;
}

export type PublicDirectoryEntryData = {
  slug: string; key: string; name: string; short_description: string; total: number; done: number; in_progress: number; updated_at: string;
};

export async function publicDirectory(): Promise<PublicDirectoryEntryData[]> {
  const r = await fetch("/api/public/projects", { credentials: "omit" });
  if (!r.ok) throw new Error(`${r.status}`);
  return await r.json() as PublicDirectoryEntryData[];
}

export function day(value: string | null): string {
  return value ? new Date(value).toLocaleDateString() : "";
}

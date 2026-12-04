import { useQuery } from "@tanstack/react-query";
import { api } from "@copilot/client";

export type Tone = "slate" | "sky" | "amber" | "rose" | "emerald" | "violet";

const healthTones: Record<string, Tone> = { "on track": "emerald", "at risk": "amber", late: "rose", "needs update": "sky" };

export function healthTone(health: string): Tone {
  return healthTones[health.trim().toLowerCase()] ?? "slate";
}

export const healthNames = ["On track", "At risk", "Late", "Needs update"] as const;

export function usePortfolioProjects() {
  const query = useQuery({ queryKey: ["portfolio-projects"], queryFn: () => api.tasksPortfolio.listPortfolioProjects({}), staleTime: 60_000 });
  return { projects: query.data?.projects ?? [], query };
}

export function downloadBytes(fileName: string, content: Uint8Array, type: string) {
  const url = URL.createObjectURL(new Blob([content as BlobPart], { type }));
  const a = document.createElement("a");
  a.href = url;
  a.download = fileName;
  a.click();
  URL.revokeObjectURL(url);
}

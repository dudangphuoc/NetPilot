import { useEffect } from "react";
import { useQueryClient, type QueryClient } from "@tanstack/react-query";
import { api } from "@copilot/client";

function flush(queries: QueryClient, projectId: string, kinds: Set<string>, items: Set<string>) {
  const key = (k: readonly unknown[]) => void queries.invalidateQueries({ queryKey: k });
  if (kinds.has("item")) {
    key(["task-items"]);
    key(["task-view-items", projectId]);
    if (items.size > 0) {
      void queries.invalidateQueries({ predicate: (q) => (q.queryKey[0] === "task-item" || q.queryKey[0] === "task-events") && items.has(String(q.queryKey[2])) });
    }
  }
  if (kinds.has("comment") && items.size > 0) {
    void queries.invalidateQueries({ predicate: (q) => q.queryKey[0] === "task-comments" && items.has(String(q.queryKey[2])) });
  }
  if (kinds.has("view")) { key(["task-project-views", projectId]); key(["task-view-items", projectId]); }
  if (kinds.has("field")) { key(["task-project-fields", projectId]); key(["task-view-items", projectId]); }
  if (kinds.has("workflow")) key(["task-project-workflows", projectId]);
  if (kinds.has("member")) { key(["task-project", projectId]); key(["task-project-members", projectId]); }
}

export function useProjectLive(projectId: string) {
  const queries = useQueryClient();
  useEffect(() => {
    if (!projectId) return;
    const abort = new AbortController();
    const kinds = new Set<string>();
    const items = new Set<string>();
    let timer: ReturnType<typeof setTimeout> | undefined;
    const schedule = () => {
      if (timer) return;
      timer = setTimeout(() => {
        timer = undefined;
        flush(queries, projectId, new Set(kinds), new Set(items));
        kinds.clear(); items.clear();
      }, 300);
    };
    const loop = async () => {
      while (!abort.signal.aborted) {
        try {
          for await (const ev of api.tasks.watchProject({ projectId }, { signal: abort.signal })) {
            if (ev.kind === "ping") continue;
            kinds.add(ev.kind);
            if (ev.itemId) items.add(ev.itemId);
            schedule();
          }
        } catch {
          if (abort.signal.aborted) return;
        }
        await new Promise((r) => setTimeout(r, 3000));
      }
    };
    void loop();
    return () => { abort.abort(); if (timer) clearTimeout(timer); };
  }, [projectId, queries]);
}

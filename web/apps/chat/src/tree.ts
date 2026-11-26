import type { ThreadMessage } from "@copilot/client";

export type Node = { message: ThreadMessage; siblings: ThreadMessage[]; index: number };

/** The visible branch: from the roots down, at each level the child chosen in `picked` (by parent id, "" = roots), else
 * the newest one. Siblings are returned so the UI can show ‹ i/n ›. */
export function branch(messages: ThreadMessage[], picked: Record<string, string>): Node[] {
  const children = new Map<string, ThreadMessage[]>();
  for (const m of messages) children.set(m.parentId, [...(children.get(m.parentId) ?? []), m]);
  const nodes: Node[] = [];
  let parent = "";
  for (;;) {
    const siblings = children.get(parent);
    if (!siblings?.length) return nodes;
    const index = Math.max(0, siblings.findIndex((s) => s.id === picked[parent]));
    const chosen = picked[parent] && siblings.some((s) => s.id === picked[parent]) ? index : siblings.length - 1;
    nodes.push({ message: siblings[chosen], siblings, index: chosen });
    parent = siblings[chosen].id;
  }
}

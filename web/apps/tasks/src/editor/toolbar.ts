export type Edit = { value: string; start: number; end: number };

export type ToolbarAction = "bold" | "italic" | "heading" | "list" | "checklist" | "quote" | "code" | "link" | "table";

function wrap(e: Edit, before: string, after: string, fallback: string): Edit {
  const picked = e.value.slice(e.start, e.end) || fallback;
  const value = e.value.slice(0, e.start) + before + picked + after + e.value.slice(e.end);
  const start = e.start + before.length;
  return { value, start, end: start + picked.length };
}

function prefixLines(e: Edit, prefix: (index: number) => string): Edit {
  const lineStart = e.value.lastIndexOf("\n", e.start - 1) + 1;
  const block = e.value.slice(lineStart, e.end);
  const lines = block.split("\n").map((line, i) => prefix(i) + line);
  const next = lines.join("\n");
  const value = e.value.slice(0, lineStart) + next + e.value.slice(e.end);
  return { value, start: lineStart, end: lineStart + next.length };
}

function insertBlock(e: Edit, block: string): Edit {
  const lead = e.start > 0 && e.value[e.start - 1] !== "\n" ? "\n\n" : "";
  const value = e.value.slice(0, e.start) + lead + block + e.value.slice(e.end);
  const end = e.start + lead.length + block.length;
  return { value, start: end, end };
}

export function applyAction(action: ToolbarAction, e: Edit): Edit {
  switch (action) {
    case "bold": return wrap(e, "**", "**", "text");
    case "italic": return wrap(e, "_", "_", "text");
    case "heading": return prefixLines(e, () => "## ");
    case "list": return prefixLines(e, () => "- ");
    case "checklist": return prefixLines(e, () => "- [ ] ");
    case "quote": return prefixLines(e, () => "> ");
    case "code": return e.value.slice(e.start, e.end).includes("\n") ? wrap(e, "```\n", "\n```", "") : wrap(e, "`", "`", "code");
    case "link": {
      const label = e.value.slice(e.start, e.end) || "link";
      const value = e.value.slice(0, e.start) + `[${label}](https://)` + e.value.slice(e.end);
      const start = e.start + label.length + 3;
      return { value, start, end: start + 8 };
    }
    case "table": return insertBlock(e, "| Column | Column |\n| --- | --- |\n|  |  |\n");
  }
}

export function insertAt(e: Edit, text: string): Edit {
  const value = e.value.slice(0, e.start) + text + e.value.slice(e.end);
  const end = e.start + text.length;
  return { value, start: end, end };
}

export function shortcut(key: string): ToolbarAction | null {
  const k = key.toLowerCase();
  return k === "b" ? "bold" : k === "i" ? "italic" : k === "k" ? "link" : null;
}

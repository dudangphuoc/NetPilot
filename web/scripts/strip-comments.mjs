import { readFileSync, writeFileSync, readdirSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { fileURLToPath } from "node:url";
import ts from "typescript";

const web = fileURLToPath(new URL("..", import.meta.url));
const mode = process.argv[2] ?? "--assert";
const skip = new Set(["node_modules", "dist", "gen"]);
const keep = (text) => /^\/\/\/\s*<reference\b/.test(text) || /^\/\/\s*@ts-/.test(text);

function files(dir) {
  return readdirSync(dir).flatMap((name) => {
    if (skip.has(name)) return [];
    const path = join(dir, name);
    if (statSync(path).isDirectory()) return files(path);
    return /\.(ts|tsx|mjs)$/.test(name) && !name.endsWith(".min.js") ? [path] : [];
  });
}

function ranges(file, text) {
  const kind = file.endsWith(".tsx") ? ts.ScriptKind.TSX : ts.ScriptKind.TS;
  const source = ts.createSourceFile(file, text, ts.ScriptTarget.Latest, true, kind);
  const found = new Map();
  const add = (list) => list?.forEach((r) => found.set(r.pos, r));
  const visit = (node) => {
    if (ts.isJsxExpression(node) && !node.expression) {
      found.set(node.getStart(source), { pos: node.getStart(source), end: node.end, jsx: true });
      return;
    }
    if (ts.isJsxText(node) || ts.isJSDoc(node)) return;
    add(ts.getLeadingCommentRanges(text, node.pos));
    add(ts.getTrailingCommentRanges(text, node.end));
    node.getChildren(source).forEach(visit);
  };
  visit(source);
  add(ts.getLeadingCommentRanges(text, source.endOfFileToken.pos));
  return [...found.values()].filter((r) => r.jsx || !keep(text.slice(r.pos, r.end))).sort((a, b) => b.pos - a.pos);
}

function widen(text, start, end) {
  let ls = start;
  while (ls > 0 && (text[ls - 1] === " " || text[ls - 1] === "\t")) ls--;
  let le = end;
  while (le < text.length && (text[le] === " " || text[le] === "\t")) le++;
  const ownLine = (ls === 0 || text[ls - 1] === "\n") && (le === text.length || text[le] === "\r" || text[le] === "\n");
  if (!ownLine) return [ls, end];
  if (text[le] === "\r") le++;
  if (text[le] === "\n") le++;
  return [ls, le];
}

const roots = ["apps", "packages", "scripts"].map((d) => join(web, d));
let total = 0;
const dump = [];
for (const file of roots.flatMap(files)) {
  let text = readFileSync(file, "utf8");
  const found = ranges(file, text);
  if (found.length === 0) continue;
  total += found.length;
  if (mode === "--assert") {
    for (const r of found.slice(-3)) console.log(`${relative(web, file)}:${text.slice(0, r.pos).split("\n").length} comment`);
    continue;
  }
  if (mode === "--dump") {
    for (const r of [...found].reverse()) dump.push(`${relative(web, file)}:${text.slice(0, r.pos).split("\n").length}\n${text.slice(r.pos, r.end)}\n`);
    continue;
  }
  for (const r of found) {
    const [s, e] = widen(text, r.pos, r.end);
    text = text.slice(0, s) + text.slice(e);
  }
  writeFileSync(file, text.replace(/^(\r?\n)+/, ""));
}
if (mode === "--dump") writeFileSync(process.argv[3], dump.join("\n"));
console.log(`comments: ${total} (${mode})`);
if (mode === "--assert" && total > 0) process.exit(1);

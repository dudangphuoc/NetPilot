import { readdirSync, readFileSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { fileURLToPath } from "node:url";

const web = fileURLToPath(new URL("..", import.meta.url));
const root = join(web, "apps/tasks/src");

const lineRules = [
  ["mx-auto", /(^|[\s"'`])mx-auto\b/],
  ["wide max-w", /max-w-(2xl|3xl|4xl|5xl|6xl|7xl|screen|prose|full)\b|max-w-\[/],
  ["fixed first grid column", /grid-cols-\[\d+(rem|px)/],
  ["explanation in work area", /text-(xs|sm) text-fg-(muted|subtle)[^"]*">\{t\("[^"]{40,}/],
  ["page frame padding", /overflow-y-auto p-[0-35-9]/],
  ["fixed overlay", /fixed (bottom|right)-/],
];

function walk(dir, out) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) walk(path, out);
    else if (name.endsWith(".tsx")) out.push(path);
  }
  return out;
}

const problems = [];
for (const file of walk(root, [])) {
  const text = readFileSync(file, "utf8");
  const rel = relative(web, file);
  text.split("\n").forEach((line, i) => {
    for (const [name, rx] of lineRules) if (rx.test(line)) problems.push(`${rel}:${i + 1}: ${name}: ${line.trim().slice(0, 160)}`);
  });
  const header = /<PageHeader\b(?:[^>]|=>)*?>\s*<p[\s>]/g;
  for (let m = header.exec(text); m; m = header.exec(text)) {
    problems.push(`${rel}:${text.slice(0, m.index).split("\n").length}: PageHeader with <p> child`);
  }
}

for (const p of problems) console.error(p);
if (problems.length > 0) {
  console.error(`tasks-layout-check: ${problems.length} violation(s)`);
  process.exit(1);
}
console.log("tasks-layout-check: ok");

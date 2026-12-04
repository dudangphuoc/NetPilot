import { readdirSync, readFileSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { fileURLToPath } from "node:url";

const web = fileURLToPath(new URL("..", import.meta.url));
const root = join(web, "apps/tasks/src");

function walk(dir, out) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) walk(path, out);
    else if (/\.tsx?$/.test(name)) out.push(path);
  }
  return out;
}

const hits = [];
for (const file of walk(root, [])) {
  readFileSync(file, "utf8").split("\n").forEach((line, i) => {
    if (line.includes("useCan(") || (/^\s*import\b/.test(line) && /\buseCan\b/.test(line))) {
      hits.push(`${relative(web, file)}:${i + 1}`);
    }
  });
}

if (hits.length > 0) {
  for (const hit of hits) console.error(`tasks-perm-check: useCan in ${hit} (use useProjectCan)`);
  process.exit(1);
}
console.log("tasks-perm-check: ok");

// i18n gate: every t("…") / tr("…") key has an English entry, and Vietnamese text outside t() is a dictionary key
// (a constant translated at render time).
// Usage: node scripts/i18n-check.mjs   (from web/; exits 1 on a finding)
import { readFileSync, readdirSync, statSync } from "node:fs";
import { join, relative } from "node:path";

const root = new URL("..", import.meta.url).pathname;
const dictFile = join(root, "packages/ui/src/locales/en.ts");
const dict = new Set([...readFileSync(dictFile, "utf8").matchAll(/^\s*("(?:[^"\\]|\\.)*")\s*:/gm)].map((m) => JSON.parse(m[1])));

const files = [];
const walk = (dir) => {
  for (const name of readdirSync(dir)) {
    if (name === "node_modules" || name === "gen" || name === "dist" || name === "locales") continue;
    const p = join(dir, name);
    if (statSync(p).isDirectory()) walk(p);
    else if (/\.(tsx?|mts)$/.test(name) && !name.endsWith(".d.ts")) files.push(p);
  }
};
walk(join(root, "apps"));
walk(join(root, "packages"));

const VI = /[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]/i;
// Vietnamese words written without diacritics that slipped through before (e.g. "Token theo agent").
const VI_PLAIN = /\b(theo|xong|xoay|ghim|khong|chua|cua|nguoi)\b/i;
// Vietnamese text allowed outside t(): language names and comments.
const ALLOWED = new Set(["Tiếng Việt"]);
const findings = [];

for (const file of files) {
  const rel = relative(root, file);
  const lines = readFileSync(file, "utf8").split("\n");
  lines.forEach((line, i) => {
    const code = line.replace(/\/\/.*$/, "").replace(/\/\*.*?\*\//g, "");
    if (/^\s*\*/.test(line)) return;
    const keyed = new Set();
    for (const m of code.matchAll(/\b(?:t|tr)\(\s*("(?:[^"\\]|\\.)*")/g)) {
      const key = JSON.parse(m[1]);
      keyed.add(m[1]);
      if (!dict.has(key)) findings.push(`${rel}:${i + 1}: missing English for ${m[1]}`);
    }
    const rest = code.replace(/\b(?:t|tr)\(\s*"(?:[^"\\]|\\.)*"/g, 't(""');
    for (const m of rest.matchAll(/"(?:[^"\\]|\\.)*"|'(?:[^'\\]|\\.)*'|`(?:[^`\\]|\\.)*`|>([^<>{}]+)</g)) {
      const text = m[1] ?? m[0];
      if (!(VI.test(text) || VI_PLAIN.test(text)) || keyed.has(m[0])) continue;
      const inner = m[1] ? text.trim() : text.slice(1, -1);
      // Constants translated at render time (t(item.label)) are fine when the dictionary has them.
      if (ALLOWED.has(inner) || dict.has(inner)) continue;
      findings.push(`${rel}:${i + 1}: Vietnamese text outside t(): ${text.trim().slice(0, 80)}`);
    }
  });
}

if (findings.length) {
  console.error(findings.join("\n"));
  console.error(`i18n: ${findings.length} finding(s)`);
  process.exit(1);
}
console.log(`i18n: ${dict.size} keys, ${files.length} files, ok`);

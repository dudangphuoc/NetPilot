import { readdirSync, readFileSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { fileURLToPath } from "node:url";

const web = fileURLToPath(new URL("..", import.meta.url));
const repo = join(web, "..");
const problems = [];

const rules = readFileSync(join(repo, "src/Modules/Copilot.Modules.Identity/IdentityRules.cs"), "utf8");
const server = rules.match(/\[GeneratedRegex\(@?"((?:[^"]|"")*)"\)\]\s*private static partial Regex EmailRx\(\)/);
const validate = readFileSync(join(web, "packages/ui/src/validate.ts"), "utf8");
const client = validate.match(/export const EMAIL_PATTERN = String\.raw`([^`]*)`/);
if (!server) problems.push("IdentityRules.cs: EmailRx GeneratedRegex not found");
if (!client) problems.push("validate.ts: EMAIL_PATTERN not found");
if (server && client && server[1].replace(/""/g, '"') !== client[1]) {
  problems.push(`email regex differs: server ${server[1]} vs web ${client[1]}`);
}

function walk(dir, out) {
  for (const name of readdirSync(dir)) {
    if (name === "node_modules" || name === "dist") continue;
    const path = join(dir, name);
    if (statSync(path).isDirectory()) walk(path, out);
    else if (/\.tsx?$/.test(name)) out.push(path);
  }
  return out;
}

for (const file of walk(join(web, "apps"), [])) {
  const text = readFileSync(file, "utf8");
  if (!/\b(inviteProjectMember|bulkInvite)\(/.test(text)) continue;
  if (!/import\s*\{[^}]*\bisEmail\b[^}]*\}\s*from/.test(text)) problems.push(`${relative(web, file)}: sends an invite without importing isEmail`);
}

if (problems.length > 0) {
  for (const p of problems) console.error(`email-rule-check: ${p}`);
  process.exit(1);
}
console.log("email-rule-check: ok");

export type ProjectRole = "owner" | "admin" | "write" | "read";

export type Section = { to: string; label: string; admin?: boolean };

export const mainSections: Section[] = [
  { to: "", label: "Task" },
  { to: "prs", label: "PR" },
  { to: "insights", label: "Insights" },
  { to: "releases", label: "Release" },
  { to: "bot", label: "BOT" },
];

export const moreSections: Section[] = [
  { to: "history", label: "Lịch sử" },
  { to: "templates", label: "Template" },
  { to: "stats", label: "Thống kê" },
];

export const settings: Section = { to: "settings", label: "Cài đặt", admin: true };

export const settingsSections = ["general", "access", "fields", "workflows", "integrations", "ai", "bot", "knowledge", "mcp"] as const;

export type SettingsSection = (typeof settingsSections)[number];

export const settingsLabels: Record<SettingsSection, string> = {
  general: "Thông tin chung",
  access: "Quyền truy cập",
  fields: "Trường",
  workflows: "Workflow",
  integrations: "Jira và GitHub",
  ai: "Provider AI",
  bot: "BOT",
  knowledge: "Tri thức",
  mcp: "MCP",
};

const grants: Record<ProjectRole, string[]> = {
  owner: ["*"],
  admin: ["tasks.read", "tasks.write", "tasks.admin", "tasks.quality.read"],
  write: ["tasks.read", "tasks.write"],
  read: ["tasks.read"],
};

export function permissionsOf(role: string): string[] {
  return grants[role as ProjectRole] ?? [];
}

export function isProjectAdmin(role: string): boolean {
  return role === "owner" || role === "admin";
}

const lastKey = "copilot.task-project";

export function lastProject(): string {
  try { return localStorage.getItem(lastKey) ?? ""; } catch { return ""; }
}

export function rememberProject(id: string) {
  try { localStorage.setItem(lastKey, id); } catch { }
}

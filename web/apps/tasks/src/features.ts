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
  { to: "reports", label: "Layout báo cáo" },
  { to: "history", label: "Lịch sử" },
];

export const settings: Section = { to: "settings", label: "Cài đặt", admin: true };

export const settingsSections = ["general", "members", "access", "danger"] as const;

export type SettingsSection = (typeof settingsSections)[number];

export const settingsLabels: Record<SettingsSection, string> = {
  general: "Thông tin chung",
  members: "Thành viên",
  access: "Truy cập",
  danger: "Vùng nguy hiểm",
};

export const globalSections = ["ai", "connections", "fields", "workflows", "jira", "github", "bot", "knowledge", "mcp"] as const;

export type GlobalSection = (typeof globalSections)[number];

export const globalLabels: Record<GlobalSection, string> = {
  ai: "Provider AI",
  connections: "Kết nối",
  fields: "Trường",
  workflows: "Workflow",
  jira: "Jira",
  github: "GitHub",
  bot: "BOT",
  knowledge: "Tri thức",
  mcp: "MCP",
};

export const globalInstanceSections: readonly GlobalSection[] = ["ai", "connections"];

export const overviewSections = ["items", "members", "performance", "quality", "reports", "templates"] as const;

export type OverviewSection = (typeof overviewSections)[number];

export const overviewLabels: Record<OverviewSection, string> = {
  items: "Task",
  members: "Thành viên",
  performance: "Hiệu suất",
  quality: "Chất lượng",
  reports: "Báo cáo hợp nhất",
  templates: "Mẫu",
};

export const meSections = ["tasks", "activity", "time", "appearance", "layout", "github", "invites"] as const;

export type MeSection = (typeof meSections)[number];

export const meLabels: Record<MeSection, string> = {
  tasks: "Việc của tôi",
  activity: "Hoạt động",
  time: "Thời gian",
  appearance: "Giao diện",
  layout: "Bố cục",
  github: "Tài khoản GitHub",
  invites: "Lời mời",
};

export function isIntegrationsAdmin(me: { isInstanceAdmin: boolean; integrationsAdmin?: boolean }): boolean {
  return me.isInstanceAdmin || !!me.integrationsAdmin;
}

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

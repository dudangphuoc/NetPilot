export const sidebarWidthKey = "copilot.tasks.sidebar.width";
export const sidebarCollapsedKey = "copilot.tasks.sidebar.collapsed";
export const detailWidthKey = "copilot.tasks.detail.width";
export const moreOpenKey = "copilot.tasks.more.open";
export const roadmapNameKey = "copilot.tasks.roadmap.name.width";

export const sidebarWidth = { def: 224, min: 180, max: 400, collapsed: 56 } as const;
export const detailWidth = { def: 704, min: 320, max: 960 } as const;
export const roadmapNameWidth = { def: 256, min: 160, max: 480 } as const;

export function lastViewKey(projectId: string): string {
  return `copilot.tasks.view.${projectId}`;
}

export function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

export function readNumber(key: string, def: number, min: number, max: number): number {
  try {
    const raw = localStorage.getItem(key);
    if (raw === null) return def;
    const value = Number(raw);
    return Number.isFinite(value) ? clamp(Math.round(value), min, max) : def;
  } catch { return def; }
}

export function writeNumber(key: string, value: number) {
  try { localStorage.setItem(key, String(Math.round(value))); } catch { return; }
}

export function readBool(key: string, def: boolean): boolean {
  try {
    const raw = localStorage.getItem(key);
    return raw === "1" ? true : raw === "0" ? false : def;
  } catch { return def; }
}

export function writeBool(key: string, value: boolean) {
  try { localStorage.setItem(key, value ? "1" : "0"); } catch { return; }
}

export function startResize(event: { clientX: number; pointerId: number; currentTarget: Element; preventDefault(): void }, start: number, direction: 1 | -1, min: number, max: number, onMove: (width: number) => void, onEnd: (width: number) => void) {
  event.preventDefault();
  const target = event.currentTarget;
  const originX = event.clientX;
  let width = start;
  target.setPointerCapture(event.pointerId);
  const move = (e: Event) => {
    width = clamp(start + direction * ((e as PointerEvent).clientX - originX), min, max);
    onMove(width);
  };
  const up = () => {
    target.removeEventListener("pointermove", move);
    target.removeEventListener("pointerup", up);
    target.removeEventListener("pointercancel", up);
    onEnd(width);
  };
  target.addEventListener("pointermove", move);
  target.addEventListener("pointerup", up);
  target.addEventListener("pointercancel", up);
}

export function readString(key: string): string {
  try { return localStorage.getItem(key) ?? ""; } catch { return ""; }
}

export function writeString(key: string, value: string) {
  try { if (value) localStorage.setItem(key, value); else localStorage.removeItem(key); } catch { return; }
}

export type ProjectsLayout = "grid" | "list";

const projectsLayoutKey = "copilot.tasks.projects.layout";

export function readProjectsLayout(): ProjectsLayout {
  return readString(projectsLayoutKey) === "list" ? "list" : "grid";
}

export function writeProjectsLayout(value: ProjectsLayout) {
  writeString(projectsLayoutKey, value);
}

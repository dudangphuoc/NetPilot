export const blockTypes = ["heading", "kicker", "paragraph", "callout", "banner", "stat_line", "bullet_list", "table", "image", "attachment", "summary", "page_break"] as const;
export type BlockType = (typeof blockTypes)[number];

export const blockLabels: Record<BlockType, string> = {
  heading: "Tiêu đề",
  kicker: "Dòng dẫn",
  paragraph: "Đoạn văn",
  callout: "Khung chú ý",
  banner: "Băng rôn",
  stat_line: "Dòng số liệu",
  bullet_list: "Danh sách",
  table: "Bảng",
  image: "Ảnh",
  attachment: "Đính kèm",
  summary: "Tóm tắt AI",
  page_break: "Ngắt trang",
};

export const tones = ["info", "warning", "danger", "neutral"] as const;

export const sources = ["project", "items", "health_counts", "decisions", "commitments", "delivered", "next_commitments", "changes", "insights", "attachments", "portfolio_overview"] as const;

export const textTypes: BlockType[] = ["heading", "kicker", "paragraph", "callout", "banner", "summary"];
export const boundTypes: BlockType[] = ["bullet_list", "table", "stat_line"];

export type Binding = { source: string; filter?: string; view_id?: string; limit?: number };
export type Column = { header: string; field?: string };

export type Block = {
  id: string;
  type: BlockType;
  text?: string;
  level?: number;
  tone?: string;
  binding?: Binding;
  columns?: Column[];
  numbered?: boolean;
  rows?: string[][];
  file_id?: string;
};

export type LayoutPage = {
  size?: string;
  orientation?: string;
  margin_mm?: number;
  header?: Block[];
  footer?: Block[];
  page_numbers?: string;
  accent?: string;
};

export type ReportLang = "vi" | "en";
export const reportLangs: ReportLang[] = ["vi", "en"];
export type LayoutBody = { schema: 1; page: LayoutPage; blocks: Block[]; language?: ReportLang };

export function emptyBody(): LayoutBody {
  return { schema: 1, page: { size: "A4", orientation: "portrait", margin_mm: 16, header: [], footer: [], page_numbers: "page_x_of_y", accent: "#1f3a5f" }, blocks: [] };
}

export function parseBody(json: string): LayoutBody {
  try {
    const raw = JSON.parse(json) as Partial<LayoutBody>;
    const language = raw.language === "vi" || raw.language === "en" ? raw.language : undefined;
    return { schema: 1, page: { ...emptyBody().page, ...(raw.page ?? {}) }, blocks: Array.isArray(raw.blocks) ? raw.blocks : [], ...(language ? { language } : {}) };
  } catch {
    return emptyBody();
  }
}

export function newBlock(type: BlockType): Block {
  const id = "b-" + Math.random().toString(36).slice(2, 10);
  if (type === "heading") return { id, type, level: 2, text: "" };
  if (boundTypes.includes(type)) return { id, type, binding: { source: type === "stat_line" ? "health_counts" : "items" } };
  return { id, type, text: textTypes.includes(type) ? "" : undefined };
}

export function latestSunday(): string {
  const d = new Date();
  d.setUTCDate(d.getUTCDate() - d.getUTCDay());
  return d.toISOString().slice(0, 10);
}

const draftKey = "copilot.tasks.layout-draft";

export type LayoutDraft = { name: string; body: string; warnings: string[] };

export function writeDraft(draft: LayoutDraft) {
  try { sessionStorage.setItem(draftKey, JSON.stringify(draft)); } catch { }
}

export function readDraft(): LayoutDraft {
  try {
    const raw = sessionStorage.getItem(draftKey);
    if (raw) return JSON.parse(raw) as LayoutDraft;
  } catch { }
  return { name: "", body: JSON.stringify(emptyBody()), warnings: [] };
}

export const newLayoutId = "new";

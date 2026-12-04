import { translate, type Lang } from "@copilot/ui";

export type Tr = (text: string, vars?: Record<string, string | number>) => string;

export const reportText = (lang: Lang): Tr => (text, vars) => translate(lang, text, vars);

export const reasonLabels: Record<string, string> = {
  blocked: "Bị chặn", in_review: "Đang review", failed_qa: "QA không đạt", carried_over: "Chuyển sprint sau",
  no_release: "Chưa có release", release_draft: "Release còn nháp", released_later: "Release sau sprint",
  in_progress: "Đang làm", not_started: "Chưa bắt đầu",
};

export const riskLabels: Record<string, string> = {
  blocked: "Task bị chặn", failed_qa: "Task QA không đạt", unestimated: "Task chưa ước lượng", unassigned: "Task chưa có người làm",
  behind_schedule: "Sprint sắp hết nhưng hơn nửa số task chưa xong",
};

export const reasonTone = (reason: string): "rose" | "amber" | "sky" | "slate" =>
  reason === "blocked" || reason === "failed_qa" ? "rose" : reason === "in_review" || reason === "release_draft" ? "sky" : reason === "carried_over" ? "amber" : "slate";

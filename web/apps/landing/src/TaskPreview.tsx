import { BarChart3, Check, FileText, GitMerge, GitPullRequest, History, ListChecks, Rocket } from "lucide-react";
import { cx, t } from "@copilot/ui";

type Card = { key: string; title: string; points: number; tag?: string; open?: boolean; extra?: boolean };
type Column = { name: string; dot: string; cards: Card[] };

function columns(): Column[] {
  return [
    { name: t("Cần làm"), dot: "bg-fg-subtle", cards: [
      { key: "WEB-45", title: t("Xuất báo cáo tuần ra PDF"), points: 3 },
      { key: "WEB-47", title: t("Thêm bộ lọc theo người làm"), points: 2, extra: true },
    ] },
    { name: t("Đang làm"), dot: "bg-warning", cards: [
      { key: "WEB-42", title: t("Trang đăng nhập bằng SSO"), points: 5, tag: "PR #128", open: true },
      { key: "API-17", title: t("Giới hạn tốc độ cho webhook"), points: 3, tag: "Jira" },
    ] },
    { name: t("Xong"), dot: "bg-success", cards: [
      { key: "WEB-39", title: t("Sửa lỗi múi giờ ở lịch"), points: 1 },
      { key: "API-12", title: t("Ghi nhật ký thay đổi task"), points: 2, extra: true },
    ] },
  ];
}

export function TaskPreview() {
  const menu = [
    { icon: <ListChecks size={13} />, label: t("Task"), on: true },
    { icon: <GitPullRequest size={13} />, label: "PR" },
    { icon: <History size={13} />, label: t("Lịch sử") },
    { icon: <Rocket size={13} />, label: "Release" },
    { icon: <FileText size={13} />, label: "Template" },
    { icon: <BarChart3 size={13} />, label: t("Thống kê") },
  ];
  return (
    <div aria-hidden className="demo-window relative overflow-hidden text-left">
      <div className="flex h-10 items-center gap-2 border-b border-line px-4">
        <span className="size-2.5 rounded-full bg-line" /><span className="size-2.5 rounded-full bg-line" /><span className="size-2.5 rounded-full bg-line" />
        <span className="ml-3 truncate font-mono text-[11px] text-fg-subtle">copilot · tasks · Sprint 14</span>
      </div>
      <div className="grid md:grid-cols-[11rem_1fr] lg:grid-cols-[11rem_1fr_18rem]">
        <aside className="hidden flex-col gap-0.5 border-r border-line p-2 md:flex">
          {menu.map((m) => (
            <span key={m.label} className={cx("flex items-center gap-2 rounded-[5px] px-2 py-1.5 text-xs", m.on ? "bg-surface-2 text-fg" : "text-fg-muted")}>
              <span className="text-fg-subtle">{m.icon}</span>{m.label}
            </span>
          ))}
        </aside>
        <Board />
        <Detail />
      </div>
    </div>
  );
}

function Board() {
  return (
    <div className="min-w-0 p-4">
      <div className="flex flex-wrap items-center gap-2 text-xs">
        <span className="inline-flex h-7 items-center gap-1.5 rounded-[5px] border border-line bg-bg/50 px-2.5 font-medium text-fg">Sprint 14</span>
        <span className="text-fg-subtle">2026-12-01 → 12-14</span>
        <span className="chip"><span className="size-1.5 rounded-full bg-success" />{t("đang chạy")}</span>
      </div>
      <div className="mt-4 grid gap-3 sm:grid-cols-3" data-stagger>
        {columns().map((c) => (
          <div key={c.name} className="min-w-0 rounded-md bg-surface-2/50 p-2">
            <div className="mb-2 flex items-center gap-1.5 px-1 text-[11px] font-medium uppercase tracking-wide text-fg-muted">
              <span className={cx("size-1.5 rounded-full", c.dot)} />{c.name}<span className="ml-auto text-fg-subtle">{c.cards.length}</span>
            </div>
            <div className="space-y-2">{c.cards.map((x) => <BoardCard key={x.key} card={x} />)}</div>
          </div>
        ))}
      </div>
    </div>
  );
}

function BoardCard({ card }: { card: Card }) {
  return (
    <div className={cx("rounded-[6px] border bg-surface p-2.5", card.open ? "border-accent/60" : "border-line", card.extra && "hidden sm:block")}>
      <div className="flex items-center justify-between font-mono text-[10px] text-fg-subtle"><span>{card.key}</span><span>{card.points} SP</span></div>
      <p className="mt-1 text-[12.5px] leading-snug text-fg">{card.title}</p>
      {card.tag && <span className="chip mt-2 text-[10px]">{card.tag === "Jira" ? null : <GitPullRequest size={10} />}{card.tag}</span>}
    </div>
  );
}

function Detail() {
  return (
    <aside className="hidden flex-col gap-3 border-l border-line p-4 lg:flex">
      <div className="font-mono text-[10px] text-fg-subtle">WEB-42 · v3</div>
      <p className="-mt-1 text-sm font-medium text-fg">{t("Trang đăng nhập bằng SSO")}</p>
      <div className="rounded-md border border-line bg-bg/40 p-2.5">
        <div className="flex items-center gap-1.5 text-xs text-fg"><GitPullRequest size={13} className="text-accent" />web#128</div>
        <div className="mt-2 space-y-1 text-[11px] text-fg-muted">
          <div className="flex items-center gap-1.5"><Check size={11} className="text-success" />{t("Check đã qua")}</div>
          <div className="flex items-center gap-1.5"><Check size={11} className="text-success" />{t("Đã review qua MCP")}</div>
        </div>
        <div className="mt-2.5 flex h-7 items-center justify-center gap-1.5 rounded-[5px] bg-invert text-[11px] font-medium text-invert-fg"><GitMerge size={12} />{t("Đồng ý merge")}</div>
      </div>
      <div className="flex items-center justify-between rounded-md border border-line p-2.5 text-[11px]">
        <span className="flex items-center gap-1.5 text-fg"><Rocket size={12} className="text-accent" />v1.8</span>
        <span className="text-fg-subtle">{t("Nháp")}</span>
      </div>
    </aside>
  );
}

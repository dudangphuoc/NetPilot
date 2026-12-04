import type { ReactNode } from "react";
import { ArrowRight, Boxes, Cpu, GitBranch, KeyRound, Server } from "lucide-react";
import { t } from "@copilot/ui";
import { Card, Head } from "./Parts";

export function How() {
  const steps = [
    { title: t("Đăng nhập workspace"), text: t("Dùng tài khoản của tổ chức, hoặc tạo tài khoản mới nếu máy chủ mở đăng ký.") },
    { title: t("Nối nguồn của đội"), text: t("Tải tài liệu vào tri thức, nối Jira và GitHub, chọn model hoặc thêm key riêng.") },
    { title: t("Làm việc và theo dõi"), text: t("Hỏi trong Chat, chạy sprint trong Task, duyệt hành động và xuất báo cáo.") },
  ];
  return (
    <section id="how" className="site scroll-mt-24 py-20 md:py-24">
      <Head eyebrow={t("Cách hoạt động")} title={t("Bắt đầu trong ba bước.")} />
      <ol className="grid gap-4 md:grid-cols-3" data-stagger>
        {steps.map((s, i) => (
          <li key={s.title} className="lcard p-6">
            <span className="grid size-8 place-items-center rounded-md border border-line bg-bg font-mono text-sm text-accent">{i + 1}</span>
            <h3 className="mt-5 text-[15px] font-medium">{s.title}</h3>
            <p className="mt-2 text-sm leading-relaxed text-fg-muted">{s.text}</p>
          </li>
        ))}
      </ol>
    </section>
  );
}

export function Security() {
  return (
    <section id="security" className="site scroll-mt-24 py-20 md:py-24">
      <Head eyebrow={t("Bảo mật và tự host")} title={t("Một máy chủ của bạn, hai sản phẩm dùng chung nền.")} text={t("Chat, Task và các app qua MCP cùng đi qua một máy chủ: cùng tài khoản, cùng quy tắc, cùng nhật ký.")} />
      <div className="grid items-stretch gap-3 lg:grid-cols-[1fr_auto_1.15fr_auto_1fr]" data-stagger>
        <Tier title={t("Bạn dùng từ")} items={["Copilot Chat", "Copilot Task", "Claude Code · Codex · Antigravity (MCP)"]} />
        <Arrow />
        <Tier strong title={t("Máy chủ Copilot")} items={[t("Tài khoản và workspace"), t("Quy tắc và duyệt"), t("Nhật ký và trace")]} />
        <Arrow />
        <Tier title={t("Nối tới")} items={["PostgreSQL · pgvector", t("Model bạn chọn"), "Jira · GitHub"]} />
      </div>
      <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-4" data-stagger>
        <Card icon={<KeyRound size={18} />} title={t("Tự host")}>{t("Hội thoại, file, tri thức và task nằm trong cơ sở dữ liệu của tổ chức bạn. Nội dung chỉ đi tới model bạn chọn, và chỉ để trả lời.")}</Card>
        <Card icon={<Cpu size={18} />} title="Native AOT">{t("Máy chủ viết bằng .NET Native AOT: một file chạy, khởi động nhanh, không cần cài runtime.")}</Card>
        <Card icon={<Boxes size={18} />} title={t("Đa workspace")}>{t("Mỗi workspace có thành viên, quy tắc và tri thức riêng; từng phần của Task bật tắt theo workspace.")}</Card>
        <Card icon={<GitBranch size={18} />} title={t("Bước nào cũng có dấu vết")}>{t("Mỗi lượt chạy lưu model, công cụ, tham số, kết quả, thời gian và chi phí — để xem lại, chạy lại và chấm điểm.")}</Card>
      </div>
    </section>
  );
}

function Tier({ title, items, strong }: { title: string; items: string[]; strong?: boolean }) {
  return (
    <div className={strong ? "lcard border-accent/50 p-5" : "lcard p-5"}>
      <div className="flex items-center gap-2 text-[11px] font-medium uppercase tracking-wide text-fg-subtle">{strong && <Server size={13} className="text-accent" />}{title}</div>
      <ul className="mt-3 space-y-2">
        {items.map((x) => <li key={x} className="rounded-[5px] border border-line bg-bg/50 px-3 py-2 text-sm text-fg">{x}</li>)}
      </ul>
    </div>
  );
}

function Arrow(): ReactNode {
  return (
    <div aria-hidden className="flex items-center justify-center text-fg-subtle">
      <ArrowRight size={18} className="rotate-90 lg:rotate-0" />
    </div>
  );
}

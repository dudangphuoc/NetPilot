import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Camera, KeyRound, LogOut, Monitor, ShieldCheck, Smartphone, Sparkles, Trash2, UserRound } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Avatar, Badge, cx, ErrorBox, Field, languages, locale, RelTime, setLanguage, Sheet, t, useSession, type Lang } from "@copilot/ui";
import { MyKeys } from "./MyKeys";

type Tab = "profile" | "personal" | "security";
const zones = ["Asia/Ho_Chi_Minh", "Asia/Bangkok", "Asia/Singapore", "Asia/Tokyo", "Asia/Shanghai", "Europe/London", "Europe/Paris", "America/New_York", "America/Los_Angeles", "UTC"];

/** The signed-in user's profile (Chatbox): identity card, preferences, personal instructions for the expert,
 * password and signed-in devices, own provider keys. */
export function Profile({ onClose, onLogout }: { onClose: () => void; onLogout: () => void }) {
  const { me, workspace } = useSession();
  const [tab, setTab] = useState<Tab>("profile");
  const [keys, setKeys] = useState(false);
  const joined = me.createdAt ? new Date(Number(me.createdAt.seconds) * 1000).toLocaleDateString(locale(), { year: "numeric", month: "long" }) : "";
  const tabs: { key: Tab; label: string; icon: React.ReactNode }[] = [
    { key: "profile", label: t("Hồ sơ"), icon: <UserRound size={14} /> },
    { key: "personal", label: t("Cá nhân hoá"), icon: <Sparkles size={14} /> },
    { key: "security", label: t("Bảo mật"), icon: <ShieldCheck size={14} /> },
  ];
  return (
    <Sheet title={t("Tài khoản")} onClose={onClose}>
      <div className="mb-5 flex items-center gap-4">
        <Avatar name={me.name} id={me.userId} url={me.avatarUrl || undefined} size={64} />
        <div className="min-w-0 flex-1">
          <div className="truncate text-lg font-semibold">{me.name}</div>
          {me.jobTitle && <div className="truncate text-sm text-fg-muted">{me.jobTitle}</div>}
          <div className="truncate text-sm text-fg-muted">{me.email}</div>
          <div className="mt-1 flex flex-wrap gap-1">
            {workspace && <Badge tone="sky">{workspace.name} · {workspace.role}</Badge>}
            {me.isInstanceAdmin && <Badge tone="violet">{t("Quản trị hệ thống")}</Badge>}
            {joined && <Badge>{t("Tham gia {date}", { date: joined })}</Badge>}
          </div>
        </div>
      </div>
      <div className="mb-4 flex gap-1 rounded-lg bg-surface-2 p-1">
        {tabs.map((x) => (
          <button key={x.key} onClick={() => setTab(x.key)}
            className={cx("flex flex-1 items-center justify-center gap-1.5 rounded-md px-2 py-1.5 text-sm", tab === x.key ? "bg-surface shadow-sm" : "text-fg-muted hover:text-fg")}>
            {x.icon}{x.label}
          </button>
        ))}
      </div>
      {tab === "profile" && <ProfileForm />}
      {tab === "personal" && <PersonalForm />}
      {tab === "security" && <Security />}
      <div className="mt-6 flex gap-2 border-t border-line pt-4">
        <button className="btn-ghost flex-1" onClick={() => setKeys(true)}><KeyRound size={14} className="mr-1.5 inline" />{t("Key của tôi")}</button>
        <button className="btn-ghost flex-1 text-danger" onClick={onLogout}><LogOut size={14} className="mr-1.5 inline" />{t("Đăng xuất")}</button>
      </div>
      {keys && <MyKeys onClose={() => setKeys(false)} />}
    </Sheet>
  );
}

function useSaveProfile() {
  const { me } = useSession();
  const queries = useQueryClient();
  return useMutation({
    mutationFn: (patch: Partial<{ name: string; language: string; timezone: string; jobTitle: string; instructions: string; avatarFileId: string }>) =>
      api.identity.updateProfile({
        name: me.name, language: me.language, timezone: me.timezone, jobTitle: me.jobTitle, instructions: me.instructions,
        avatarFileId: me.avatarUrl ? me.avatarUrl.replace("/files/", "") : "", ...patch,
      }),
    onSuccess: () => queries.invalidateQueries({ queryKey: ["me"] }),
  });
}

function ProfileForm() {
  const { me, workspace } = useSession();
  const save = useSaveProfile();
  const [form, setForm] = useState({ name: me.name, jobTitle: me.jobTitle, timezone: me.timezone || "Asia/Ho_Chi_Minh", language: me.language || "vi" });
  const [uploading, setUploading] = useState<string | null>(null);
  const picker = useRef<HTMLInputElement>(null);
  const upload = async (file: File) => {
    if (!file.type.startsWith("image/") || file.size > 2 * 1024 * 1024) { setUploading(t("Chọn ảnh PNG/JPG/WebP tối đa 2 MB")); return; }
    setUploading("…");
    try {
      const r = await api.files.upload({ workspaceId: workspace?.workspaceId ?? "", name: file.name, mediaType: file.type, content: new Uint8Array(await file.arrayBuffer()) });
      await save.mutateAsync({ avatarFileId: r.file!.id });
      setUploading(null);
    } catch (e) { setUploading(errorMessage(e)); }
  };
  const dirty = form.name !== me.name || form.jobTitle !== me.jobTitle || form.timezone !== me.timezone || form.language !== me.language;
  const submit = async () => { await save.mutateAsync(form); setLanguage(form.language as Lang); };
  return (
    <div className="space-y-3">
      <ErrorBox error={save.error ? errorMessage(save.error) : uploading && uploading !== "…" ? uploading : null} />
      <div className="flex items-center gap-3">
        <Avatar name={form.name || me.name} id={me.userId} url={me.avatarUrl || undefined} size={48} />
        <input ref={picker} type="file" accept="image/png,image/jpeg,image/webp" hidden onChange={(e) => { const f = e.target.files?.[0]; if (f) void upload(f); e.target.value = ""; }} />
        <button className="btn-ghost text-sm" disabled={uploading === "…"} onClick={() => picker.current?.click()}><Camera size={14} className="mr-1.5 inline" />{t("Đổi ảnh")}</button>
        {me.avatarUrl && <button className="btn-ghost text-sm text-fg-muted" onClick={() => save.mutate({ avatarFileId: "" })}><Trash2 size={14} className="mr-1.5 inline" />{t("Bỏ ảnh")}</button>}
      </div>
      <Field label={t("Tên hiển thị")}><input className="input" value={form.name} maxLength={120} onChange={(e) => setForm({ ...form, name: e.target.value })} /></Field>
      <Field label={t("Chức danh")}><input className="input" value={form.jobTitle} maxLength={120} placeholder={t("Ví dụ: Trưởng phòng kế toán")} onChange={(e) => setForm({ ...form, jobTitle: e.target.value })} /></Field>
      <div className="grid grid-cols-2 gap-3">
        <Field label={t("Ngôn ngữ giao diện")}>
          <select className="input" value={form.language} onChange={(e) => setForm({ ...form, language: e.target.value })}>
            {languages.map((l) => <option key={l.code} value={l.code}>{l.label}</option>)}
          </select>
        </Field>
        <Field label={t("Múi giờ")}>
          <select className="input" value={form.timezone} onChange={(e) => setForm({ ...form, timezone: e.target.value })}>
            {[...new Set([form.timezone, ...zones])].map((z) => <option key={z}>{z}</option>)}
          </select>
        </Field>
      </div>
      <Field label="Email"><input className="input" value={me.email} disabled /></Field>
      <button className="btn-primary" disabled={!dirty || !form.name.trim() || save.isPending} onClick={() => void submit()}>{save.isPending ? t("Đang lưu…") : t("Lưu thay đổi")}</button>
      {save.isSuccess && !dirty && <span className="ml-3 text-sm text-success">{t("Đã lưu")}</span>}
    </div>
  );
}

function PersonalForm() {
  const { me } = useSession();
  const save = useSaveProfile();
  const [text, setText] = useState(me.instructions);
  return (
    <div className="space-y-3">
      <p className="text-sm text-fg-muted">{t("Chuyên gia của Copilot đọc phần này ở mọi cuộc trò chuyện mới: bạn là ai, bạn muốn câu trả lời thế nào.")}</p>
      <ErrorBox error={save.error ? errorMessage(save.error) : null} />
      <textarea className="input h-48 w-full" maxLength={4000} value={text} onChange={(e) => setText(e.target.value)}
        placeholder={t("Ví dụ: Tôi là kế toán ở công ty bán lẻ. Trả lời ngắn gọn, dùng bảng khi có số liệu, đơn vị tiền là VND.")} />
      <div className="flex items-center justify-between text-xs text-fg-subtle">
        <span>{t("Áp dụng cho các lượt chat mới; cuộc trò chuyện đang chạy giữ nguyên bản cũ.")}</span><span>{text.length}/4000</span>
      </div>
      <button className="btn-primary" disabled={text === me.instructions || save.isPending} onClick={() => save.mutate({ instructions: text })}>{t("Lưu hướng dẫn")}</button>
      {save.isSuccess && text === me.instructions && <span className="ml-3 text-sm text-success">{t("Đã lưu")}</span>}
    </div>
  );
}

function Security() {
  const queries = useQueryClient();
  const [pw, setPw] = useState({ current: "", next: "", again: "" });
  const change = useMutation({ mutationFn: () => api.auth.changePassword({ currentPassword: pw.current, newPassword: pw.next }), onSuccess: () => setPw({ current: "", next: "", again: "" }) });
  const devices = useQuery({ queryKey: ["my-sessions"], queryFn: () => api.identity.listMySessions({}) });
  const revoke = useMutation({ mutationFn: (id: string) => api.identity.revokeMySession({ id }), onSettled: () => queries.invalidateQueries({ queryKey: ["my-sessions"] }) });
  const mismatch = pw.again.length > 0 && pw.again !== pw.next;
  return (
    <div className="space-y-5">
      <section className="space-y-2">
        <h3 className="font-medium">{t("Đổi mật khẩu")}</h3>
        <ErrorBox error={change.error ? errorMessage(change.error) : null} />
        <Field label={t("Mật khẩu hiện tại")}><input className="input" type="password" autoComplete="current-password" value={pw.current} onChange={(e) => setPw({ ...pw, current: e.target.value })} /></Field>
        <Field label={t("Mật khẩu mới (ít nhất 10 ký tự)")}><input className="input" type="password" autoComplete="new-password" value={pw.next} onChange={(e) => setPw({ ...pw, next: e.target.value })} /></Field>
        <Field label={t("Nhập lại mật khẩu mới")}><input className="input" type="password" autoComplete="new-password" value={pw.again} onChange={(e) => setPw({ ...pw, again: e.target.value })} /></Field>
        {mismatch && <div className="text-xs text-danger">{t("Hai mật khẩu chưa khớp")}</div>}
        <button className="btn-primary" disabled={!pw.current || pw.next.length < 10 || pw.next !== pw.again || change.isPending} onClick={() => change.mutate()}>{t("Đổi mật khẩu")}</button>
        {change.isSuccess && <div className="text-sm text-success">{t("Đã đổi mật khẩu; các thiết bị khác đã bị đăng xuất.")}</div>}
      </section>
      <section className="space-y-2">
        <h3 className="font-medium">{t("Thiết bị đang đăng nhập")}</h3>
        <ErrorBox error={devices.error ? errorMessage(devices.error) : revoke.error ? errorMessage(revoke.error) : null} />
        {(devices.data?.sessions ?? []).map((s) => (
          <div key={s.id} className="flex items-center gap-3 rounded-lg border border-line p-2 text-sm">
            {/mobile|android|iphone/i.test(s.userAgent) ? <Smartphone size={18} className="text-fg-muted" /> : <Monitor size={18} className="text-fg-muted" />}
            <div className="min-w-0 flex-1">
              <div className="truncate">{device(s.userAgent)}{s.current && <Badge tone="emerald">{t("Thiết bị này")}</Badge>}</div>
              <div className="text-xs text-fg-muted">{t("Hoạt động")} <RelTime at={s.lastSeenAt} /></div>
            </div>
            {!s.current && <button className="btn-ghost px-2 py-0.5 text-xs text-danger" disabled={revoke.isPending} onClick={() => revoke.mutate(s.id)}>{t("Đăng xuất")}</button>}
          </div>
        ))}
      </section>
    </div>
  );
}

function device(ua: string): string {
  const browser = /Edg\//.test(ua) ? "Edge" : /Chrome\//.test(ua) ? "Chrome" : /Firefox\//.test(ua) ? "Firefox" : /Safari\//.test(ua) ? "Safari" : t("Trình duyệt");
  const os = /Windows/.test(ua) ? "Windows" : /Mac OS X/.test(ua) ? "macOS" : /Android/.test(ua) ? "Android" : /iPhone|iPad/.test(ua) ? "iOS" : /Linux/.test(ua) ? "Linux" : "";
  return os ? `${browser} · ${os}` : browser;
}

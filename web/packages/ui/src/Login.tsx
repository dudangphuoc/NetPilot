import { t } from "./i18n";
import { LanguageSwitch } from "./session";
import { LogoMark } from "./Logo";
import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage, errorReason } from "@copilot/client";
import { ErrorBox, Field } from "./index";
import { CheckInbox, ForgotForm, ResetForm, useVerifyLink } from "./EmailLinks";

type Mode = "login" | "register" | "forgot" | "reset" | "inbox";

type Prefill = { name: string; email: string };

export function Login({ title, allowSignup = false, prefill, projectInviteToken = "", startRegister = false, onRegistered }: {
  title: string; allowSignup?: boolean; prefill?: Prefill; projectInviteToken?: string; startRegister?: boolean; onRegistered?: () => void;
}) {
  const params = new URLSearchParams(location.search);
  const config = useQuery({ queryKey: ["auth-config"], queryFn: () => api.auth.getAuthConfig({}) });
  const fromLink = params.get("invite") ?? "";
  const resetToken = params.get("reset") ?? "";
  const byProjectInvite = projectInviteToken.length > 0;
  const wantsSignup = byProjectInvite ? startRegister : allowSignup && (params.has("signup") || fromLink.length > 0);
  const [mode, setMode] = useState<Mode>(resetToken ? "reset" : wantsSignup ? "register" : "login");
  const [form, setForm] = useState({ email: prefill?.email ?? "", name: prefill?.name ?? "", password: "", inviteCode: byProjectInvite ? "" : fromLink });
  const code = form.inviteCode.trim();
  const invite = useQuery({ queryKey: ["invite", code], queryFn: () => api.auth.getInvite({ code }), enabled: allowSignup && !byProjectInvite && code.length >= 6, retry: false });
  const verify = useVerifyLink();
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState("");
  const [unverified, setUnverified] = useState(false);
  const [blocked, setBlocked] = useState<"" | "pending" | "offboarded">("");
  const [busy, setBusy] = useState(false);
  const queries = useQueryClient();
  const set = (k: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [k]: e.target.value });
  const go = (next: Mode, message = "") => { setMode(next); setError(null); setUnverified(false); setBlocked(""); setNotice(message); };
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    setUnverified(false);
    setBlocked("");
    try {
      if (mode === "register") {
        const r = await api.auth.register({ ...form, projectInviteToken });
        if (r.pendingApproval) { go("login", t("Đã tạo tài khoản. Quản trị viên cần duyệt trước khi bạn đăng nhập được.")); return; }
        if (r.verificationRequired) { go("inbox"); return; }
        onRegistered?.();
      } else await api.auth.login({ email: form.email, password: form.password });
      await queries.invalidateQueries({ queryKey: ["me"] });
    } catch (err) {
      const reason = errorReason(err);
      if (reason === "IAM_EMAIL_UNVERIFIED") setUnverified(true);
      else if (reason === "IAM_PENDING_APPROVAL") setBlocked("pending");
      else if (reason === "IAM_ACCOUNT_OFFBOARDED") setBlocked("offboarded");
      else setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  };
  const canRegister = byProjectInvite || (allowSignup && config.data?.signupEnabled);
  const mailOn = config.data?.mailEnabled ?? false;
  if (mode === "register" && !byProjectInvite && config.data && !config.data.signupEnabled) setMode("login");
  const heading = mode === "forgot" ? t("Quên mật khẩu") : mode === "reset" ? t("Đặt mật khẩu mới") : mode === "inbox" ? t("Kiểm tra email") : title;
  return (
    <div className="flex h-full items-center justify-center p-4">
      <div className="card w-full max-w-sm space-y-3">
        <div className="flex items-center justify-between"><LogoMark size={26} /><LanguageSwitch /></div>
        <h1 className="text-lg font-semibold">{heading}</h1>
        {verify.done && <p className="rounded-lg bg-primary/10 px-3 py-2 text-sm">{t("Email đã được xác minh — hãy đăng nhập.")}</p>}
        <ErrorBox error={verify.error} />
        {notice && <p className="rounded-lg bg-primary/10 px-3 py-2 text-sm">{notice}</p>}
        {mode === "forgot" && <ForgotForm email={form.email} onBack={() => go("login")} />}
        {mode === "reset" && <ResetForm token={resetToken} onDone={(message) => go("login", message)} />}
        {mode === "inbox" && <CheckInbox email={form.email} onBack={() => go("login")} />}
        {(mode === "login" || mode === "register") && (
          <form onSubmit={submit} className="space-y-3">
            <ErrorBox error={error} />
            {unverified && <CheckInbox email={form.email} />}
            {blocked === "pending" && <p className="rounded-lg bg-amber-100 px-3 py-2 text-sm text-amber-800">{t("Tài khoản đang chờ quản trị viên duyệt. Bạn đăng nhập được sau khi được duyệt.")}</p>}
            {blocked === "offboarded" && <p className="rounded-lg bg-rose-50 px-3 py-2 text-sm text-rose-700">{t("Tài khoản này đã được đánh dấu đã nghỉ và không đăng nhập được nữa.")}</p>}
            {wantsSignup && !byProjectInvite && config.data && !config.data.signupEnabled && <p className="text-sm text-fg-muted">{t("Máy chủ này chưa mở đăng ký. Hãy nhờ quản trị viên tạo tài khoản cho bạn.")}</p>}
            {code.length >= 6 && invite.data && <p className="rounded-lg bg-primary/10 px-3 py-2 text-sm">{t("Bạn được mời vào workspace {name} với vai trò {role}.", { name: invite.data.workspaceName, role: invite.data.role })}</p>}
            {code.length >= 6 && invite.isError && <p className="text-sm text-danger">{t("Mã mời không đúng, đã hết hạn hoặc đã dùng hết.")}</p>}
            {mode === "register" && <Field label={t("Tên hiển thị")}><input className="input" autoComplete="name" value={form.name} onChange={set("name")} required /></Field>}
            <Field label="Email"><input className="input" type="email" autoComplete="username" value={form.email} onChange={set("email")} required readOnly={mode === "register" && byProjectInvite} /></Field>
            <Field label={mode === "register" ? t("Mật khẩu (≥ 10 ký tự)") : t("Mật khẩu")}>
              <input className="input" type="password" autoComplete={mode === "register" ? "new-password" : "current-password"} value={form.password} onChange={set("password")} required minLength={mode === "register" ? 10 : undefined} />
            </Field>
            {mode === "login" && mailOn && <button type="button" className="text-sm text-primary" onClick={() => go("forgot")}>{t("Quên mật khẩu?")}</button>}
            {mode === "register" && !byProjectInvite && <Field label={t("Mã mời (nếu có)")}><input className="input mono" value={form.inviteCode} onChange={set("inviteCode")} placeholder={t("Bỏ trống để tạo workspace riêng")} /></Field>}
            <button className="btn-primary w-full" disabled={busy}>{busy ? t("Đang xử lý…") : mode === "register" ? t("Tạo tài khoản") : t("Đăng nhập")}</button>
            {canRegister && (
              <button type="button" className="w-full text-center text-sm text-primary" onClick={() => go(mode === "login" ? "register" : "login")}>
                {mode === "login" ? t("Chưa có tài khoản? Tạo tài khoản") : t("Đã có tài khoản? Đăng nhập")}
              </button>
            )}
          </form>
        )}
      </div>
    </div>
  );
}

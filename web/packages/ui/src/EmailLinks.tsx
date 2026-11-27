import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { t } from "./i18n";
import { ErrorBox, Field } from "./index";

/** Removes one-time link parameters (?verify=, ?reset=) from the address bar once they are used (C-46). */
export function dropParam(name: string) {
  const url = new URL(location.href);
  if (!url.searchParams.has(name)) return;
  url.searchParams.delete(name);
  history.replaceState(null, "", url.pathname + url.search + url.hash);
}

/** Opens a ?verify= link from the sign-up mail; the result is shown above the sign-in form. */
export function useVerifyLink() {
  const token = new URLSearchParams(location.search).get("verify") ?? "";
  const q = useQuery({ queryKey: ["verify-email", token], queryFn: () => api.auth.verifyEmail({ token }), enabled: token.length > 0, retry: false, staleTime: Infinity });
  useEffect(() => { if (q.isSuccess || q.isError) dropParam("verify"); }, [q.isSuccess, q.isError]);
  return { done: q.isSuccess, error: q.isError ? errorMessage(q.error) : null };
}

/** "Forgot password": asks for the email and mails a reset link (same answer for unknown addresses). */
export function ForgotForm({ email: initial, onBack }: { email: string; onBack: () => void }) {
  const [email, setEmail] = useState(initial);
  const [state, setState] = useState<{ busy: boolean; sent: boolean; error: string | null }>({ busy: false, sent: false, error: null });
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setState({ busy: true, sent: false, error: null });
    try { await api.auth.requestPasswordReset({ email }); setState({ busy: false, sent: true, error: null }); }
    catch (err) { setState({ busy: false, sent: false, error: errorMessage(err) }); }
  };
  return (
    <form onSubmit={submit} className="space-y-3">
      <p className="text-sm text-fg-muted">{t("Nhập email của tài khoản, chúng tôi sẽ gửi link đặt mật khẩu mới (hiệu lực 1 giờ).")}</p>
      <ErrorBox error={state.error} />
      {state.sent ? <p className="rounded-lg bg-primary/10 px-3 py-2 text-sm">{t("Nếu email này có tài khoản, link đặt lại mật khẩu đã được gửi. Hãy xem cả thư mục Spam.")}</p> : <>
        <Field label="Email"><input className="input" type="email" autoComplete="username" value={email} onChange={(e) => setEmail(e.target.value)} required /></Field>
        <button className="btn-primary w-full" disabled={state.busy}>{state.busy ? t("Đang xử lý…") : t("Gửi link đặt lại")}</button>
      </>}
      <button type="button" className="w-full text-center text-sm text-primary" onClick={onBack}>{t("Quay lại đăng nhập")}</button>
    </form>
  );
}

/** New password from a ?reset= link; every session of the account is signed out. */
export function ResetForm({ token, onDone }: { token: string; onDone: (notice: string) => void }) {
  const [form, setForm] = useState({ password: "", confirm: "" });
  const [state, setState] = useState<{ busy: boolean; error: string | null }>({ busy: false, error: null });
  const mismatch = form.confirm.length > 0 && form.confirm !== form.password;
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (mismatch) return;
    setState({ busy: true, error: null });
    try {
      await api.auth.resetPassword({ token, newPassword: form.password });
      dropParam("reset");
      onDone(t("Đã đặt mật khẩu mới — hãy đăng nhập."));
    } catch (err) { setState({ busy: false, error: errorMessage(err) }); }
  };
  return (
    <form onSubmit={submit} className="space-y-3">
      <p className="text-sm text-fg-muted">{t("Đặt mật khẩu mới cho tài khoản. Mọi thiết bị đang đăng nhập sẽ bị đăng xuất.")}</p>
      <ErrorBox error={state.error} />
      <Field label={t("Mật khẩu mới (≥ 10 ký tự)")}><input className="input" type="password" autoComplete="new-password" minLength={10} required value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} /></Field>
      <Field label={t("Nhập lại mật khẩu mới")}><input className="input" type="password" autoComplete="new-password" required value={form.confirm} onChange={(e) => setForm({ ...form, confirm: e.target.value })} /></Field>
      {mismatch && <p className="text-sm text-danger">{t("Hai mật khẩu chưa khớp.")}</p>}
      <button className="btn-primary w-full" disabled={state.busy || mismatch}>{state.busy ? t("Đang xử lý…") : t("Lưu mật khẩu mới")}</button>
      <button type="button" className="w-full text-center text-sm text-primary" onClick={() => { dropParam("reset"); onDone(""); }}>{t("Quay lại đăng nhập")}</button>
    </form>
  );
}

/** After sign-up (or a sign-in refused as unverified): tells where the link went and can mail it again. */
export function CheckInbox({ email, onBack }: { email: string; onBack?: () => void }) {
  const [state, setState] = useState<{ busy: boolean; again: boolean; error: string | null }>({ busy: false, again: false, error: null });
  const resend = async () => {
    setState({ busy: true, again: false, error: null });
    try { await api.auth.resendVerification({ email }); setState({ busy: false, again: true, error: null }); }
    catch (err) { setState({ busy: false, again: false, error: errorMessage(err) }); }
  };
  return (
    <div className="space-y-3">
      <p className="rounded-lg bg-primary/10 px-3 py-2 text-sm">{t("Chúng tôi đã gửi link xác minh tới {email}. Mở link trong thư (xem cả thư mục Spam) rồi đăng nhập.", { email })}</p>
      <ErrorBox error={state.error} />
      {state.again && <p className="text-sm text-fg-muted">{t("Đã gửi lại. Mỗi lần gửi cách nhau ít nhất 2 phút.")}</p>}
      <button type="button" className="btn-ghost w-full" disabled={state.busy} onClick={() => void resend()}>{t("Gửi lại email xác minh")}</button>
      {onBack && <button type="button" className="w-full text-center text-sm text-primary" onClick={onBack}>{t("Quay lại đăng nhập")}</button>}
    </div>
  );
}

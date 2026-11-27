import { t } from "./i18n";
import { LanguageSwitch } from "./session";
import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, Field } from "./index";

/** Sign in, or create an account (own workspace) when the server allows self sign-up. */
export function Login({ title, allowSignup = false }: { title: string; allowSignup?: boolean }) {
  const config = useQuery({ queryKey: ["auth-config"], queryFn: () => api.auth.getAuthConfig({}), enabled: allowSignup });
  const wantsSignup = allowSignup && new URLSearchParams(location.search).has("signup");
  const [mode, setMode] = useState<"login" | "register">(wantsSignup ? "register" : "login");
  const [form, setForm] = useState({ email: "", name: "", password: "" });
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const queries = useQueryClient();
  const set = (k: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [k]: e.target.value });
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      if (mode === "register") await api.auth.register(form);
      else await api.auth.login({ email: form.email, password: form.password });
      await queries.invalidateQueries({ queryKey: ["me"] });
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  };
  const canRegister = allowSignup && config.data?.signupEnabled;
  if (mode === "register" && config.data && !config.data.signupEnabled) setMode("login");
  return (
    <div className="flex h-full items-center justify-center p-4">
      <form onSubmit={submit} className="card w-full max-w-sm space-y-3">
        <div className="flex items-center justify-between"><h1 className="text-lg font-semibold">{title}</h1><LanguageSwitch /></div>
        <ErrorBox error={error} />
        {wantsSignup && config.data && !config.data.signupEnabled && <p className="text-sm text-fg-muted">{t("Máy chủ này chưa mở đăng ký. Hãy nhờ quản trị viên tạo tài khoản cho bạn.")}</p>}
        {mode === "register" && <Field label={t("Tên hiển thị")}><input className="input" autoComplete="name" value={form.name} onChange={set("name")} required /></Field>}
        <Field label="Email"><input className="input" type="email" autoComplete="username" value={form.email} onChange={set("email")} required /></Field>
        <Field label={mode === "register" ? t("Mật khẩu (≥ 10 ký tự)") : t("Mật khẩu")}>
          <input className="input" type="password" autoComplete={mode === "register" ? "new-password" : "current-password"} value={form.password} onChange={set("password")} required minLength={mode === "register" ? 10 : undefined} />
        </Field>
        <button className="btn-primary w-full" disabled={busy}>{busy ? t("Đang xử lý…") : mode === "register" ? t("Tạo tài khoản") : t("Đăng nhập")}</button>
        {canRegister && (
          <button type="button" className="w-full text-center text-sm text-primary" onClick={() => { setMode(mode === "login" ? "register" : "login"); setError(null); }}>
            {mode === "login" ? t("Chưa có tài khoản? Tạo tài khoản") : t("Đã có tài khoản? Đăng nhập")}
          </button>
        )}
      </form>
    </div>
  );
}

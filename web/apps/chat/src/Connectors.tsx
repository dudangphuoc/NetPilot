import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ExternalLink, Github } from "lucide-react";
import { api, errorMessage, LoginStatus, type StartGitHubLoginResponse } from "@copilot/client";
import { Badge, ErrorBox, t } from "@copilot/ui";

/** Providers whose subscription sign-in may not be used by a third-party server (C-36): they get an API key instead. */
const keyOnly = [
  { name: "Claude", preset: "Anthropic", why: () => t("Anthropic không cho dùng đăng nhập gói Pro/Max ngoài Claude Code và claude.ai.") },
  { name: "Antigravity / Gemini", preset: "Google Gemini (AI Studio)", why: () => t("Google khoá tài khoản dùng đăng nhập Antigravity qua công cụ bên thứ ba.") },
  { name: "Codex / ChatGPT", preset: "OpenAI", why: () => t("OpenAI chỉ cho đăng nhập ChatGPT trong ứng dụng chạy trên máy bạn.") },
];

/** Account connectors (C-36): GitHub Copilot signs in with GitHub's device flow and uses the user's own plan; the other
 * providers point to an API key. onUseKey picks the matching provider in the key form below. */
export function Connectors({ onUseKey }: { onUseKey: (preset: string) => void }) {
  const queries = useQueryClient();
  const list = useQuery({ queryKey: ["connectors"], queryFn: () => api.providers.listConnectors({}) });
  const [login, setLogin] = useState<StartGitHubLoginResponse | null>(null);
  const [status, setStatus] = useState<LoginStatus | null>(null);
  const refresh = () => { for (const key of ["connectors", "connections", "my-models"]) void queries.invalidateQueries({ queryKey: [key] }); };
  const start = useMutation({ mutationFn: () => api.providers.startGitHubLogin({}), onSuccess: (r) => { setLogin(r); setStatus(LoginStatus.PENDING); } });
  const remove = useMutation({ mutationFn: (id: string) => api.providers.deleteConnection({ connectionId: id }), onSettled: refresh });
  const poll = useMutation({ mutationFn: (id: string) => api.providers.pollGitHubLogin({ loginId: id }) });
  useEffect(() => {
    if (!login || status !== LoginStatus.PENDING) return;
    const timer = setInterval(() => poll.mutate(login.loginId, {
      onSuccess: (r) => { if (r.status !== LoginStatus.PENDING) { setStatus(r.status); if (r.status === LoginStatus.CONNECTED) { setLogin(null); refresh(); } } },
    }), Math.max(login.intervalSeconds, 2) * 1000);
    return () => clearInterval(timer);
  }, [login, status]);
  const github = list.data?.connectors.find((c) => c.kind === "github_copilot");
  const err = start.error ?? poll.error ?? remove.error ?? list.error;
  return (
    <div className="space-y-2">
      <div className="font-medium">{t("Kết nối tài khoản")}</div>
      <ErrorBox error={err ? errorMessage(err) : null} />
      <div className="rounded-lg border border-line p-2">
        <div className="flex items-center gap-2">
          <Github size={16} />
          <span className="flex-1 font-medium">GitHub Copilot</span>
          {github?.connectionId ? <Badge tone="emerald">{github.account}</Badge> : <Badge>{t("chưa kết nối")}</Badge>}
        </div>
        <p className="mt-1 text-xs text-fg-muted">{t("Dùng gói GitHub Copilot của chính bạn (kể cả bản Free) thay cho API key; chỉ bạn dùng được kết nối này.")}</p>
        {github && !github.available && <p className="mt-1 text-xs text-fg-subtle">{t("Máy chủ này chưa bật connector (quản trị viên cần đăng ký GitHub App).")}</p>}
        {login && status === LoginStatus.PENDING && (
          <div className="mt-2 space-y-1 rounded-md bg-surface-2 p-2">
            <div className="text-xs text-fg-muted">{t("Mở trang GitHub và nhập mã:")}</div>
            <div className="mono text-lg font-semibold tracking-widest">{login.userCode}</div>
            <a className="inline-flex items-center gap-1 text-xs text-accent underline" href={login.verificationUri} target="_blank" rel="noreferrer">
              {login.verificationUri} <ExternalLink size={12} />
            </a>
            <div className="text-xs text-fg-subtle">{t("Đang chờ bạn xác nhận trên GitHub…")}</div>
          </div>
        )}
        {status === LoginStatus.EXPIRED && <div className="mt-1 text-xs text-danger">{t("Mã đã hết hạn, hãy thử lại.")}</div>}
        {status === LoginStatus.DENIED && <div className="mt-1 text-xs text-danger">{t("Bạn đã từ chối trên GitHub.")}</div>}
        {github?.available && (
          <div className="mt-2 flex gap-2">
            <button className="btn-primary px-2 py-0.5 text-xs" disabled={start.isPending || status === LoginStatus.PENDING} onClick={() => start.mutate()}>
              {github.connectionId ? t("Kết nối lại") : t("Kết nối GitHub Copilot")}
            </button>
            {github.connectionId && (
              <button className="btn-ghost px-2 py-0.5 text-xs text-danger" onClick={() => confirm(t("Ngắt kết nối GitHub Copilot?")) && remove.mutate(github.connectionId)}>
                {t("Ngắt kết nối")}
              </button>
            )}
          </div>
        )}
      </div>
      {keyOnly.map((k) => (
        <div key={k.name} className="rounded-lg border border-line p-2">
          <div className="flex items-center gap-2">
            <span className="flex-1 font-medium">{k.name}</span>
            <button className="btn-ghost px-2 py-0.5 text-xs" onClick={() => onUseKey(k.preset)}>{t("Thêm API key")}</button>
          </div>
          <p className="mt-1 text-xs text-fg-muted">{k.why()} {t("Dùng API key để không bị khoá tài khoản.")}</p>
        </div>
      ))}
    </div>
  );
}

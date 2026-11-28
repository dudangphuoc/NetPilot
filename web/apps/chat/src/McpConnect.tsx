import { useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Plug, ShieldCheck } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { ErrorBox, LogoMark, t as tr, useSession } from "@copilot/ui";

/** MCP-07: OAuth consent. /oauth/authorize hands the request here; the signed-in user picks the workspace and allows
 * or denies, then the browser goes back to the app (Claude Desktop…) with a one-time code. */
export function McpConnect() {
  const q = new URLSearchParams(location.search);
  const req = { clientId: q.get("client_id") ?? "", redirectUri: q.get("redirect_uri") ?? "", codeChallenge: q.get("code_challenge") ?? "", state: q.get("state") ?? "" };
  const { me, workspace } = useSession();
  const [ws, setWs] = useState(workspace?.workspaceId ?? "");
  const client = useQuery({ queryKey: ["mcp-client", req.clientId], queryFn: () => api.identity.getMcpClient({ clientId: req.clientId }), retry: false });
  const decide = useMutation({
    mutationFn: (allow: boolean) => api.identity.authorizeMcpClient({ ...req, workspaceId: ws, allow }),
    onSuccess: (r) => { location.href = r.redirectUrl; },
  });
  const name = client.data?.name ?? "…";
  const host = (() => { try { return new URL(req.redirectUri).host; } catch { return req.redirectUri; } })();
  return (
    <div className="grid min-h-full place-items-center p-4">
      <div className="w-full max-w-md space-y-5 rounded-xl border border-line bg-surface p-6 shadow-xl">
        <div className="flex items-center justify-center gap-3 text-primary">
          <span className="grid size-11 place-items-center rounded-lg bg-primary/15"><Plug size={20} /></span>
          <span className="h-px w-8 bg-line" />
          <span className="grid size-11 place-items-center rounded-lg border border-line bg-surface-2 text-fg"><LogoMark size={22} /></span>
        </div>
        <div className="text-center">
          <h1 className="text-lg font-semibold">{tr("{app} muốn dùng Copilot thay bạn", { app: name })}</h1>
          <p className="mt-1 text-sm text-fg-muted">{tr("Đăng nhập là {email}", { email: me.email })}</p>
        </div>
        <ErrorBox error={client.error ? errorMessage(client.error) : decide.error ? errorMessage(decide.error) : null} />
        <ul className="space-y-2 text-sm text-fg-muted">
          <li className="flex gap-2"><ShieldCheck size={16} className="mt-0.5 shrink-0 text-primary" />{tr("Gọi công cụ và tri thức của workspace đã chọn, theo đúng quy tắc và duyệt của workspace.")}</li>
          <li className="flex gap-2"><ShieldCheck size={16} className="mt-0.5 shrink-0 text-primary" />{tr("Mọi lời gọi được ghi lại; thu hồi bất cứ lúc nào ở Key của tôi.")}</li>
        </ul>
        {me.workspaces.length > 0 && (
          <label className="block space-y-1 text-sm">
            <span className="text-fg-muted">Workspace</span>
            <select className="input" value={ws} onChange={(e) => setWs(e.target.value)}>
              {me.workspaces.map((w) => <option key={w.workspaceId} value={w.workspaceId}>{w.name}</option>)}
            </select>
          </label>
        )}
        <div className="text-xs text-fg-subtle">{tr("Sau khi cho phép, trình duyệt quay về {host}.", { host })}</div>
        <div className="flex gap-2">
          <button className="btn-ghost flex-1 justify-center" disabled={decide.isPending || !client.data} onClick={() => decide.mutate(false)}>{tr("Từ chối")}</button>
          <button className="btn-primary flex-1 justify-center" disabled={decide.isPending || !client.data} onClick={() => decide.mutate(true)}>{tr("Cho phép")}</button>
        </div>
      </div>
    </div>
  );
}

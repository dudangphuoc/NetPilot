import { Card, t, useGitHubSettings, useGitHubStatus, useWorkspaceId } from "@copilot/ui";

function WebhookUrl({ url }: { url: string }) {
  return (
    <div className="mb-3 flex flex-wrap items-center gap-2 text-sm">
      <span className="text-fg-muted">{t("Webhook URL")}</span>
      <code className="input mono w-auto min-w-0 flex-1 select-all break-all text-xs">{url}</code>
      <button className="btn-ghost" onClick={() => void navigator.clipboard.writeText(url)}>{t("Chép")}</button>
    </div>
  );
}

export function SettingsWebhookGuide() {
  const ws = useWorkspaceId();
  const settings = useGitHubSettings();
  const app = useGitHubStatus();
  const tokenMode = settings.data?.settings?.mode === "token";
  const appHook = app.data?.webhookPath ? `${location.origin}${app.data.webhookPath}` : `${location.origin}/api/webhooks/github/app/${ws}`;
  return (
    <Card title={t("Đăng ký webhook")}>
      <div className="space-y-4">
        <section>
          <div className="mb-1 text-sm font-medium">{t("Đăng ký webhook Jira")}</div>
          <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
            <li>{t("Lưu kết nối kèm một webhook secret ngẫu nhiên (ít nhất 16 ký tự).")}</li>
            <li>{t("Trên Jira: Settings → System → WebHooks → Create a WebHook; dán Webhook URL của kết nối ở trên và cùng secret đó.")}</li>
            <li>{t("Chọn sự kiện Issue: created, updated, deleted; có thể giới hạn bằng JQL giống kết nối.")}</li>
            <li>{t("Webhook chỉ cập nhật issue đã nhập; issue mới vào qua lượt nhập theo lịch hoặc nút Chạy nhập ngay.")}</li>
          </ol>
        </section>
        {tokenMode && (
          <section>
            <div className="mb-1 text-sm font-medium">{t("Tạo token và webhook")}</div>
            <WebhookUrl url={`${location.origin}/hooks/github?workspace=${ws}`} />
            <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
              <li>{t("Trên GitHub: Settings → Developer settings → Personal access tokens → Fine-grained tokens → Generate new token (hoặc token classic ghp_… có quyền repo).")}</li>
              <li>{t("Chọn chủ sở hữu là tổ chức chứa repo, chỉ chọn các repo cần gắn.")}</li>
              <li>{t("Quyền repo: Pull requests đọc và ghi, Contents đọc và ghi, Checks chỉ đọc, Metadata chỉ đọc.")}</li>
              <li>{t("Dán token và một webhook secret ngẫu nhiên (ít nhất 16 ký tự) ở mục Cách kết nối GitHub, bấm Lưu rồi Thử kết nối.")}</li>
              <li>{t("Ở mỗi repo: Settings → Webhooks → Add webhook, dán Webhook URL ở trên, Content type application/json, cùng webhook secret; sự kiện Pull requests, Pull request reviews, Check suites.")}</li>
              <li>{t("Gắn từng repo owner/repo ở mục trên. Merge và review đăng lên GitHub chạy dưới tài khoản chủ token.")}</li>
            </ol>
          </section>
        )}
        {!tokenMode && (
          <section>
            <div className="mb-1 text-sm font-medium">{t("Tạo GitHub App cho project")}</div>
            <WebhookUrl url={appHook} />
            <ol className="list-decimal space-y-1 pl-5 text-sm text-fg-muted">
              <li>{t("Trên GitHub: Settings → Developer settings → GitHub Apps → New GitHub App; Webhook URL là địa chỉ ở trên, kèm một webhook secret ngẫu nhiên (ít nhất 16 ký tự).")}</li>
              <li>{t("Quyền repo: Pull requests đọc và ghi, Contents đọc và ghi, Checks chỉ đọc, Metadata chỉ đọc; sự kiện Pull request, Pull request review, Check suite. Bật Device flow.")}</li>
              <li>{t("Tạo private key, rồi dán App ID, Client ID, private key và webhook secret ở mục GitHub App của project.")}</li>
              <li>{t("Install App vào tổ chức và chọn các repo được phép; chỉ gắn được repo nằm trong installation.")}</li>
              <li>{t("Nối GitHub ở mục Repo GitHub của project, chọn installation và gắn từng repo owner/repo.")}</li>
            </ol>
          </section>
        )}
      </div>
    </Card>
  );
}

import type { ReactNode } from "react";
import { Copy } from "lucide-react";
import type { KnowledgeConnector } from "@copilot/client";
import { Sheet, t } from "@copilot/ui";

function Value({ label, value }: { label: string; value: string }) {
  return (
    <div className="space-y-1">
      <div className="text-xs text-fg-muted">{label}</div>
      <div className="flex min-w-0 items-center gap-2">
        <code className="input mono min-w-0 flex-1 select-all break-all">{value}</code>
        <button className="btn-ghost shrink-0 px-2" aria-label={t("Chép")} onClick={() => void navigator.clipboard?.writeText(value)}><Copy size={14} /></button>
      </div>
    </div>
  );
}

function Step({ n, children }: { n: number; children: ReactNode }) {
  return <li className="flex gap-2"><span className="shrink-0 tabular-nums text-fg-subtle">{n}.</span><div className="min-w-0 flex-1 break-words">{children}</div></li>;
}

export function ConnectorPushHelp({ connector, onClose }: { connector: KnowledgeConnector; onClose: () => void }) {
  return (
    <Sheet title={t("Đẩy tài liệu vào {name}", { name: connector.name })} onClose={onClose}>
      <div className="space-y-4 text-sm">
        <Value label={t("Id connector")} value={connector.id} />
        <Value label={t("Id workspace")} value={connector.workspaceId} />
        <ol className="space-y-2">
          <Step n={1}>{t("Tạo API key gắn workspace này ở trang Thành viên & key (API key của tôi). Key chỉ hiện một lần.")}</Step>
          <Step n={2}>{t("Gọi gRPC hoặc gRPC-Web với header Authorization: Bearer <key>.")}</Step>
          <Step n={3}>
            <div>{t("Thêm hoặc thay một tài liệu:")}</div>
            <code className="mono block break-all text-xs">copilot.v1.KnowledgeService/UpsertDocument</code>
            <div className="text-xs text-fg-muted">{t("Trường: workspace_id, connector_id, external_id (id ổn định của tài liệu ở hệ thống của bạn), version, name (tên tệp có đuôi), media_type (tuỳ chọn), content (tối đa 25 MB).")}</div>
            <div className="text-xs text-fg-muted">{t("Kết quả: added, updated hoặc unchanged. Cùng version hoặc cùng nội dung thì không nhúng lại.")}</div>
          </Step>
          <Step n={4}>
            <div>{t("Xoá một tài liệu:")}</div>
            <code className="mono block break-all text-xs">copilot.v1.KnowledgeService/DeleteDocument</code>
            <div className="text-xs text-fg-muted">{t("Trường: workspace_id, connector_id, external_id.")}</div>
          </Step>
        </ol>
        <p className="text-xs text-fg-muted">{t("Lỗi KNOWLEDGE_SOURCE_BUSY: tài liệu đang được xử lý, thử lại sau. Người gọi cần cùng quyền như khi quản lý connector này.")}</p>
      </div>
    </Sheet>
  );
}

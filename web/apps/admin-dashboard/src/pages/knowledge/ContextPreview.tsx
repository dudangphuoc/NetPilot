import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage } from "@copilot/client";
import { Badge, Card, Empty, ErrorBox, Field, t, useWorkspaceId } from "@copilot/ui";
import { serverNamePattern } from "./ContextFormat";

export function ContextPreview() {
  const ws = useWorkspaceId();
  const [question, setQuestion] = useState("");
  const [servers, setServers] = useState("");
  const names = servers.split(/[\s,]+/).map((x) => x.trim()).filter(Boolean);
  const serversOk = names.every((x) => serverNamePattern.test(x));
  const preview = useMutation({ mutationFn: () => api.context.previewContext({ workspaceId: ws, question: question.trim(), mcpServers: names }) });
  const r = preview.data;
  return (
    <Card title={t("Xem trước")}>
      <form className="space-y-3" onSubmit={(e) => { e.preventDefault(); if (serversOk) preview.mutate(); }}>
        <Field label={t("Câu hỏi")}><input className="input" value={question} onChange={(e) => setQuestion(e.target.value)} placeholder={t("Ví dụ: viết plan cho tính năng mới")} /></Field>
        <Field label={t("MCP server có tool được nạp (tuỳ chọn)")}><input className="input mono" value={servers} onChange={(e) => setServers(e.target.value)} placeholder="github, docs" /></Field>
        {!serversOk && <p className="-mt-2 text-xs text-danger">{t("Tên server chỉ gồm chữ thường, số và dấu gạch ngang; tối đa 24 ký tự.")}</p>}
        <div className="flex flex-wrap items-center gap-2">
          <button className="btn-primary" disabled={!serversOk || preview.isPending}>{preview.isPending ? t("Đang dựng…") : t("Xem trước")}</button>
          <span className="text-xs text-fg-muted">{t("Xem trước tính là một lần dùng các item được đưa vào.")}</span>
        </div>
      </form>
      <div className="mt-3 space-y-2">
        <ErrorBox error={preview.error ? errorMessage(preview.error) : null} />
        {r && (
          <>
            <div className="flex flex-wrap items-center gap-1.5 text-xs text-fg-muted">
              <Badge tone="sky">{t("≈ {n} token", { n: r.tokens })}</Badge>
              {r.attached.map((a) => <Badge key={a}>{a}</Badge>)}
            </div>
            {r.text ? <pre className="max-h-96 overflow-auto whitespace-pre-wrap break-words rounded-md bg-surface-2 p-2 text-xs mono">{r.text}</pre>
              : <Empty>{t("Không có ngữ cảnh nào được nạp.")}</Empty>}
          </>
        )}
      </div>
    </Card>
  );
}

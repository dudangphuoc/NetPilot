import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { api, errorMessage, type HandoverUserWorkResponse } from "@copilot/client";
import { ErrorBox, Field, Sheet, t } from "@copilot/ui";

type Person = { id: string; name: string };

export function HandoverSheet({ from, people, projectIds, onClose, onDone }: {
  from: Person; people: Person[]; projectIds: string[]; onClose: () => void; onDone: (r: HandoverUserWorkResponse) => void;
}) {
  const [to, setTo] = useState("");
  const [moveItems, setMoveItems] = useState(true);
  const [moveOwner, setMoveOwner] = useState(false);
  const handover = useMutation({
    mutationFn: () => api.tasksAccess.handoverUserWork({ fromUserId: from.id, toUserId: to, projectIds, moveItems, moveOwner }),
    onSuccess: (r) => { onDone(r); onClose(); },
  });
  const footer = <>
    <button className="btn-ghost" onClick={onClose}>{t("Huỷ")}</button>
    <button className="btn-primary" disabled={!to || handover.isPending} onClick={() => handover.mutate()}>{t("Bàn giao")}</button>
  </>;
  return (
    <Sheet title={t("Bàn giao")} subtitle={from.name} onClose={onClose} footer={footer}>
      <div className="flex flex-col gap-4 text-sm">
        <ErrorBox error={handover.error ? errorMessage(handover.error) : null} />
        <Field label={t("Người nhận")}>
          <select className="input" value={to} onChange={(e) => setTo(e.target.value)}>
            <option value="">—</option>
            {people.filter((p) => p.id !== from.id).map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </Field>
        <div className="text-fg-muted">{projectIds.length ? t("{n} project đã chọn", { n: projectIds.length }) : t("Mọi project bạn quản trị")}</div>
        <label className="flex items-center gap-2"><input type="checkbox" checked={moveItems} onChange={(e) => setMoveItems(e.target.checked)} />{t("Chuyển task đang mở")}</label>
        <label className="flex items-center gap-2"><input type="checkbox" checked={moveOwner} onChange={(e) => setMoveOwner(e.target.checked)} />{t("Chuyển quyền chủ sở hữu")}</label>
      </div>
    </Sheet>
  );
}

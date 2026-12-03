import { Field, t } from "@copilot/ui";
import { useViews } from "../taskData";
import { blockLabels, blockTypes, boundTypes, sources, textTypes, tones, type Binding, type Block, type BlockType } from "./layoutTypes";

const columnsText = (b: Block) => (b.columns ?? []).map((c) => (c.field ? `${c.header}|${c.field}` : c.header)).join("\n");

const parseColumns = (text: string) => text.split("\n").map((l) => l.trim()).filter(Boolean).map((l) => {
  const [header, field] = l.split("|").map((s) => s.trim());
  return field ? { header, field } : { header };
});

export function LayoutBlockForm({ projectId, block, onChange }: { projectId: string; block: Block; onChange: (b: Block) => void }) {
  const { views } = useViews(projectId);
  const patch = (p: Partial<Block>) => onChange({ ...block, ...p });
  const bind = (p: Partial<Binding>) => patch({ binding: { source: block.binding?.source ?? "items", ...block.binding, ...p } });
  const bound = boundTypes.includes(block.type) || !!block.binding;
  return (
    <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
      <Field label={t("Loại")}>
        <select className="input" value={block.type} onChange={(e) => patch({ type: e.target.value as BlockType })}>
          {blockTypes.map((k) => <option key={k} value={k}>{t(blockLabels[k])}</option>)}
        </select>
      </Field>
      {block.type === "heading" ? (
        <Field label={t("Cấp")}>
          <select className="input" value={block.level ?? 2} onChange={(e) => patch({ level: Number(e.target.value) })}>
            {[1, 2, 3].map((n) => <option key={n} value={n}>{n}</option>)}
          </select>
        </Field>
      ) : (block.type === "callout" || block.type === "banner") ? (
        <Field label={t("Sắc thái")}>
          <select className="input" value={block.tone ?? "info"} onChange={(e) => patch({ tone: e.target.value })}>
            {tones.map((k) => <option key={k} value={k}>{k}</option>)}
          </select>
        </Field>
      ) : <div />}
      {textTypes.includes(block.type) && (
        <div className="sm:col-span-2">
          <Field label={t("Nội dung")}>
            <textarea className="input min-h-20" value={block.text ?? ""} onChange={(e) => patch({ text: e.target.value })} />
          </Field>
        </div>
      )}
      {(block.type === "heading" || block.type === "bullet_list") && (
        <label className="flex items-center gap-2 text-sm sm:col-span-2">
          <input type="checkbox" checked={!!block.numbered} onChange={(e) => patch({ numbered: e.target.checked })} />{t("Đánh số")}
        </label>
      )}
      {bound && <>
        <Field label={t("Nguồn dữ liệu")}>
          <select className="input" value={block.binding?.source ?? "items"} onChange={(e) => bind({ source: e.target.value })}>
            {sources.map((s) => <option key={s} value={s}>{s}</option>)}
          </select>
        </Field>
        <Field label={t("View")}>
          <select className="input" value={block.binding?.view_id ?? ""} onChange={(e) => bind({ view_id: e.target.value || undefined })} disabled={!projectId}>
            <option value="">{t("Không")}</option>
            {views.map((v) => <option key={v.id} value={v.id}>{v.name}</option>)}
          </select>
        </Field>
        <Field label={t("Lọc")}>
          <input className="input" value={block.binding?.filter ?? ""} onChange={(e) => bind({ filter: e.target.value || undefined })} />
        </Field>
        <Field label={t("Giới hạn")}>
          <input className="input" type="number" min={1} value={block.binding?.limit ?? ""} onChange={(e) => bind({ limit: e.target.value ? Number(e.target.value) : undefined })} />
        </Field>
      </>}
      {block.type === "table" && (
        <div className="sm:col-span-2">
          <Field label={t("Cột (mỗi dòng: Tiêu đề|Trường)")}>
            <textarea className="input mono min-h-20" defaultValue={columnsText(block)} onBlur={(e) => patch({ columns: parseColumns(e.target.value) })} />
          </Field>
        </div>
      )}
      {(block.type === "image" || block.type === "attachment") && (
        <div className="sm:col-span-2">
          <Field label={t("File ID")}>
            <input className="input mono" value={block.file_id ?? ""} onChange={(e) => patch({ file_id: e.target.value || undefined })} />
          </Field>
        </div>
      )}
    </div>
  );
}

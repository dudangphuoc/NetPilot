import { useEffect, useState } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowDown, ArrowUp, Plus, Save, Trash2 } from "lucide-react";
import { api, errorMessage } from "@copilot/client";
import { Card, ErrorBox, Field, PageHeader, RelTime, Skeleton, t, useCan, useSession, useWorkspaceId } from "@copilot/ui";

type Section = { title: string; body: string };
type Form = {
  assistantName: string; creatorName: string; creatorTitle: string; about: string;
  websiteUrl: string; repoUrl: string; contactEmail: string; showOnLanding: boolean; sections: Section[];
};
const empty: Form = { assistantName: "", creatorName: "", creatorTitle: "", about: "", websiteUrl: "", repoUrl: "", contactEmail: "", showOnLanding: false, sections: [] };

/** C-48: who the assistant is and who made it, per workspace. The expert answers "who are you / who made you" from
 * this profile and from instance-wide knowledge; the main workspace's profile can also be shown on the landing page. */
export function AssistantProfile() {
  const ws = useWorkspaceId();
  const can = useCan();
  const { workspace, me } = useSession();
  const queries = useQueryClient();
  const profile = useQuery({ queryKey: ["workspace-profile", ws], queryFn: () => api.identity.getWorkspaceProfile({ workspaceId: ws }), enabled: !!ws });
  const [form, setForm] = useState<Form>(empty);
  useEffect(() => {
    const p = profile.data?.profile;
    setForm(p ? { assistantName: p.assistantName, creatorName: p.creatorName, creatorTitle: p.creatorTitle, about: p.about, websiteUrl: p.websiteUrl,
      repoUrl: p.repoUrl, contactEmail: p.contactEmail, showOnLanding: p.showOnLanding, sections: p.sections.map((s) => ({ title: s.title, body: s.body })) } : empty);
  }, [profile.data]);
  const save = useMutation({
    mutationFn: () => api.identity.updateWorkspaceProfile({ profile: { workspaceId: ws, ...form } }),
    onSuccess: () => queries.invalidateQueries({ queryKey: ["workspace-profile", ws] }),
  });
  const readOnly = !can("workspace.manage");
  const set = <K extends keyof Form>(k: K, v: Form[K]) => setForm((f) => ({ ...f, [k]: v }));
  const setSection = (i: number, s: Partial<Section>) => set("sections", form.sections.map((x, j) => (j === i ? { ...x, ...s } : x)));
  const move = (i: number, d: number) => {
    const next = [...form.sections];
    [next[i], next[i + d]] = [next[i + d], next[i]];
    set("sections", next);
  };
  const isMain = workspace?.slug === "main";
  return (
    <>
      <PageHeader title={t("Hồ sơ trợ lý")} actions={!readOnly && <button className="btn-primary" disabled={save.isPending} onClick={() => save.mutate()}><Save size={14} /> {t("Lưu")}</button>}>
        {t("Trợ lý dùng hồ sơ này để trả lời “bạn là ai”, “ai tạo ra bạn”. Tài liệu chi tiết hơn: nạp vào Tri thức → Toàn hệ thống.")}
        {profile.data?.profile?.updatedAt && <span className="ml-2 text-fg-subtle">· {t("Cập nhật")} <RelTime at={profile.data.profile.updatedAt} /></span>}
      </PageHeader>
      <ErrorBox error={profile.error ? errorMessage(profile.error) : save.error ? errorMessage(save.error) : null} />
      {save.isSuccess && !save.isPending && <p className="mb-3 text-sm text-success">{t("Đã lưu.")}</p>}
      {profile.isLoading ? <Skeleton rows={6} /> : (
        <fieldset disabled={readOnly} className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
          <Card title={t("Trợ lý và người làm ra")}>
            <div className="space-y-3">
              <Field label={t("Tên trợ lý (để trống: Copilot)")}><input className="input" maxLength={80} value={form.assistantName} onChange={(e) => set("assistantName", e.target.value)} /></Field>
              <Field label={t("Người làm ra")}><input className="input" maxLength={120} value={form.creatorName} onChange={(e) => set("creatorName", e.target.value)} /></Field>
              <Field label={t("Vai trò, chức danh")}><input className="input" maxLength={160} value={form.creatorTitle} onChange={(e) => set("creatorTitle", e.target.value)} /></Field>
              <Field label={t("Giới thiệu (Markdown)")}>
                <textarea className="input min-h-40" maxLength={8000} value={form.about} onChange={(e) => set("about", e.target.value)} />
              </Field>
            </div>
          </Card>
          <Card title={t("Liên kết")}>
            <div className="space-y-3">
              <Field label="Website"><input className="input" type="url" placeholder="https://" value={form.websiteUrl} onChange={(e) => set("websiteUrl", e.target.value)} /></Field>
              <Field label={t("Mã nguồn / dự án")}><input className="input" type="url" placeholder="https://github.com/…" value={form.repoUrl} onChange={(e) => set("repoUrl", e.target.value)} /></Field>
              <Field label={t("Email liên hệ")}><input className="input" type="email" value={form.contactEmail} onChange={(e) => set("contactEmail", e.target.value)} /></Field>
              <label className={`flex items-start gap-2 text-sm ${isMain ? "" : "opacity-50"}`}>
                <input type="checkbox" className="mt-0.5" disabled={!isMain} checked={form.showOnLanding && isMain} onChange={(e) => set("showOnLanding", e.target.checked)} />
                <span>{t("Hiện trên trang giới thiệu")}<span className="block text-xs text-fg-muted">{isMain ? t("Mục “Người làm ra Copilot” ở trang chủ.") : t("Chỉ workspace main hiện được trên trang giới thiệu.")}</span></span>
              </label>
              {me.isInstanceAdmin && <Link to="/knowledge" className="block text-xs text-primary hover:underline">{t("Nạp tài liệu về bạn vào Tri thức → Toàn hệ thống")}</Link>}
            </div>
          </Card>
          <Card title={t("Các mục")} className="lg:col-span-2"
            actions={!readOnly && form.sections.length < 20 && <button className="btn-ghost" onClick={() => set("sections", [...form.sections, { title: "", body: "" }])}><Plus size={14} /> {t("Thêm mục")}</button>}>
            {form.sections.length === 0 ? <p className="text-sm text-fg-muted">{t("Chưa có mục nào — ví dụ: Dự án, Kinh nghiệm, Liên hệ.")}</p> : (
              <div className="space-y-3">
                {form.sections.map((s, i) => (
                  <div key={i} className="rounded-md border border-line p-3">
                    <div className="flex gap-2">
                      <input className="input" placeholder={t("Tiêu đề mục")} maxLength={120} value={s.title} onChange={(e) => setSection(i, { title: e.target.value })} />
                      <button className="btn-ghost px-2" disabled={i === 0} onClick={() => move(i, -1)} aria-label={t("Lên")}><ArrowUp size={14} /></button>
                      <button className="btn-ghost px-2" disabled={i === form.sections.length - 1} onClick={() => move(i, 1)} aria-label={t("Xuống")}><ArrowDown size={14} /></button>
                      <button className="btn-ghost px-2 text-danger" onClick={() => set("sections", form.sections.filter((_, j) => j !== i))} aria-label={t("Xoá")}><Trash2 size={14} /></button>
                    </div>
                    <textarea className="input mt-2 min-h-24" placeholder={t("Nội dung (Markdown)")} maxLength={4000} value={s.body} onChange={(e) => setSection(i, { body: e.target.value })} />
                  </div>
                ))}
              </div>
            )}
          </Card>
        </fieldset>
      )}
    </>
  );
}

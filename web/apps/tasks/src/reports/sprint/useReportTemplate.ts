import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { t } from "@copilot/ui";
import { builtinConfig, isKind, kindLabels, parseConfig, type ReportConfig, type TemplateKind } from "./sprintTypes";

export type LoadedTemplate = { id: string; kind: TemplateKind; name: string; config: ReportConfig; builtin: boolean };

export function useReportTemplates() {
  return useQuery({ queryKey: ["report-templates"], queryFn: () => api.tasksReports.listReportTemplates({}) });
}

export function useLoadedTemplate(ref: string): { template: LoadedTemplate | null; loading: boolean; error: unknown } {
  const list = useReportTemplates();
  if (isKind(ref)) return { template: { id: ref, kind: ref, name: t(kindLabels[ref]), config: builtinConfig(ref), builtin: true }, loading: false, error: null };
  const row = list.data?.templates.find((x) => x.id === ref);
  if (!row) return { template: null, loading: list.isLoading, error: list.error };
  const kind = isKind(row.kind) ? row.kind : "sprint";
  return { template: { id: row.id, kind, name: row.name, config: parseConfig(kind, row.configJson), builtin: false }, loading: false, error: null };
}

export function useSaveTemplate() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (v: { id: string; kind: TemplateKind; name: string; config: ReportConfig }) =>
      api.tasksReports.saveReportTemplate({ id: v.id, kind: v.kind, name: v.name, configJson: JSON.stringify(v.config) }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["report-templates"] }),
  });
}

export function useDeleteReportTemplate() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.tasksReports.deleteReportTemplate({ id }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["report-templates"] }),
  });
}

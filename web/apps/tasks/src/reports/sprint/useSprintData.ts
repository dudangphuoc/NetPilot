import { useMemo } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { fromResponse } from "./sprintModel";
import { sampleData } from "./sprintSample";
import type { SprintData, SprintItem } from "./sprintTypes";

export function useSprintData(projectId: string, sprintId: string, sample: boolean) {
  const qc = useQueryClient();
  const key = ["sprint-report", projectId, sprintId];
  const live = useQuery({
    queryKey: key,
    queryFn: async () => fromResponse(await api.tasksReports.getSprintReport({ projectId, sprintId })),
    enabled: !!projectId,
    refetchInterval: 30000,
  });
  const fake = useMemo(() => sampleData(), []);
  const empty = !live.data || live.data.items.length === 0;
  const useSample = sample || !projectId || (!live.isLoading && empty);
  const data: SprintData | undefined = useSample ? { ...fake, sprints: live.data?.sprints.length ? live.data.sprints : fake.sprints } : live.data;
  const refresh = () => void qc.invalidateQueries({ queryKey: ["sprint-report", projectId] });
  const note = useMutation({ mutationFn: (v: { item: SprintItem; note: string }) => api.tasksReports.setTaskReleaseNote({ itemId: v.item.id, note: v.note }), onSuccess: refresh });
  const goal = useMutation({
    mutationFn: (g: string) => api.tasksReports.setSprintGoal({ projectId, sprintId: live.data?.sprint?.id ?? "", goal: g }),
    onSuccess: refresh,
  });
  const snapshot = useMutation({
    mutationFn: () => api.tasksReports.snapshotSprintReport({ projectId, sprintId: live.data?.sprint?.id ?? "" }),
    onSuccess: () => void qc.invalidateQueries({ queryKey: ["report-snapshots", projectId] }),
  });
  return { data, live, isSample: useSample, forcedSample: !sample && useSample, note, goal, snapshot };
}

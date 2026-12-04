import { useQuery } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { Badge, t } from "@copilot/ui";

export function useOffboarded(): (userId: string) => boolean {
  const people = useQuery({
    queryKey: ["offboarded-people"],
    queryFn: () => api.tasksAccess.listOffboardedPeople({}),
    staleTime: 300_000,
  });
  const ids = new Set((people.data?.people ?? []).map((p) => p.userId));
  return (userId) => ids.has(userId);
}

export function OffboardedBadge({ userId }: { userId: string }) {
  const offboarded = useOffboarded();
  return offboarded(userId) ? <Badge>{t("đã nghỉ")}</Badge> : null;
}

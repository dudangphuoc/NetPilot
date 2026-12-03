import { useProject } from "./ProjectScope";
import { permissionsOf } from "./features";

export function useProjectCan(): (permission: string) => boolean {
  const perms = permissionsOf(useProject().myRole);
  return (p) => perms.some((x) => x === p || x === "*");
}

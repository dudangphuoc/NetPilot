import { useQuery } from "@tanstack/react-query";
import { api } from "@copilot/client";
import { t } from "@copilot/ui";

/** The role catalogue (C-42 matrix): built-in owner/admin/developer/member plus roles instance admins add. */
export function useRoles() {
  return useQuery({ queryKey: ["role-matrix"], queryFn: () => api.identity.getRoleMatrix({}), staleTime: 30_000 });
}

/** What each permission lets a person do, in plain words. */
export function permissionLabel(p: string): { title: string; text: string } {
  switch (p) {
    case "workspace.read": return { title: t("Dùng workspace"), text: t("Chat, hội thoại và tài liệu của chính mình, xem agent / tool / model") };
    case "dashboard.open": return { title: t("Vào Admin Dashboard"), text: t("Mở Admin Dashboard của workspace (cần thêm cờ cho phép của tài khoản)") };
    case "run.read": return { title: t("Xem mọi hội thoại"), text: t("Sessions, trace, phản hồi của mọi người trong workspace") };
    case "run.read.dev": return { title: t("Xem run môi trường dev"), text: t("Run Playground, eval, môi trường dev của mọi người") };
    case "usage.read": return { title: t("Xem usage cả workspace"), text: t("Token, chi phí theo người và agent; thiếu quyền này chỉ thấy của mình") };
    case "agent.write": return { title: t("Dựng agent"), text: t("Agents, templates, Playground, Evals, Decision") };
    case "tool.write": return { title: t("Quản lý tool"), text: t("Thêm / gỡ MCP server, thử tool") };
    case "knowledge.manage": return { title: t("Quản lý tri thức chung"), text: t("Nạp, xử lý lại, xoá tài liệu dùng chung; xem đồ thị") };
    case "provider.write": return { title: t("Provider & key workspace"), text: t("Key model của workspace, chính sách BYOK") };
    case "gov.write": return { title: t("Quy tắc & sự cố"), text: t("Policies, kill-switch, audit") };
    case "gov.approve": return { title: t("Duyệt thay người khác"), text: t("Hàng đợi duyệt, dừng / chạy tiếp run của người khác") };
    case "workspace.manage": return { title: t("Cấu hình workspace"), text: t("Môi trường dev/prod, hạ tầng, dòng dữ liệu") };
    case "member.manage": return { title: t("Quản lý thành viên"), text: t("Thêm, đổi vai trò, gỡ thành viên; mã mời (vai trò owner cần owner)") };
    case "embed.manage": return { title: t("Embed key"), text: t("Key nhúng widget chat vào website") };
    case "workspace.admin": return { title: t("Đổi tên / slug workspace"), text: t("Đổi tên, slug (địa chỉ) của workspace") };
    default: return { title: p, text: "" };
  }
}

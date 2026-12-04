import { setReasonTranslator } from "@copilot/client";
import { t } from "./i18n";

const texts: Record<string, () => string> = {
  IAM_INVALID_CREDENTIALS: () => t("Email hoặc mật khẩu không đúng."),
  IAM_EMAIL_TAKEN: () => t("Email này đã có tài khoản — hãy đăng nhập."),
  IAM_SIGNUP_DISABLED: () => t("Máy chủ này chưa mở đăng ký. Hãy nhờ quản trị viên tạo tài khoản cho bạn."),
  IAM_ACCOUNT_LOCKED: () => t("Tài khoản tạm khoá do đăng nhập sai nhiều lần — thử lại sau."),
  AUTH_RATE_LIMITED: () => t("Bạn thử quá nhiều lần — đợi một lúc rồi thử lại."),
  IAM_UNAUTHENTICATED: () => t("Phiên đăng nhập đã hết — hãy đăng nhập lại."),
  IAM_PERMISSION_DENIED: () => t("Bạn không có quyền làm việc này trong workspace."),
  FILE_NOT_FOUND: () => t("Không tìm thấy tệp (đã xoá hoặc không thuộc về bạn)."),
  FILE_TOO_MANY: () => t("Tối đa 20 tệp cho một tin nhắn."),
  THREAD_NOT_FOUND: () => t("Không tìm thấy hội thoại."),
  IAM_USER_HAS_DATA: () => t("Người này đã có hội thoại, run hoặc file nên không xoá được — hãy khoá tài khoản."),
  IAM_OWNER_ONLY: () => t("Chỉ owner mới gán, đổi hoặc gỡ vai trò owner."),
  IAM_LAST_OWNER: () => t("Workspace phải còn ít nhất một owner."),
  IAM_INVITE_INVALID: () => t("Mã mời không đúng, đã hết hạn hoặc đã dùng hết."),
  IAM_ROLE_IN_USE: () => t("Chỉ xoá được vai trò không ai đang giữ và không có mã mời còn hiệu lực."),
  IAM_SELF_CHANGE: () => t("Bạn không thể khoá, xoá hay bỏ quyền quản trị của chính mình."),
  IAM_EMAIL_UNVERIFIED: () => t("Email chưa được xác minh — mở link trong thư chúng tôi đã gửi."),
  IAM_TOKEN_INVALID: () => t("Link không đúng, đã hết hạn hoặc đã dùng rồi — hãy yêu cầu link mới."),
  IAM_PENDING_APPROVAL: () => t("Tài khoản đang chờ quản trị viên duyệt. Bạn đăng nhập được sau khi được duyệt."),
  IAM_ACCOUNT_OFFBOARDED: () => t("Tài khoản này đã được đánh dấu đã nghỉ và không đăng nhập được nữa."),
  IAM_OFFBOARD_OWNER_REQUIRED: () => t("Chọn chủ sở hữu mới cho mọi project người này đang sở hữu."),
  TASKS_PROJECT_INVITE_REQUIRED: () => t("Người này chưa là thành viên. Hãy gửi lời mời."),
  TASKS_INVITE_EMAIL_MISMATCH: () => t("Lời mời gửi cho email khác với tài khoản đang đăng nhập."),
  TASKS_INVITE_EXPIRED: () => t("Lời mời đã hết hạn. Nhờ người mời gửi lại."),
  TASKS_INTEGRATIONS_ADMIN: () => t("Chỉ quản trị hệ thống hoặc quản trị tích hợp mới làm được việc này."),
  TASKS_AI_INSTANCE_ONLY: () => t("Project chỉ dùng kết nối AI chung quản lý ở Admin Dashboard."),
  IAM_MAIL_DISABLED: () => t("Máy chủ này chưa cấu hình gửi email."),
};

setReasonTranslator((reason) => texts[reason]?.());

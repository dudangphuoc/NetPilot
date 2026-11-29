import { t } from "@copilot/ui";

export function evalFailure(code: string): string {
  const i = code.indexOf(": ");
  const kind = i < 0 ? code : code.slice(0, i);
  const value = i < 0 ? "" : code.slice(i + 2);
  switch (kind) {
    case "missing": return t("thiếu \"{value}\"", { value });
    case "forbidden": return t("không được có \"{value}\"", { value });
    case "tool-not-called": return t("không gọi tool {value}", { value });
    case "tool-not-needed": return t("gọi tool không cần: {value}", { value });
    case "args-missing": {
      const j = value.indexOf(": ");
      return j < 0 ? code : t("tham số {tool} thiếu \"{wants}\"", { tool: value.slice(0, j), wants: value.slice(j + 2) });
    }
    case "empty-answer": return t("câu trả lời rỗng");
    default: return code;
  }
}

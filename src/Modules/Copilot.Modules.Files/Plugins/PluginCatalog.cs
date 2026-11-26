using Copilot.Harness;

namespace Copilot.Modules.Files.Plugins;

/// <summary>The plugins this module contributes to the dynamic expert (C-28).</summary>
public static class PluginCatalog
{
    public static readonly ToolPlugin Files = new("files", "Đọc & xử lý file",
        "Read attached files (PDF, Word, Excel, PowerPoint, CSV, HTML, text), preview tables, unzip archives, convert spreadsheets.",
        ["file_*"], ["file", "tệp", "đính kèm", "📎", "pdf", "docx", "word", "excel", "xlsx", "csv", "zip", "giải nén", "đọc", "bảng", "pptx", "tài liệu"]);

    public static readonly ToolPlugin Reports = new("reports", "Tạo report & file",
        "Create reports and documents (docx, pdf, xlsx, html, md) and charts (png) the user can download.",
        ["report_*", "chart_*"], ["report", "báo cáo", "tạo file", "xuất", "export", "biểu đồ", "chart", "docx", "pdf", "excel", "tổng hợp"]);

    public static readonly ToolPlugin Vision = new("vision", "Xử lý ảnh",
        "Understand images: describe, answer questions, read text (OCR), detect objects with bounding boxes.",
        ["vision_*"], ["ảnh", "hình", "image", "photo", "picture", "ocr", "detect", "nhận diện", "phát hiện", "png", "jpg", "jpeg", "chụp"]);
}

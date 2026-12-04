using System.Globalization;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutLabels(string Language, string None, string Image, string Attachment, string DefaultStat, string Health, string Count,
    string Status, string Key, string Title, string Change, string Name, string SummaryFormat, string LlmLanguage)
{
    public static readonly LayoutLabels English = new(ReportLanguage.English, "None", "Image", "Attachment",
        "On track {{counts.on_track}} · At risk {{counts.at_risk}} · Late {{counts.late}} · Needs update {{counts.needs_update}} · Decisions {{counts.decisions}}",
        "Health", "Count", "Status", "Key", "Title", "Change", "Name",
        "{0} on track, {1} at risk, {2} late, {3} need an update; {4} delivered and {5} decisions needed this period.", "English");

    public static readonly LayoutLabels Vietnamese = new(ReportLanguage.Vietnamese, "Không có", "Ảnh", "Đính kèm",
        "Đúng tiến độ {{counts.on_track}} · Có rủi ro {{counts.at_risk}} · Trễ {{counts.late}} · Cần cập nhật {{counts.needs_update}} · Cần quyết định {{counts.decisions}}",
        "Sức khoẻ", "Số lượng", "Trạng thái", "Mã", "Tiêu đề", "Thay đổi", "Tên",
        "{0} đúng tiến độ, {1} có rủi ro, {2} trễ, {3} cần cập nhật; {4} đã bàn giao và {5} việc cần quyết định trong kỳ này.", "Vietnamese");

    public static LayoutLabels For(string language) => language == ReportLanguage.Vietnamese ? Vietnamese : English;

    public string Summary(int onTrack, int atRisk, int late, int needsUpdate, int delivered, int decisions) =>
        string.Format(CultureInfo.InvariantCulture, SummaryFormat, onTrack, atRisk, late, needsUpdate, delivered, decisions);
}

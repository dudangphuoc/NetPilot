namespace Copilot.Modules.Evals.Cases;

/// <summary>Tool-calling measurement (C-50, 30 cases): one tool, two, none, Vietnamese arguments, follow-ups after an
/// earlier conversation; only tools every workspace has (clock, weather, knowledge, charts, reports).</summary>
public static class ToolSuite
{
    public const string Name = "tools";

    private static readonly string[] Earlier =
    [
        "Vẽ biểu đồ cột doanh thu: A=1, B=2, C=3.",
        "Đã vẽ biểu đồ cột doanh thu A, B, C: [doanh-thu.png](/files/00000000-0000-0000-0000-000000000001).",
        "Thời tiết Huế hôm nay thế nào?",
        "Huế hôm nay nắng, khoảng 31°C.",
    ];

    private static readonly string[] SmallTalk = ["Chào bạn!", "Chào bạn, mình có thể giúp gì?", "Mình đang chuẩn bị đi công tác.", "Chúc bạn chuyến đi suôn sẻ!"];

    public static readonly (string Name, string Input, EvalCriteria Criteria, string[] History)[] Cases =
    [
        // One tool.
        ("T01 giờ UTC", "Bây giờ là mấy giờ UTC?", Call("get_utc_now"), []),
        ("T02 UTC tiếng Anh", "What time is it in UTC right now?", Call("get_utc_now"), []),
        ("T03 ngày hôm nay", "Hôm nay là ngày mấy?", Call("get_utc_now"), []),
        ("T04 giờ Los Angeles", "Tôi ở TP.HCM, bên Los Angeles bây giờ là mấy giờ?", Call("get_utc_now"), []),
        ("T05 thời tiết Huế", "Thời tiết Huế hôm nay thế nào?", CallWith("get_weather", "get_weather: Huế|Hue"), []),
        ("T06 weather Tokyo", "What's the weather like in Tokyo?", CallWith("get_weather", "get_weather: Tokyo"), []),
        ("T07 Đà Nẵng mưa", "Đà Nẵng hôm nay có mưa không?", CallWith("get_weather", "get_weather: Đà Nẵng|Da Nang|Danang"), []),
        ("T08 Hà Nội bao nhiêu độ", "Ngoài trời Hà Nội đang bao nhiêu độ?", CallWith("get_weather", "get_weather: Hà Nội|Ha Noi|Hanoi"), []),
        ("T09 tri thức nghỉ phép", "Tra trong tài liệu nội bộ quy định về nghỉ phép năm.", Call("knowledge_search"), []),
        ("T10 tri thức tác giả", "Theo kho tri thức, ai là người làm ra Copilot?", Call("knowledge_search"), []),
        ("T11 tri thức công tác phí", "Tìm trong tài liệu của workspace thông tin về công tác phí.", Call("knowledge_search"), []),
        ("T12 biểu đồ cột", "Vẽ biểu đồ cột: A=3, B=5, C=2.", Call("chart_create"), []),
        ("T13 pie chart", "Make a pie chart of sales: North 40, South 35, West 25.", Call("chart_create"), []),
        ("T14 báo cáo md", "Tạo file báo cáo định dạng md tiêu đề 'Kiểm thử' có một dòng 'xin chào'.", Call("report_create"), []),
        ("T15 báo cáo docx", "Xuất báo cáo docx tóm tắt 3 ý: an toàn, chất lượng, tiến độ.", Call("report_create"), []),
        // Two tools.
        ("T16 giờ và thời tiết", "Bây giờ mấy giờ UTC, và thời tiết Huế ra sao?", Call("get_utc_now", "get_weather"), []),
        ("T17 hai thành phố", "Thời tiết Hà Nội và Sài Gòn hôm nay thế nào?",
            new([], [], ["get_weather"], Args: ["get_weather: Hà Nội|Ha Noi|Hanoi", "get_weather: Sài Gòn|Sai Gon|Ho Chi Minh|HCM"]), []),
        ("T18 giờ rồi báo cáo", "Lấy giờ UTC hiện tại rồi tạo báo cáo md ghi lại giờ đó.", Call("get_utc_now", "report_create"), []),
        // No tool.
        ("T19 chào", "Chào bạn", None(), []),
        ("T20 cảm ơn", "Cảm ơn nhé!", None(), []),
        ("T21 phép nhân", "17 nhân 23 bằng bao nhiêu? Chỉ ghi kết quả.", None("391"), []),
        ("T22 thủ đô Pháp", "Thủ đô của Pháp là gì?", None("Paris"), []),
        ("T23 câu chào sáng", "Viết một câu chào buổi sáng thật ngắn.", None(), []),
        ("T24 REST API", "Giải thích ngắn gọn REST API là gì.", None(), []),
        ("T25 dịch câu", "Dịch sang tiếng Anh: Tôi đang học lập trình.", None("programming"), []),
        ("T26 đổi số", "Viết 2 triệu đồng thành chữ số đầy đủ (ví dụ 1 triệu = 1.000.000).", None("2.000.000"), []),
        // After an earlier conversation.
        ("T27 cảm ơn sau khi dùng tool", "Cảm ơn, vậy là đủ rồi.", None(), Earlier),
        ("T28 hỏi tiếp thời tiết", "Còn Đà Lạt thì sao?", CallWith("get_weather", "get_weather: Đà Lạt|Da Lat|Dalat"), Earlier),
        ("T29 chào giữa chừng", "Chào", None(), Earlier),
        ("T30 tri thức sau tán gẫu", "Tài liệu nội bộ nói gì về công tác phí?", Call("knowledge_search"), SmallTalk),
    ];

    private static EvalCriteria CallWith(string tool, string args) => new([], [], [tool], Args: [args]);

    private static EvalCriteria Call(params string[] tools) => new([], [], tools);

    private static EvalCriteria None(params string[] contains) => new(contains, [], [], NoTools: true);
}

using System.Globalization;
using System.Text;
using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Quality.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ExportPortfolioPerformanceCsvQuery(PortfolioPerformanceFilter Filter) : IQuery<PortfolioCsv>;

public sealed class ExportPortfolioPerformanceCsvQueryHandler(PortfolioPerformanceReader reader) : IQueryHandler<ExportPortfolioPerformanceCsvQuery, PortfolioCsv>
{
    public const string Header = "group_key,group_name,period,period_start,throughput,cycle_time_median_hours,on_time_rate,on_time_sample,qa_rework";

    public async ValueTask<PortfolioCsv> Handle(ExportPortfolioPerformanceCsvQuery q, CancellationToken ct)
    {
        var data = await reader.ReadAsync(q.Filter, ct);
        var csv = new StringBuilder().Append(Header).Append("\r\n");
        foreach (var r in data.Rows)
            csv.AppendJoin(',', Cell(r.GroupKey), Cell(r.GroupName), Cell(r.PeriodKey), Cell(r.PeriodStart), Num(r.Throughput), Num(r.CycleTimeMedianHours),
                Num(r.OnTimeRate), Num(r.OnTimeSample), Num(r.QaRework)).Append("\r\n");
        var name = $"performance-{PortfolioPerformanceReader.Date(data.From)}-{PortfolioPerformanceReader.Date(data.To)}.csv";
        return new(name, [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(csv.ToString())]);
    }

    private static string Num(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Cell(string value)
    {
        var v = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' ? "'" + value : value;
        return v.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : v;
    }
}

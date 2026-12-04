namespace Copilot.Modules.Tasks.Quality.Portfolio;

internal sealed class PortfolioBucket(string name, string start)
{
    public string Name { get; } = name;
    public string Start { get; } = start;
    public int Throughput { get; set; }
    public int Rework { get; set; }
    public int OnTime { get; set; }
    public int OnTimeSample { get; set; }
    public List<double> CycleHours { get; } = [];
}

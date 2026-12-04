using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Tasks.GitHub;

public sealed record GitHubAppOptions(Uri ApiUrl, Uri BaseUrl, TimeSpan PollEvery)
{
    public const int DefaultPollMinutes = 2;

    public int PollMinutes => (int)PollEvery.TotalMinutes;

    public static GitHubAppOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection("TasksGitHub");
        return new(new Uri(section["ApiUrl"] ?? "https://api.github.com/"), new Uri(section["BaseUrl"] ?? "https://github.com/"),
            TimeSpan.FromMinutes(int.TryParse(section["PollMinutes"], out var minutes) && minutes > 0 ? minutes : DefaultPollMinutes));
    }
}

using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Tasks.GitHub;

public sealed record GitHubAppOptions(string AppId, string ClientId, Uri ApiUrl, Uri BaseUrl, TimeSpan PollEvery)
{
    public bool Available => AppId.Length > 0 && ClientId.Length > 0;

    public static GitHubAppOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection("TasksGitHub");
        return new(section["AppId"] ?? "", section["ClientId"] ?? "", new Uri(section["ApiUrl"] ?? "https://api.github.com/"),
            new Uri(section["BaseUrl"] ?? "https://github.com/"),
            TimeSpan.FromMinutes(int.TryParse(section["PollMinutes"], out var minutes) && minutes > 0 ? minutes : 5));
    }
}

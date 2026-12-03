namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioGitHubPersonRow(Guid ProjectId, Guid PersonId, Guid? UserId, string DisplayName, string GithubLogin);

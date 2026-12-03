using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Prs;

public sealed record TaskPrDetail(PrRow Pr, IReadOnlyList<GitHubFile> Files, bool FilesTruncated, string Diff, bool DiffTruncated, IReadOnlyList<ReviewRow> Reviews);

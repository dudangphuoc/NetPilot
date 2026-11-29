using Copilot.CodeGate.Comments;

namespace Copilot.CodeGate.Rules;

public static class CommentRules
{
    public static IEnumerable<Finding> Check(RepoFiles repo) =>
        CommentScanner.Scan(repo).Select(c => new Finding("CPCODE001", $"{c.File}:{c.Line}", $"{c.File}:{c.Line}", $"comment on {c.Symbol}; code carries no comments, knowledge goes to cookbook/"));
}

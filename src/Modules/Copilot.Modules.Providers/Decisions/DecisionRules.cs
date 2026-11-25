using Copilot.Harness;
using Copilot.Modules.Providers.Runtime;

namespace Copilot.Modules.Providers.Decisions;

/// <summary>TypeSafe schema limits: choice 1–255 options, score 1–10 levels, unique ids.</summary>
public static class DecisionRules
{
    public static void Validate(DecisionRequest request)
    {
        string? problem = request switch
        {
            { Questions.Count: 0 } => "at least one question",
            _ when request.Questions.Select(q => q.Id).Distinct().Count() != request.Questions.Count => "question ids must be unique",
            _ => request.Questions.Select(Check).FirstOrDefault(p => p is not null),
        };
        if (problem is not null) throw new ProviderException(ProviderErrors.BadRequest, "Invalid decision request: " + problem);
    }

    private static string? Check(DecisionQuestion q) => q switch
    {
        { Id.Length: 0 } => "empty question id",
        { Kind: DecisionKind.Choice, Options.Count: < 1 or > 255 } => $"'{q.Id}': choice needs 1–255 options",
        { Kind: DecisionKind.Score, Options.Count: < 1 or > 10 } => $"'{q.Id}': score needs 1–10 levels",
        { Kind: DecisionKind.Choice } when q.Options.Select(o => o.Key).Distinct().Count() != q.Options.Count => $"'{q.Id}': duplicate option",
        _ => null,
    };
}

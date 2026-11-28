using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Evals.Cases;

/// <summary>Create (Id null) or update an eval case; SourceMessageId links a case made from a 👎; History holds earlier
/// turns (user, assistant, …) sent before Input.</summary>
[RequiresPermission("agent.write")]
public sealed record SaveCaseCommand(Guid WorkspaceId, Guid? Id, string Name, string Agent, string Input, EvalCriteria Criteria, Guid? SourceMessageId,
    string Suite = "default", string[]? History = null) : ICommand<Guid>;

/// <summary>Handles <see cref="SaveCaseCommand"/>.</summary>
public sealed class SaveCaseCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<SaveCaseCommand, Guid>
{
    public async ValueTask<Guid> Handle(SaveCaseCommand c, CancellationToken ct)
    {
        var history = (c.History ?? []).Select(h => h.Trim()).Where(h => h.Length > 0).ToArray();
        if (c.Name.Trim().Length is 0 or > 200 || c.Input.Trim().Length is 0 or > 20000 || c.Agent.Trim().Length is 0 or > 80
            || c.Suite.Trim().Length is 0 or > 40 || history.Length > 20 || history.Any(h => h.Length > 4000))
            throw new ValidationException(new Dictionary<string, string>
                { ["case"] = "name 1–200, input 1–20 000 characters, an agent and a suite are required; history at most 20 turns" });
        var criteria = new EvalCriteria(Clean(c.Criteria.Contains), Clean(c.Criteria.NotContains), Clean(c.Criteria.Tools), c.Criteria.NoTools, Clean(c.Criteria.Args));
        var id = c.Id ?? Ids.New();
        await db.UpsertCaseAsync(id, c.WorkspaceId, c.Name.Trim(), c.Agent.Trim(), c.Input.Trim(), EvalsJson.Write(criteria), c.SourceMessageId, clock.UtcNow,
            c.Suite.Trim(), EvalsJson.Write(history), ct);
        return id;
    }

    private static string[] Clean(string[]? items) => [.. (items ?? []).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().Take(20)];
}

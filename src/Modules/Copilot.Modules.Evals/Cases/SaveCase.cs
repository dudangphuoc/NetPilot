using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Evals.Cases;

/// <summary>Create (Id null) or update an eval case; SourceMessageId links a case made from a 👎.</summary>
[RequiresPermission("agent.write")]
public sealed record SaveCaseCommand(Guid WorkspaceId, Guid? Id, string Name, string Agent, string Input, EvalCriteria Criteria, Guid? SourceMessageId)
    : ICommand<Guid>;

/// <summary>Handles <see cref="SaveCaseCommand"/>.</summary>
public sealed class SaveCaseCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<SaveCaseCommand, Guid>
{
    public async ValueTask<Guid> Handle(SaveCaseCommand c, CancellationToken ct)
    {
        if (c.Name.Trim().Length is 0 or > 200 || c.Input.Trim().Length is 0 or > 20000 || c.Agent.Trim().Length is 0 or > 80)
            throw new ValidationException(new Dictionary<string, string> { ["case"] = "name 1–200, input 1–20 000 characters and an agent are required" });
        var criteria = new EvalCriteria(Clean(c.Criteria.Contains), Clean(c.Criteria.NotContains), Clean(c.Criteria.Tools));
        var id = c.Id ?? Ids.New();
        await db.UpsertCaseAsync(id, c.WorkspaceId, c.Name.Trim(), c.Agent.Trim(), c.Input.Trim(), EvalsJson.Write(criteria), c.SourceMessageId, clock.UtcNow, ct);
        return id;
    }

    private static string[] Clean(string[]? items) => [.. (items ?? []).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().Take(20)];
}

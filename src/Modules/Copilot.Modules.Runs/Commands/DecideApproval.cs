using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Governance.Runtime;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Approve (optionally with edited arguments) or reject a pending tool call; the first decision wins. The run
/// resumes in the background after the decision commits.</summary>
[Access(AccessKind.Authenticated)]
public sealed record DecideApprovalCommand(string ApprovalId, bool Approve, string? ArgsJsonOverride = null) : ICommand<bool>;

/// <summary>Handles <see cref="DecideApprovalCommand"/>.</summary>
public sealed class DecideApprovalCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, RunAccess access, AuditLog audit, IAfterCommit afterCommit,
    RunExecutor executor) : ICommandHandler<DecideApprovalCommand, bool>
{
    public async ValueTask<bool> Handle(DecideApprovalCommand c, CancellationToken ct)
    {
        var approval = await db.GetApprovalAsync(c.ApprovalId, ct) ?? throw new NotFoundException("GOV_APPROVAL_NOT_FOUND", "No such approval");
        await access.RequireAsync(approval.RunId, "gov.approve", ct);
        if (c.ArgsJsonOverride is { } json && !IsObject(json))
            throw new ValidationException(new Dictionary<string, string> { ["args_json_override"] = "Must be a JSON object" });
        var status = c.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        if (await db.DecideApprovalAsync(c.ApprovalId, status, user.UserId, c.Approve ? c.ArgsJsonOverride : null, clock.UtcNow, ct) == 0)
            throw new ConflictException("GOV_APPROVAL_DECIDED", "This approval was already decided");
        await audit.WriteAsync(db, approval.WorkspaceId, user.UserId, c.Approve ? "gov.ApprovalGranted" : "gov.ApprovalRejected", approval.Tool,
            new JsonObject { ["run_id"] = approval.RunId, ["approval_id"] = approval.Id, ["rule"] = approval.Rule, ["args_edited"] = c.ArgsJsonOverride is not null }, ct);
        var decision = new ApprovalDecision(approval.Id, c.Approve, user.UserId?.ToString() ?? "system", c.Approve ? c.ArgsJsonOverride : null);
        afterCommit.Enqueue("resume:" + approval.RunId + ":" + approval.Id, _ =>
        {
            executor.Start(new ResumeRequest(approval.RunId, [decision], []));
            return Task.CompletedTask;
        });
        return true;
    }

    private static bool IsObject(string json)
    {
        try { return JsonNode.Parse(json) is JsonObject; }
        catch (JsonException) { return false; }
    }
}

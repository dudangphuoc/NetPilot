using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.About;
using Copilot.Modules.Identity.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Identity.Profile;

/// <summary>Puts the user's profile ({{profile.name}}, {{profile.instructions}}…) and the workspace profile, else the
/// main one's ({{profile.about}}, C-48/C-51), into the checkpoint before the prompt is rendered.</summary>
public sealed class ProfileRunMiddleware(IServiceScopeFactory scopes) : IRunMiddleware
{
    public async ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken)
    {
        if (run.Profile.Count > 0) return RunGate.Open;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        if (Guid.TryParse(run.WorkspaceId, out var ws) && await AboutAsync(db, ws, cancellationToken) is { Length: > 0 } about) run.Profile["about"] = about;
        if (!Guid.TryParse(run.UserId, out var id) || await db.GetUserAsync(id, cancellationToken) is not { } u) return RunGate.Open;
        run.Profile["name"] = u.Name;
        run.Profile["language"] = u.Language;
        run.Profile["timezone"] = u.Timezone;
        run.Profile["job_title"] = u.JobTitle;
        run.Profile["instructions"] = u.Instructions;
        return RunGate.Open;
    }

    /// <summary>The workspace's own profile, else the main workspace's (C-51): the instance's identity also answers in
    /// personal and other workspaces that did not write one.</summary>
    private static async Task<string> AboutAsync(IReadSession db, Guid workspaceId, CancellationToken ct)
    {
        var own = AboutText.Render(await GetWorkspaceProfileQueryHandler.LoadAsync(db, workspaceId, ct));
        if (own.Length > 0) return own;
        return await db.GetMainWorkspaceIdAsync(ct) is { } main && main != workspaceId
            ? AboutText.Render(await GetWorkspaceProfileQueryHandler.LoadAsync(db, main, ct)) : "";
    }
}

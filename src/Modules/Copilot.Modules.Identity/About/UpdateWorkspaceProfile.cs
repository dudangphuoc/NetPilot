using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Workspaces;
using Copilot.Security;

namespace Copilot.Modules.Identity.About;

/// <summary>Save the workspace's profile and replace its sections (C-48). Only the main workspace's profile can be
/// shown on the landing page.</summary>
[RequiresPermission("workspace.manage")]
public sealed record UpdateWorkspaceProfileCommand(Guid WorkspaceId, string AssistantName, string CreatorName, string CreatorTitle, string About,
    string WebsiteUrl, string RepoUrl, string ContactEmail, bool ShowOnLanding, List<ProfileSectionInput> Sections) : ICommand<bool>;

/// <summary>Handles <see cref="UpdateWorkspaceProfileCommand"/>.</summary>
public sealed class UpdateWorkspaceProfileCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<UpdateWorkspaceProfileCommand, bool>
{
    public const int MaxSections = 20;

    public async ValueTask<bool> Handle(UpdateWorkspaceProfileCommand c, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        if (c.AssistantName.Trim().Length > 80) errors["assistant_name"] = "at most 80 characters";
        if (c.CreatorName.Trim().Length > 120) errors["creator_name"] = "at most 120 characters";
        if (c.CreatorTitle.Trim().Length > 160) errors["creator_title"] = "at most 160 characters";
        if (c.About.Trim().Length > 8000) errors["about"] = "at most 8000 characters";
        if (!IsUrl(c.WebsiteUrl)) errors["website_url"] = "an http(s) address";
        if (!IsUrl(c.RepoUrl)) errors["repo_url"] = "an http(s) address";
        if (c.ContactEmail.Trim() is { Length: > 0 } email && !IdentityRules.IsEmail(email)) errors["contact_email"] = "an email address";
        if (c.Sections.Count > MaxSections) errors["sections"] = $"at most {MaxSections}";
        for (var i = 0; i < c.Sections.Count; i++)
        {
            if (c.Sections[i].Title.Trim().Length is 0 or > 120) errors[$"sections[{i}].title"] = "1–120 characters";
            if (c.Sections[i].Body.Trim().Length > 4000) errors[$"sections[{i}].body"] = "at most 4000 characters";
        }
        if (errors.Count > 0) throw new ValidationException(errors);

        var main = (await db.ListWorkspacesAdminAsync(ct)).FirstOrDefault(w => w.Id == c.WorkspaceId)?.Slug == WorkspaceHosts.Main;
        await db.UpsertWorkspaceProfileAsync(c.WorkspaceId, c.AssistantName.Trim(), c.CreatorName.Trim(), c.CreatorTitle.Trim(), c.About.Trim(),
            c.WebsiteUrl.Trim(), c.RepoUrl.Trim(), c.ContactEmail.Trim(), c.ShowOnLanding && main, user.RequireUser(), clock.UtcNow, ct);
        await db.DeleteProfileSectionsAsync(c.WorkspaceId, ct);
        for (var i = 0; i < c.Sections.Count; i++) await db.InsertProfileSectionAsync(c.WorkspaceId, i, c.Sections[i].Title.Trim(), c.Sections[i].Body.Trim(), ct);
        return true;
    }

    private static bool IsUrl(string value) =>
        value.Trim().Length == 0 || (value.Trim().Length <= 300 && Uri.TryCreate(value.Trim(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https");
}

using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Profile;

/// <summary>The caller edits their profile: display name, UI language, time zone, job title, personal instructions
/// for the expert and avatar (a file they uploaded).</summary>
[Access(AccessKind.Authenticated)]
public sealed record UpdateProfileCommand(string Name, string Language, string Timezone, string JobTitle, string Instructions, Guid? AvatarFileId)
    : ICommand<bool>;

/// <summary>Handles <see cref="UpdateProfileCommand"/>.</summary>
public sealed class UpdateProfileCommandHandler(IWriteSession db, ICurrentUser user) : ICommandHandler<UpdateProfileCommand, bool>
{
    public async ValueTask<bool> Handle(UpdateProfileCommand c, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        if (c.Name.Trim().Length is 0 or > 120) errors["name"] = "1–120 characters";
        if (c.Language is not ("vi" or "en")) errors["language"] = "vi or en";
        if (c.Timezone.Length is 0 or > 64 || !TimeZoneInfo.TryFindSystemTimeZoneById(c.Timezone, out _)) errors["timezone"] = "an IANA time zone";
        if (c.JobTitle.Length > 120) errors["job_title"] = "at most 120 characters";
        if (c.Instructions.Length > 4000) errors["instructions"] = "at most 4000 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
        await db.UpdateProfileAsync(user.RequireUser(), c.Name.Trim(), c.Language, c.Timezone, c.JobTitle.Trim(), c.Instructions.Trim(), c.AvatarFileId, ct);
        return true;
    }
}

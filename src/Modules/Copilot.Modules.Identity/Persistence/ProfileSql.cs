using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL for workspace profiles and their sections (Sql/Iam, C-48).</summary>
public static partial class ProfileSql
{
    [SqlQuery("Iam/GetWorkspaceProfile.sql")]
    public static partial Task<WorkspaceProfileRow?> GetWorkspaceProfileAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/ListProfileSections.sql")]
    public static partial Task<List<ProfileSectionRow>> ListProfileSectionsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/UpsertWorkspaceProfile.sql")]
    public static partial Task UpsertWorkspaceProfileAsync(this IWriteSession db, Guid workspaceId, string assistantName, string creatorName,
        string creatorTitle, string about, string websiteUrl, string repoUrl, string contactEmail, bool showOnLanding, Guid updatedBy, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Iam/DeleteProfileSections.sql")]
    public static partial Task DeleteProfileSectionsAsync(this IWriteSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/InsertProfileSection.sql")]
    public static partial Task InsertProfileSectionAsync(this IWriteSession db, Guid workspaceId, int ordinal, string title, string body, CancellationToken ct);

    [SqlQuery("Iam/GetLandingProfileId.sql")]
    public static partial Task<Guid?> GetLandingProfileIdAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/GetMainWorkspaceId.sql")]
    public static partial Task<Guid?> GetMainWorkspaceIdAsync(this IReadSession db, CancellationToken ct);
}

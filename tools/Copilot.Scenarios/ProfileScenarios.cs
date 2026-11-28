using Copilot.Harness;
using Copilot.Modules.Identity.About;
using Copilot.Modules.Identity.Profile;

namespace Copilot.Scenarios;

/// <summary>C-48 workspace profile: saved by a workspace admin, read by members, validated, never on the landing page
/// for a non-main workspace, and handed to the expert's prompt as {{profile.about}}.</summary>
public static class ProfileScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("workspace_profile_saved_read_and_given_to_the_expert", () => SaveAndUse(f));
        yield return new("workspace_without_profile_uses_main_identity", () => MainFallback(f));
    }

    private static async Task<string?> SaveAndUse(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new UpdateWorkspaceProfileCommand(f.Workspace, "Sao Mai", "Minh Khôi", "Kỹ sư phần mềm", "Trợ lý nội bộ của Sao Mai.",
            "https://example.com", "https://github.com/example/copilot", "khoi@example.com", true,
            [new ProfileSectionInput("Dự án", "Copilot là pet project mã nguồn mở.")])).AsTask());
        var read = await f.As(f.Frank, m => m.Query(new GetWorkspaceProfileQuery(f.Workspace)).AsTask());
        var bad = await Throws<Copilot.Cqrs.ValidationException>(() => f.As(f.Gina, m => m.Send(new UpdateWorkspaceProfileCommand(f.Workspace, "", "", "", "",
            "ftp://x", "", "not-an-email", false, [new ProfileSectionInput("", "")])).AsTask()));
        var member = await Throws<Copilot.Cqrs.ForbiddenException>(() => f.As(f.Frank, m => m.Send(new UpdateWorkspaceProfileCommand(f.Workspace, "", "", "", "",
            "", "", "", false, [])).AsTask()));
        var run = new RunCheckpoint { RunId = Guid.NewGuid().ToString(), ThreadId = Guid.NewGuid().ToString(), Agent = "auto", WorkspaceId = f.Workspace.ToString(),
            UserId = f.Frank.ToString() };
        await f.Get<IEnumerable<IRunMiddleware>>().OfType<ProfileRunMiddleware>().Single().BeforeRunAsync(run, CancellationToken.None);
        var about = run.Profile.GetValueOrDefault("about", "");
        return Expect(read is { Row: { AssistantName: "Sao Mai", CreatorName: "Minh Khôi", ShowOnLanding: false } } && read.Sections is [{ Title: "Dự án" }],
                $"profile read back: {read?.Row.AssistantName} landing={read?.Row.ShowOnLanding} sections={read?.Sections.Count}")
            ?? Expect(bad is not null && bad.Metadata.Count == 3, $"validation errors: {bad?.Metadata.Count}")
            ?? Expect(member is not null, "a member edited the workspace profile")
            ?? Expect(about.Contains("Made by: Minh Khôi, Kỹ sư phần mềm", StringComparison.Ordinal) && about.Contains("## Dự án", StringComparison.Ordinal)
                && run.Profile.GetValueOrDefault("name") == "Frank", $"prompt profile: {about}");
    }

    /// <summary>C-51: a workspace without a profile (a personal one) answers with the main workspace's identity; a
    /// workspace with its own profile keeps it.</summary>
    private static async Task<string?> MainFallback(RunsFixture f)
    {
        var personal = Guid.CreateVersion7();
        await using (var conn = new Npgsql.NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new Npgsql.NpgsqlCommand("""
                INSERT INTO iam.workspaces (id, slug, name, created_at) SELECT gen_random_uuid(), 'main', 'Main', now()
                WHERE NOT EXISTS (SELECT 1 FROM iam.workspaces WHERE slug = 'main');
                INSERT INTO iam.workspace_profiles (workspace_id, creator_name, about, updated_at)
                SELECT id, 'Người Dựng Main', 'Copilot của tổ chức.', now() FROM iam.workspaces WHERE slug = 'main'
                ON CONFLICT (workspace_id) DO UPDATE SET creator_name = excluded.creator_name, about = excluded.about;
                INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@p, @slug, 'Cá nhân', now());
                """, conn);
            cmd.Parameters.AddWithValue("p", personal);
            cmd.Parameters.AddWithValue("slug", "p-" + personal.ToString("N")[..10]);
            await cmd.ExecuteNonQueryAsync();
        }
        async Task<string> About(Guid ws)
        {
            var run = new RunCheckpoint { RunId = Guid.NewGuid().ToString(), ThreadId = Guid.NewGuid().ToString(), Agent = "auto", WorkspaceId = ws.ToString() };
            await f.Get<IEnumerable<IRunMiddleware>>().OfType<ProfileRunMiddleware>().Single().BeforeRunAsync(run, CancellationToken.None);
            return run.Profile.GetValueOrDefault("about", "");
        }
        var fallback = await About(personal);
        var own = await About(f.Workspace);
        return Expect(fallback.Contains("Made by: Người Dựng Main", StringComparison.Ordinal), $"personal workspace about: {fallback}")
            ?? Expect(own.Contains("Minh Khôi", StringComparison.Ordinal) && !own.Contains("Người Dựng Main", StringComparison.Ordinal), $"own profile replaced: {own}");
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}

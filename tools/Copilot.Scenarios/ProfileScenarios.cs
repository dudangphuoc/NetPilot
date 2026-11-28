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

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}

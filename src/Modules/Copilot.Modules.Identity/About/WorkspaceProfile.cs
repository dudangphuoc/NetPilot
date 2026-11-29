using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.About;

public sealed record WorkspaceProfile(WorkspaceProfileRow Row, List<ProfileSectionRow> Sections);

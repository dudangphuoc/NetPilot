using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.About;

/// <summary>A workspace profile with its sections, in order (C-48).</summary>
public sealed record WorkspaceProfile(WorkspaceProfileRow Row, List<ProfileSectionRow> Sections);

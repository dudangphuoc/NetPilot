namespace Copilot.Modules.Identity.Persistence;

/// <summary>One titled block of a workspace profile, in order.</summary>
public sealed record ProfileSectionRow(int Ordinal, string Title, string Body);

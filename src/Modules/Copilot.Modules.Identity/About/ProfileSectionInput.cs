namespace Copilot.Modules.Identity.About;

/// <summary>A section as the caller sends it; its position in the list is its order.</summary>
public sealed record ProfileSectionInput(string Title, string Body);

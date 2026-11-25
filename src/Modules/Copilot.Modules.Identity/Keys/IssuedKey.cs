namespace Copilot.Modules.Identity.Keys;

/// <summary>A newly created key; Token is never stored nor shown again.</summary>
public sealed record IssuedKey(Guid Id, string Token);

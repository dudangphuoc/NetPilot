namespace Copilot.Modules.Identity.Sessions;

/// <summary>Identity:AllowSignup — whether anyone may create an account from the Chatbox (off by default).</summary>
public sealed record SignupPolicy(bool Enabled);

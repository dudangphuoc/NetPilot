namespace Copilot.Modules.Identity.Sessions;

public static class SessionPolicy
{
    public static readonly TimeSpan Idle = TimeSpan.FromHours(12);
    public static readonly TimeSpan Absolute = TimeSpan.FromDays(7);
    public static readonly TimeSpan Lockout = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan TouchEvery = TimeSpan.FromMinutes(1);
    public const int MaxFailures = 5;
    public const int MinPasswordLength = 10;
    public const string CookieName = "copilot_session";

    public static readonly string DummyHash = Copilot.Security.PasswordHasher.Hash("copilot-dummy-password");

    public static bool IsStrong(string password) => password.Length >= MinPasswordLength && password.Length <= 256;
}

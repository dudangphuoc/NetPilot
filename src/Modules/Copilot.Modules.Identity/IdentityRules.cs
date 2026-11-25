using System.Text.RegularExpressions;
using Copilot.Cqrs;

namespace Copilot.Modules.Identity;

/// <summary>Input rules shared by identity commands (20/07 §1).</summary>
public static partial class IdentityRules
{
    public static void Require(params (string Field, bool Ok, string Message)[] checks)
    {
        var errors = checks.Where(c => !c.Ok).ToDictionary(c => c.Field, c => c.Message);
        if (errors.Count > 0) throw new ValidationException(errors);
    }

    public static bool IsSlug(string value) => SlugRx().IsMatch(value);

    public static bool IsEmail(string value) => value.Length <= 254 && EmailRx().IsMatch(value);

    public static bool IsName(string value) => value.Trim().Length is >= 1 and <= 80;

    public static bool IsOrigin(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var u) && u.Scheme is "https" or "http" && u.AbsolutePath == "/" && value.TrimEnd('/') == u.GetLeftPart(UriPartial.Authority);

    public static string Hint(string token) => token[..4] + "…" + token[^4..];

    [GeneratedRegex("^[a-z0-9]([a-z0-9-]{0,62}[a-z0-9])?$")]
    private static partial Regex SlugRx();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRx();
}

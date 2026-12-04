namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class ReportLanguage
{
    public const string English = "en";
    public const string Vietnamese = "vi";

    public static bool IsKnown(string? value) => value is English or Vietnamese;

    public static string Resolve(string? requested, string? stored)
    {
        if (string.IsNullOrEmpty(requested)) return IsKnown(stored) ? stored! : English;
        return IsKnown(requested) ? requested : throw LayoutRules.Invalid("language", "Language must be 'vi' or 'en'");
    }
}

using System.Text;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.About;

/// <summary>The profile as plain text for the expert's prompt ({{profile.about}}, C-48); empty when nothing is
/// filled.</summary>
public static class AboutText
{
    public static string Render(WorkspaceProfile? profile)
    {
        if (profile is not { Row: var p }) return "";
        var sb = new StringBuilder();
        Line(sb, "Your name", p.AssistantName);
        Line(sb, "Made by", string.Join(", ", new[] { p.CreatorName, p.CreatorTitle }.Where(x => x.Length > 0)));
        Line(sb, "Website", p.WebsiteUrl);
        Line(sb, "Source / project", p.RepoUrl);
        Line(sb, "Contact", p.ContactEmail);
        if (p.About.Length > 0) sb.AppendLine().AppendLine(p.About);
        foreach (var s in profile.Sections) sb.AppendLine().Append("## ").AppendLine(s.Title).AppendLine(s.Body);
        return sb.ToString().Trim();
    }

    private static void Line(StringBuilder sb, string label, string value)
    {
        if (value.Length > 0) sb.Append(label).Append(": ").AppendLine(value);
    }
}

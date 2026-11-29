using System.Text.RegularExpressions;

namespace Copilot.Modules.Tools.Catalog;

public static partial class ToolRules
{
    public static bool IsServerName(string name) => ServerName().IsMatch(name);

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,23}$")]
    private static partial Regex ServerName();
}

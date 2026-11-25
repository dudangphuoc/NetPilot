using Copilot.Cqrs;
using YamlDotNet.RepresentationModel;

namespace Copilot.Modules.Governance.Policies;

/// <summary>Reads AgentGovernance YAML (name, default_action, rules[name, condition, action, approvers, priority])
/// with YamlDotNet's node model only (S9/S13); errors → VALIDATION_FAILED "yaml".</summary>
public static class PolicyYaml
{
    public static PolicyDocument Parse(string yaml)
    {
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            if (stream.Documents.Count != 1 || stream.Documents[0].RootNode is not YamlMappingNode root) throw Invalid("one YAML mapping expected");
            var rules = Get(root, "rules") switch
            {
                null => [],
                YamlSequenceNode seq => seq.Children.Select((n, i) => Rule(n as YamlMappingNode ?? throw Invalid($"rules[{i}] must be a mapping"), i)).ToList(),
                _ => throw Invalid("rules must be a list"),
            };
            if (rules.Select(r => r.Name).Distinct().Count() != rules.Count) throw Invalid("rule names must be unique");
            return new PolicyDocument(Text(root, "name") ?? "policy", Action(Text(root, "default_action") ?? "allow", "default_action"), rules);
        }
        catch (YamlDotNet.Core.YamlException e)
        {
            throw Invalid($"YAML line {e.Start.Line}: {e.Message}");
        }
    }

    private static PolicyRule Rule(YamlMappingNode m, int index)
    {
        var name = Text(m, "name") ?? throw Invalid($"rules[{index}].name is required");
        var conditionText = Text(m, "condition") ?? throw Invalid($"rule '{name}': condition is required");
        Condition condition;
        try { condition = ConditionParser.Parse(conditionText); }
        catch (FormatException e) { throw Invalid($"rule '{name}': {e.Message}"); }
        var approvers = Get(m, "approvers") is YamlSequenceNode a ? a.Children.OfType<YamlScalarNode>().Select(s => s.Value ?? "").ToList() : [];
        var priority = int.TryParse(Text(m, "priority") ?? "0", out var p) ? p : throw Invalid($"rule '{name}': priority must be an integer");
        return new PolicyRule(name, condition, conditionText, Action(Text(m, "action") ?? throw Invalid($"rule '{name}': action is required"), name), approvers, priority);
    }

    private static PolicyAction Action(string value, string where) => value switch
    {
        "allow" => PolicyAction.Allow,
        "deny" => PolicyAction.Deny,
        "require_approval" => PolicyAction.RequireApproval,
        "warn" => PolicyAction.Warn,
        "log" => PolicyAction.Log,
        _ => throw Invalid($"{where}: unknown action '{value}' (allow|deny|require_approval|warn|log)"),
    };

    private static YamlNode? Get(YamlMappingNode m, string key) => m.Children.TryGetValue(new YamlScalarNode(key), out var v) ? v : null;

    private static string? Text(YamlMappingNode m, string key) => Get(m, key) is YamlScalarNode s ? s.Value : null;

    private static ValidationException Invalid(string message) => new(new Dictionary<string, string> { ["yaml"] = message });
}

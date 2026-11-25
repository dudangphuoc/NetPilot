using System.Text;

namespace Copilot.Modules.Governance.Policies;

/// <summary>Recursive-descent parser: `or` → `and` → `not` → `(expr)` | var (== | !=) value | var [not] in [v, …];
/// values are 'quoted', "quoted", numbers or true/false; variables like tool_name, side_effect, args.url.</summary>
public sealed class ConditionParser
{
    private readonly List<string> _tokens;
    private int _pos;

    private ConditionParser(List<string> tokens) => _tokens = tokens;

    public static Condition Parse(string text)
    {
        var parser = new ConditionParser(Tokenize(text));
        var condition = parser.ParseOr();
        if (parser._pos != parser._tokens.Count) throw new FormatException($"unexpected '{parser._tokens[parser._pos]}'");
        return condition;
    }

    private Condition ParseOr()
    {
        var left = ParseAnd();
        while (Accept("or")) left = new Or(left, ParseAnd());
        return left;
    }

    private Condition ParseAnd()
    {
        var left = ParseNot();
        while (Accept("and")) left = new And(left, ParseNot());
        return left;
    }

    private Condition ParseNot()
    {
        if (Accept("not")) return new Not(ParseNot());
        if (Accept("("))
        {
            var inner = ParseOr();
            Expect(")");
            return inner;
        }
        var variable = Next("a variable");
        if (!IsIdentifier(variable)) throw new FormatException($"'{variable}' is not a variable name");
        if (Accept("==")) return new Compare(variable, true, [Value()]);
        if (Accept("!=")) return new Compare(variable, false, [Value()]);
        var negate = Accept("not");
        Expect("in");
        Expect("[");
        var values = new List<string> { Value() };
        while (Accept(",")) values.Add(Value());
        Expect("]");
        return new Compare(variable, !negate, values);
    }

    private string Value()
    {
        var token = Next("a value");
        if (token.Length >= 2 && token[0] is '\'' or '"') return token[1..^1];
        if (token is "true" or "false" || double.TryParse(token, System.Globalization.CultureInfo.InvariantCulture, out _)) return token;
        throw new FormatException($"'{token}' is not a value (quote strings)");
    }

    private bool Accept(string token)
    {
        if (_pos < _tokens.Count && _tokens[_pos] == token) { _pos++; return true; }
        return false;
    }

    private void Expect(string token)
    {
        if (!Accept(token)) throw new FormatException($"expected '{token}'{(_pos < _tokens.Count ? $" near '{_tokens[_pos]}'" : " at the end")}");
    }

    private string Next(string what) => _pos < _tokens.Count ? _tokens[_pos++] : throw new FormatException($"expected {what} at the end");

    private static bool IsIdentifier(string token) => token.Length > 0 && (char.IsLetter(token[0]) || token[0] == '_') && token.All(c => char.IsLetterOrDigit(c) || c is '_' or '.')
        && token is not ("and" or "or" or "not" or "in" or "true" or "false");

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c is '\'' or '"')
            {
                var end = text.IndexOf(c, i + 1);
                if (end < 0) throw new FormatException("unterminated string");
                tokens.Add(text[i..(end + 1)]);
                i = end + 1;
                continue;
            }
            if (i + 1 < text.Length && text.Substring(i, 2) is "==" or "!=") { tokens.Add(text.Substring(i, 2)); i += 2; continue; }
            if (c is '(' or ')' or '[' or ']' or ',') { tokens.Add(c.ToString()); i++; continue; }
            var sb = new StringBuilder();
            while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '_' or '.' or '-')) sb.Append(text[i++]);
            if (sb.Length == 0) throw new FormatException($"unexpected character '{c}'");
            tokens.Add(sb.ToString());
        }
        return tokens;
    }
}

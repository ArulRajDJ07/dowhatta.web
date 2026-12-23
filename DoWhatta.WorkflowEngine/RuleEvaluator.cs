using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// The one safe evaluator for metadata rules: routeRules "when", field render conditions, and {{…}} templates.
    /// It only reads values; it never runs code, calls methods or reflects over types.
    /// <para>
    /// Values come from named scopes passed in <c>items</c> (Fields, Session, Result, Runtime, Product, Route, Row, …):
    /// a scope is a <see cref="JsonElement"/>, a dictionary, or a plain value. <c>{{Result.roleKey}}</c> and the bare
    /// <c>Result.roleKey</c> both read it; names are matched ignoring case and may be dotted ("Result.user.id").
    /// </para>
    /// <para>
    /// Grammar: <c>or</c> / <c>||</c>, <c>and</c> / <c>&amp;&amp;</c>, <c>not</c> / <c>!</c>, comparisons
    /// <c>== != &lt; &lt;= &gt; &gt;=</c>, parentheses, and literals: 'text' or "text", numbers, true, false, null.
    /// A value on its own is true unless it is null, false, "", "false" or 0.
    /// Equality compares numbers as numbers, true/false as booleans, and text ignoring case; a missing value is null.
    /// </para>
    /// </summary>
    public sealed class RuleEvaluator : IExpressionEvaluator
    {
        /// <summary>
        /// True when the rule holds. An empty rule is true. A rule that can't be read is false (so a broken route rule
        /// never matches); use <see cref="TryEvaluate"/> to choose otherwise.
        /// </summary>
        public bool EvaluateBoolean(string expression, IDictionary<string, object?>? items = null)
            => string.IsNullOrWhiteSpace(expression) || (TryEvaluate(expression, items, out var result, out _) && result);

        /// <summary>Evaluates the rule; false with <paramref name="error"/> set when it can't be read.</summary>
        public static bool TryEvaluate(string? expression, IDictionary<string, object?>? items, out bool result, out string? error)
        {
            result = true;
            error = null;
            if (string.IsNullOrWhiteSpace(expression)) return true;
            try
            {
                var parser = new Parser(Tokenize(expression), items);
                var value = parser.ParseOr();
                parser.ExpectEnd();
                result = Truthy(value);
                return true;
            }
            catch (RuleSyntaxException ex)
            {
                result = false;
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// The text with each {{Scope.path}} replaced by its value as text ("" when missing). Used for routes such as
        /// "{{Runtime.landingRoute}}". Text without braces comes back unchanged.
        /// </summary>
        public static string Fill(string? text, IDictionary<string, object?>? items)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains("{{")) return text ?? "";
            var sb = new StringBuilder();
            var i = 0;
            while (i < text.Length)
            {
                var open = text.IndexOf("{{", i, StringComparison.Ordinal);
                var close = open < 0 ? -1 : text.IndexOf("}}", open + 2, StringComparison.Ordinal);
                if (open < 0 || close < 0) { sb.Append(text, i, text.Length - i); break; }
                sb.Append(text, i, open - i);
                sb.Append(AsText(Resolve(text.Substring(open + 2, close - open - 2).Trim(), items)));
                i = close + 2;
            }
            return sb.ToString();
        }

        /// <summary>The value at "Scope.path" (null when missing): a string, double, bool, null, or a JSON object/array.</summary>
        public static object? Resolve(string path, IDictionary<string, object?>? items)
        {
            if (items == null || string.IsNullOrWhiteSpace(path)) return null;
            var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            object? current = null;
            var found = false;
            foreach (var kv in items)
                if (string.Equals(kv.Key, parts[0], StringComparison.OrdinalIgnoreCase)) { current = kv.Value; found = true; break; }
            if (!found) return null;
            foreach (var part in parts.Skip(1))
            {
                current = Member(current, part);
                if (current == null) return null;
            }
            return Normalize(current);
        }

        private static object? Member(object? value, string name)
        {
            switch (value)
            {
                case JsonElement { ValueKind: JsonValueKind.Object } o:
                    foreach (var p in o.EnumerateObject())
                        if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
                    return null;
                case IDictionary<string, object?> d:
                    foreach (var kv in d)
                        if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase)) return kv.Value;
                    return null;
                case IDictionary<string, string?> s:
                    foreach (var kv in s)
                        if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase)) return kv.Value;
                    return null;
                case IReadOnlyDictionary<string, string> r:
                    foreach (var kv in r)
                        if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase)) return kv.Value;
                    return null;
                default:
                    return null; // no reflection: only data shapes are read
            }
        }

        // JSON leaves and numbers become string / double / bool / null, so comparisons see one set of types.
        private static object? Normalize(object? v) => v switch
        {
            null => null,
            JsonElement e => e.ValueKind switch
            {
                JsonValueKind.String => e.GetString(),
                JsonValueKind.Number => e.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                _ => e,
            },
            bool b => b,
            string s => s,
            IConvertible c when IsNumeric(c) => Convert.ToDouble(c, CultureInfo.InvariantCulture),
            _ => v,
        };

        private static bool IsNumeric(IConvertible c) => c.GetTypeCode() is TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16
            or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

        private static string AsText(object? v) => v switch
        {
            null => "",
            bool b => b ? "true" : "false",
            double d => d.ToString(CultureInfo.InvariantCulture),
            JsonElement e => e.GetRawText(),
            _ => v.ToString() ?? "",
        };

        internal static bool Truthy(object? v) => v switch
        {
            null => false,
            bool b => b,
            double d => d != 0,
            string s => s.Length > 0 && !string.Equals(s, "false", StringComparison.OrdinalIgnoreCase),
            JsonElement { ValueKind: JsonValueKind.Array } a => a.GetArrayLength() > 0,
            _ => true,
        };

        // ---- comparison

        private static bool AreEqual(object? a, object? b)
        {
            if (a == null || b == null) return a == null && b == null || IsEmpty(a) && IsEmpty(b);
            if (AsNumber(a) is { } x && AsNumber(b) is { } y) return x == y;
            if (a is bool || b is bool) return AsBool(a) is { } p && AsBool(b) is { } q && p == q;
            return string.Equals(AsText(a), AsText(b), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsEmpty(object? v) => v == null || v is string { Length: 0 };

        private static int? Order(object? a, object? b)
        {
            if (AsNumber(a) is { } x && AsNumber(b) is { } y) return x.CompareTo(y);
            if (a is string s && b is string t)
            {
                // ISO dates ("2026-12-23") and times compare in order as text, too.
                if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d1)
                    && DateTimeOffset.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d2))
                    return d1.CompareTo(d2);
                return string.Compare(s, t, StringComparison.OrdinalIgnoreCase);
            }
            return null; // not comparable: the comparison is false
        }

        private static double? AsNumber(object? v) => v switch
        {
            double d => d,
            string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) => n,
            _ => null,
        };

        private static bool? AsBool(object? v) => v switch
        {
            bool b => b,
            string s when bool.TryParse(s, out var p) => p,
            _ => null,
        };

        // ---- tokens

        private enum Kind { Value, Path, Op, Open, Close, End }

        private readonly record struct Token(Kind Kind, string Text, object? Value = null);

        private static List<Token> Tokenize(string s)
        {
            var tokens = new List<Token>();
            var i = 0;
            while (i < s.Length)
            {
                var c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (c == '(') { tokens.Add(new(Kind.Open, "(")); i++; continue; }
                if (c == ')') { tokens.Add(new(Kind.Close, ")")); i++; continue; }
                if (c == '{' && i + 1 < s.Length && s[i + 1] == '{')
                {
                    var end = s.IndexOf("}}", i + 2, StringComparison.Ordinal);
                    if (end < 0) throw new RuleSyntaxException("A {{ has no closing }}.");
                    tokens.Add(new(Kind.Path, s.Substring(i + 2, end - i - 2).Trim()));
                    i = end + 2;
                    continue;
                }
                if (c is '\'' or '"')
                {
                    var sb = new StringBuilder();
                    i++;
                    while (true)
                    {
                        if (i >= s.Length) throw new RuleSyntaxException("A quoted text has no closing quote.");
                        if (s[i] == c)
                        {
                            if (i + 1 < s.Length && s[i + 1] == c) { sb.Append(c); i += 2; continue; } // '' inside '…'
                            i++;
                            break;
                        }
                        sb.Append(s[i++]);
                    }
                    tokens.Add(new(Kind.Value, sb.ToString(), sb.ToString()));
                    continue;
                }
                var two = i + 1 < s.Length ? s.Substring(i, 2) : "";
                if (two is "==" or "!=" or "<=" or ">=" or "&&" or "||") { tokens.Add(new(Kind.Op, two)); i += 2; continue; }
                if (c is '<' or '>' or '!') { tokens.Add(new(Kind.Op, c.ToString())); i++; continue; }
                if (c == '=') { tokens.Add(new(Kind.Op, "==")); i++; continue; } // a single = means equals
                if (char.IsDigit(c) || (c == '-' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    var start = i++;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                    if (!double.TryParse(s.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var n))
                        throw new RuleSyntaxException($"'{s[start..i]}' isn't a number.");
                    tokens.Add(new(Kind.Value, s[start..i], n));
                    continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    var start = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] is '_' or '.')) i++;
                    var word = s[start..i];
                    switch (word.ToLowerInvariant())
                    {
                        case "true": tokens.Add(new(Kind.Value, word, true)); break;
                        case "false": tokens.Add(new(Kind.Value, word, false)); break;
                        case "null": tokens.Add(new(Kind.Value, word, null)); break;
                        case "and": tokens.Add(new(Kind.Op, "&&")); break;
                        case "or": tokens.Add(new(Kind.Op, "||")); break;
                        case "not": tokens.Add(new(Kind.Op, "!")); break;
                        default:
                            if (!word.Contains('.')) throw new RuleSyntaxException($"'{word}' isn't a value: write Scope.name, {{{{Scope.name}}}} or 'text'.");
                            tokens.Add(new(Kind.Path, word));
                            break;
                    }
                    continue;
                }
                throw new RuleSyntaxException($"'{c}' isn't allowed in a rule.");
            }
            tokens.Add(new(Kind.End, ""));
            return tokens;
        }

        // ---- parser (recursive descent, evaluating as it goes; every branch is read so syntax errors always show)

        private sealed class Parser(List<Token> tokens, IDictionary<string, object?>? items)
        {
            private int _pos;
            private Token Peek => tokens[_pos];

            public void ExpectEnd()
            {
                if (Peek.Kind != Kind.End) throw new RuleSyntaxException($"Unexpected '{Peek.Text}'.");
            }

            public object? ParseOr()
            {
                var left = ParseAnd();
                while (Peek is { Kind: Kind.Op, Text: "||" })
                {
                    _pos++;
                    var right = ParseAnd();
                    left = Truthy(left) || Truthy(right);
                }
                return left;
            }

            private object? ParseAnd()
            {
                var left = ParseNot();
                while (Peek is { Kind: Kind.Op, Text: "&&" })
                {
                    _pos++;
                    var right = ParseNot();
                    left = Truthy(left) && Truthy(right);
                }
                return left;
            }

            private object? ParseNot()
            {
                if (Peek is { Kind: Kind.Op, Text: "!" })
                {
                    _pos++;
                    return !Truthy(ParseNot());
                }
                return ParseComparison();
            }

            private object? ParseComparison()
            {
                var left = ParsePrimary();
                if (Peek is { Kind: Kind.Op, Text: "==" or "!=" or "<" or "<=" or ">" or ">=" } op)
                {
                    _pos++;
                    var right = ParsePrimary();
                    return op.Text switch
                    {
                        "==" => AreEqual(left, right),
                        "!=" => !AreEqual(left, right),
                        _ => Order(left, right) is { } o && op.Text switch { "<" => o < 0, "<=" => o <= 0, ">" => o > 0, _ => o >= 0 },
                    };
                }
                return left;
            }

            private object? ParsePrimary()
            {
                var t = Peek;
                switch (t.Kind)
                {
                    case Kind.Value: _pos++; return t.Value;
                    case Kind.Path: _pos++; return Resolve(t.Text, items);
                    case Kind.Open:
                        _pos++;
                        var inner = ParseOr();
                        if (Peek.Kind != Kind.Close) throw new RuleSyntaxException("A ( has no closing ).");
                        _pos++;
                        return inner;
                    case Kind.End: throw new RuleSyntaxException("The rule ends too early.");
                    default: throw new RuleSyntaxException($"Unexpected '{t.Text}'.");
                }
            }
        }

        private sealed class RuleSyntaxException(string message) : Exception(message);
    }
}

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Checks a page's shown inputs (validatePage) and gives one message per field, shown under it. Rules come from
    /// isRequired, the field type (number, date, email, phone) and validationRulesJson, for example
    /// <code>{"minLength":2,"maxLength":50,"min":1,"max":100,"pattern":"^[A-Z]{2}\\d+$","email":true,"phone":true,"message":"Enter a valid code"}</code>
    /// Values may be numbers or text ("50"); "regex" is the same as "pattern"; "required" as in Studio is honoured too.
    /// "message" replaces the text for every rule of that field. Unknown keys are ignored.
    /// </summary>
    public static class RuntimeValidation
    {
        private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        /// <summary>The problems with the shown editable fields, by field. Empty when the page is fine.</summary>
        public static Dictionary<HiggsField, string> Check(HiggsDynamicPageModel model)
        {
            var errors = new Dictionary<HiggsField, string>();
            foreach (var field in model.ShownEditableFields)
                if (Check(field) is { } message) errors[field] = message;
            return errors;
        }

        /// <summary>What's wrong with one field's value, or null.</summary>
        public static string? Check(HiggsField field)
        {
            var rules = Rules.Parse(field.ValidationRulesJson);
            var text = field.Value?.Trim();
            var name = string.IsNullOrWhiteSpace(field.DisplayName) ? "This field" : field.DisplayName;
            string? Say(string fallback) => rules.Message ?? fallback;

            if (string.IsNullOrEmpty(text))
            {
                var required = (field.IsRequired || rules.Required) && field.FieldType is not (HiggsFieldType.ToggleSwitch or HiggsFieldType.Boolean);
                return required ? Say($"{name} is required.") : null;
            }

            if (!RuntimeFormValues.TryConvert(field.FieldType, text, out var typed))
                return Say(field.FieldType switch
                {
                    HiggsFieldType.Date => "Enter a valid date.",
                    HiggsFieldType.DateTime => "Enter a valid date and time.",
                    HiggsFieldType.Time => "Enter a valid time.",
                    _ => "Enter a valid number.",
                });

            if (rules.MinLength is { } minLen && text.Length < minLen) return Say($"Use at least {minLen} characters.");
            if (rules.MaxLength is { } maxLen && text.Length > maxLen) return Say($"Use at most {maxLen} characters.");

            if (typed is decimal number)
            {
                if (rules.Min is { } min && number < min) return Say($"Enter {Num(min)} or more.");
                if (rules.Max is { } max && number > max) return Say($"Enter {Num(max)} or less.");
            }

            if ((rules.Email || field.FieldType == HiggsFieldType.Email) && !Email.IsMatch(text))
                return Say("Enter a valid email address.");

            if ((rules.Phone || field.FieldType == HiggsFieldType.Telephone) && !IsPhone(text))
                return Say("Enter a valid 10-digit mobile number.");

            if (rules.Pattern is { } pattern)
            {
                try
                {
                    if (!Regex.IsMatch(text, pattern, RegexOptions.None, TimeSpan.FromMilliseconds(100)))
                        return Say($"{name} isn't in the right format.");
                }
                catch (ArgumentException) { }            // a bad pattern in metadata doesn't block the user
                catch (RegexMatchTimeoutException) { }
            }
            return null;
        }

        /// <summary>
        /// The API's 400 field errors ("errors": {"Title": ["..."]}) matched to the page's fields by entityFieldName or
        /// name, ignoring case and spaces. Keys that match no field come back in <paramref name="unmatched"/>.
        /// </summary>
        public static Dictionary<HiggsField, string> FromServer(HiggsDynamicPageModel model, IReadOnlyDictionary<string, string[]>? errors, out List<string> unmatched)
        {
            var result = new Dictionary<HiggsField, string>();
            unmatched = new List<string>();
            if (errors == null) return result;
            var fields = model.EditableFields.ToList();
            foreach (var (key, messages) in errors)
            {
                var message = messages.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
                if (message == null) continue;
                var k = Key(key);
                var field = fields.FirstOrDefault(f => Key(f.EntityFieldName) == k) ?? fields.FirstOrDefault(f => Key(f.FieldName) == k);
                if (field != null) result.TryAdd(field, Readable(field, message));
                else if (!IsBindingNoise(k, message)) unmatched.Add(IsTechnical(message) ? "Some of the values couldn't be read. Please check the form." : message);
            }
            return result;
        }

        // The API couldn't read a value (an empty or mistyped number, date, ...): say so in the field's own words,
        // never with the serializer's text ("The JSON value could not be converted to System.Decimal. Path: ...").
        private static string Readable(HiggsField field, string message)
        {
            if (!IsTechnical(message)) return message;
            var name = string.IsNullOrWhiteSpace(field.DisplayName) ? "This field" : field.DisplayName;
            return string.IsNullOrWhiteSpace(field.Value) ? $"{name} is required." : $"{name} isn't in the right format.";
        }

        private static bool IsTechnical(string message)
            => message.Contains("JSON value", StringComparison.OrdinalIgnoreCase) || message.Contains("Path: $", StringComparison.Ordinal)
               || message.Contains("System.", StringComparison.Ordinal);

        // ASP.NET adds "The request field is required." (key "request" or "$") whenever the body can't be read;
        // the field message above already says why.
        private static bool IsBindingNoise(string key, string message)
            => key is "" or "$" or "request" or "dto" or "model" || message.StartsWith("The request field is required", StringComparison.OrdinalIgnoreCase);

        // "$.title", "request.Title", "Title" and "title" are the same key.
        private static string Key(string? s)
        {
            var k = (s ?? "").Trim();
            var dot = k.LastIndexOf('.');
            if (dot >= 0) k = k[(dot + 1)..];
            return k.Replace(" ", "").Replace("_", "").ToLowerInvariant();
        }

        private static bool IsPhone(string text)
        {
            var digits = new string(text.Where(char.IsDigit).ToArray());
            if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..];
            if (digits.Length == 11 && digits.StartsWith('0')) digits = digits[1..];
            return digits.Length == 10 && digits[0] is >= '6' and <= '9';
        }

        private static string Num(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);

        private sealed record Rules(bool Required, int? MinLength, int? MaxLength, decimal? Min, decimal? Max, string? Pattern, bool Email, bool Phone, string? Message)
        {
            private static readonly Rules None = new(false, null, null, null, null, null, false, false, null);

            public static Rules Parse(string? json)
            {
                if (string.IsNullOrWhiteSpace(json)) return None;
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) return None;
                    var map = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
                    foreach (var p in doc.RootElement.EnumerateObject()) map[p.Name] = p.Value.Clone();
                    JsonElement? Get(string k) => map.TryGetValue(k, out var v) ? v : null;
                    return new Rules(Bool(Get("required")), (int?)Dec(Get("minLength")), (int?)Dec(Get("maxLength")), Dec(Get("min")), Dec(Get("max")),
                        Str(Get("pattern")) ?? Str(Get("regex")), Bool(Get("email")), Bool(Get("phone")), Str(Get("message")));
                }
                catch (JsonException) { return None; }
            }

            private static string? Str(JsonElement? e) => e is { ValueKind: JsonValueKind.String } s && !string.IsNullOrWhiteSpace(s.GetString()) ? s.GetString() : null;

            private static bool Bool(JsonElement? e) => e switch
            {
                { ValueKind: JsonValueKind.True } => true,
                { ValueKind: JsonValueKind.String } s => bool.TryParse(s.GetString(), out var b) && b,
                _ => false,
            };

            private static decimal? Dec(JsonElement? e) => e switch
            {
                { ValueKind: JsonValueKind.Number } n => n.GetDecimal(),
                { ValueKind: JsonValueKind.String } s when decimal.TryParse(s.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) => d,
                _ => null,
            };
        }
    }
}

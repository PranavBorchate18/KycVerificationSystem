using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace KycVerificationSystem.Services;

/// <summary>Produces a redacted copy of a provider response that is safe to store and display.
/// Names, dates of birth, addresses, contact details, images and long identifiers are removed or masked.</summary>
public static class ResponseSanitizer
{
    private static readonly Regex SensitiveKey = new(
        "name|dob|birth|address|addr|mobile|phone|email|father|mother|spouse|photo|image|pincode|zip|care_of|aadhaar|aadhar|uid|account|signature|qr|gender|relative|token|secret|password",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex LongDigits = new(@"\d{9,}", RegexOptions.Compiled);
    private static readonly Regex PanLike = new(@"\b[A-Z]{5}\d{4}[A-Z]\b", RegexOptions.Compiled);
    private const int MaxChars = 16000;

    public static string? SanitizeJson(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        try
        {
            var node = JsonNode.Parse(body);
            var clean = Clean(node, null, 0);
            var text = clean?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "null";
            return text.Length > MaxChars ? text[..MaxChars] + "\n… (truncated)" : text;
        }
        catch (JsonException)
        {
            return "[provider returned a non-JSON response; body not stored]";
        }
    }

    public static string SanitizeText(string? text, int max = 300)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var t = MaskString(text);
        return t.Length > max ? t[..max] + "…" : t;
    }

    private static JsonNode? Clean(JsonNode? n, string? key, int depth)
    {
        if (n is null) return null;
        if (depth > 8) return JsonValue.Create("[truncated]");
        switch (n)
        {
            case JsonObject o:
                var res = new JsonObject();
                foreach (var kv in o) res[kv.Key] = Clean(kv.Value, kv.Key, depth + 1);
                return res;
            case JsonArray a:
                var arr = new JsonArray();
                foreach (var item in a) arr.Add(Clean(item, key, depth + 1));
                return arr;
            case JsonValue v:
                var sensitive = key is not null && SensitiveKey.IsMatch(key);
                if (v.TryGetValue<string>(out var s))
                    return JsonValue.Create(sensitive ? "[redacted]" : MaskString(s));
                if (v.GetValueKind() == JsonValueKind.Number)
                    return sensitive ? JsonValue.Create("[redacted]") : JsonValue.Create(MaskString(v.ToString()));
                return v.DeepClone();   // booleans / null are kept
        }
        return null;
    }

    private static string MaskString(string s)
    {
        s = LongDigits.Replace(s, m => new string('*', m.Value.Length - 4) + m.Value[^4..]);
        s = PanLike.Replace(s, m => "*****" + m.Value[5..]);
        return s.Length > 200 ? s[..200] + "…" : s;
    }
}

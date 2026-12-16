using System.Text.Json.Nodes;

namespace KycVerificationSystem.Services;

public static class JsonPath
{
    /// <summary>Reads a scalar at a dotted path ("data.status", "items.0.id"). Returns null if absent or not a scalar.</summary>
    public static string? GetString(JsonNode? root, string? path)
    {
        if (root is null || string.IsNullOrWhiteSpace(path)) return null;
        JsonNode? cur = root;
        foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (cur is JsonObject o) cur = o.TryGetPropertyValue(part, out var v) ? v : null;
            else if (cur is JsonArray a && int.TryParse(part, out var i) && i >= 0 && i < a.Count) cur = a[i];
            else return null;
            if (cur is null) return null;
        }
        return cur is JsonValue val ? val.ToString() : null;
    }
}

public static class TemplateRenderer
{
    private static readonly System.Text.RegularExpressions.Regex Placeholder = new(@"\{\{(\w+)\}\}");

    public static string Render(string template, IDictionary<string, string> values, Func<string, string> encode) =>
        Placeholder.Replace(template, m => values.TryGetValue(m.Groups[1].Value, out var v) ? encode(v) : "");

    public static string JsonEncode(string s) => System.Text.Encodings.Web.JavaScriptEncoder.Default.Encode(s);
    public static string UrlEncode(string s) => Uri.EscapeDataString(s);
}

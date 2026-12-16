using System.Globalization;
using System.Text.RegularExpressions;
using KycVerificationSystem.Models;

namespace KycVerificationSystem.Services;

public static class DocumentValidator
{
    public static string Normalize(DocumentDefinition doc, string? raw)
    {
        var s = (raw ?? "").Trim().Replace(" ", "").ToUpperInvariant();
        return doc.StripHyphens ? s.Replace("-", "") : s;
    }

    public static List<string> Validate(DocumentDefinition doc, string normalized, IDictionary<string, string> extras)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(normalized)) errors.Add($"{doc.NumberLabel} is required.");
        else if (!Regex.IsMatch(normalized, doc.Pattern, RegexOptions.None, TimeSpan.FromMilliseconds(200)))
            errors.Add($"{doc.NumberLabel} is not in a valid format ({doc.FormatHint}).");
        else if (doc.ChecksumAadhaar && !VerhoeffValid(normalized))
            errors.Add("Aadhaar number failed the checksum test.");

        foreach (var f in doc.ExtraFields)
        {
            extras.TryGetValue(f.Key, out var v);
            v = (v ?? "").Trim();
            if (f.Key == "ifsc") v = v.ToUpperInvariant();
            extras[f.Key] = v;
            if (v.Length == 0) { if (f.Required) errors.Add($"{f.Label} is required."); continue; }
            if (f.Type == "date")
            {
                if (!DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    || d > DateTime.Today || d.Year < 1900)
                    errors.Add($"{f.Label} is not a valid date.");
            }
            else if (f.Pattern is not null && !Regex.IsMatch(v, f.Pattern, RegexOptions.None, TimeSpan.FromMilliseconds(200)))
                errors.Add($"{f.Label} is not valid{(f.Hint is null ? "" : " (" + f.Hint + ")")}.");
        }
        return errors;
    }

    /// <summary>Shows at most the last 4 characters; shorter identifiers expose fewer.</summary>
    public static string Mask(string normalized)
    {
        var n = normalized.Length;
        var visible = n >= 10 ? 4 : n >= 6 ? 2 : 0;
        return new string('*', n - visible) + normalized[(n - visible)..];
    }

    private static readonly int[,] D = {
        {0,1,2,3,4,5,6,7,8,9},{1,2,3,4,0,6,7,8,9,5},{2,3,4,0,1,7,8,9,5,6},{3,4,0,1,2,8,9,5,6,7},{4,0,1,2,3,9,5,6,7,8},
        {5,9,8,7,6,0,4,3,2,1},{6,5,9,8,7,1,0,4,3,2},{7,6,5,9,8,2,1,0,4,3},{8,7,6,5,9,3,2,1,0,4},{9,8,7,6,5,4,3,2,1,0}};
    private static readonly int[,] P = {
        {0,1,2,3,4,5,6,7,8,9},{1,5,7,6,2,8,3,0,9,4},{5,8,0,3,7,9,6,1,4,2},{8,9,1,6,0,4,3,5,2,7},
        {9,4,5,3,1,2,6,8,7,0},{4,2,8,6,5,7,3,9,0,1},{2,7,9,3,8,0,6,4,1,5},{7,0,4,6,9,1,3,2,5,8}};

    private static bool VerhoeffValid(string num)
    {
        var c = 0; var rev = num.Reverse().ToArray();
        for (var i = 0; i < rev.Length; i++)
        {
            if (!char.IsDigit(rev[i])) return false;
            c = D[c, P[i % 8, rev[i] - '0']];
        }
        return c == 0;
    }
}

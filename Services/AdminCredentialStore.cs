using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KycVerificationSystem.Configuration;
using Microsoft.Extensions.Options;

namespace KycVerificationSystem.Services;

/// <summary>Validates the admin login and lets the admin change the password.
/// Priority: App_Data/admin-credentials.json (written by Change Password) → Admin:PasswordHash → Admin:Password (Development only).
/// This is a file, not a database table, so the single-table rule is kept.</summary>
public class AdminCredentialStore
{
    public const string DefaultDevPassword = "ChangeThis@12345";
    private static readonly object FileLock = new();
    private readonly IOptionsMonitor<AdminOptions> _options;
    private readonly IWebHostEnvironment _env;
    private string FilePath => Path.Combine(_env.ContentRootPath, "App_Data", "admin-credentials.json");

    public AdminCredentialStore(IOptionsMonitor<AdminOptions> options, IWebHostEnvironment env) { _options = options; _env = env; }

    private record Stored(string Username, string PasswordHash);

    private Stored? ReadFile()
    {
        lock (FileLock)
        {
            if (!File.Exists(FilePath)) return null;
            try { return JsonSerializer.Deserialize<Stored>(File.ReadAllText(FilePath)); } catch (JsonException) { return null; }
        }
    }

    public string Username => ReadFile()?.Username is { Length: > 0 } u ? u : _options.CurrentValue.Username;

    public bool IsConfigured =>
        ReadFile() is not null || !string.IsNullOrEmpty(_options.CurrentValue.PasswordHash)
        || (_env.IsDevelopment() && _options.CurrentValue.Password.Length >= 12);

    public bool UsingDefaultDevPassword =>
        ReadFile() is null && string.IsNullOrEmpty(_options.CurrentValue.PasswordHash)
        && _options.CurrentValue.Password == DefaultDevPassword;

    public bool Validate(string? username, string? password)
    {
        username ??= ""; password ??= "";
        var file = ReadFile();
        var opt = _options.CurrentValue;
        var expectedUser = file?.Username is { Length: > 0 } fu ? fu : opt.Username;
        var userOk = FixedEquals(username, expectedUser);
        bool passOk;
        var hash = file?.PasswordHash ?? opt.PasswordHash;
        if (!string.IsNullOrEmpty(hash)) passOk = PasswordHasher.Verify(password, hash);
        else if (_env.IsDevelopment() && opt.Password.Length >= 12) passOk = FixedEquals(password, opt.Password);
        else passOk = false;
        return userOk & passOk;
    }

    public static List<string> CheckPolicy(string pw)
    {
        var e = new List<string>();
        if (pw.Length < 12) e.Add("Password must be at least 12 characters.");
        if (!pw.Any(char.IsUpper)) e.Add("Include an upper-case letter.");
        if (!pw.Any(char.IsLower)) e.Add("Include a lower-case letter.");
        if (!pw.Any(char.IsDigit)) e.Add("Include a digit.");
        if (pw.All(char.IsLetterOrDigit)) e.Add("Include a symbol.");
        if (pw == DefaultDevPassword) e.Add("Choose a password different from the default.");
        return e;
    }

    public void ChangePassword(string newPassword)
    {
        var json = JsonSerializer.Serialize(new Stored(Username, PasswordHasher.Hash(newPassword)));
        lock (FileLock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, FilePath, overwrite: true);
        }
    }

    private static bool FixedEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes(b)));
}

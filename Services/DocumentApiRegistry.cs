using KycVerificationSystem.Configuration;
using Microsoft.Extensions.Options;

namespace KycVerificationSystem.Services;

public enum ApiAvailability { NotIntegrated, CredentialsPending, Configured }

/// <summary>Answers "can this document be verified live right now?" from configuration only.
/// "Configured" means endpoint + credentials are present; it does NOT mean the API has been proven to work.</summary>
public class DocumentApiRegistry
{
    private readonly IOptionsMonitor<KycOptions> _options;
    public DocumentApiRegistry(IOptionsMonitor<KycOptions> options) => _options = options;

    public KycOptions Options => _options.CurrentValue;

    public DocumentApiOptions? GetMapping(string code) =>
        Options.Documents.FirstOrDefault(d => d.Enabled && string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase)
                                              && !string.IsNullOrWhiteSpace(d.Provider) && !string.IsNullOrWhiteSpace(d.Path));

    public ProviderOptions? GetProvider(string name) =>
        Options.Providers.TryGetValue(name, out var p) ? p : null;

    public ProviderEnvironmentOptions? GetEnvironment(string providerName)
    {
        var p = GetProvider(providerName);
        return p is null ? null : (Options.IsProduction ? p.Production : p.Sandbox);
    }

    /// <summary>Returns null when credentials are complete, otherwise a description of what is missing.</summary>
    public string? MissingCredentials(string providerName)
    {
        var p = GetProvider(providerName);
        var env = GetEnvironment(providerName);
        if (p is null || env is null) return $"Provider '{providerName}' is not defined in configuration.";
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(env.BaseUrl)) missing.Add("BaseUrl");
        switch (p.AuthType.ToLowerInvariant())
        {
            case "bearer": if (string.IsNullOrWhiteSpace(env.Token)) missing.Add("Token"); break;
            case "headers":
                if (env.Headers.Count == 0) missing.Add("Headers");
                missing.AddRange(env.Headers.Where(h => string.IsNullOrWhiteSpace(h.Value)).Select(h => "Headers:" + h.Key));
                break;
            case "oauth2clientcredentials":
                if (string.IsNullOrWhiteSpace(env.TokenUrl)) missing.Add("TokenUrl");
                if (string.IsNullOrWhiteSpace(env.ClientId)) missing.Add("ClientId");
                if (string.IsNullOrWhiteSpace(env.ClientSecret)) missing.Add("ClientSecret");
                break;
            default: return $"Unsupported AuthType '{p.AuthType}'.";
        }
        return missing.Count == 0 ? null : $"{Options.Mode} credentials missing: {string.Join(", ", missing)}";
    }

    public ApiAvailability GetAvailability(string code)
    {
        var map = GetMapping(code);
        if (map is null) return ApiAvailability.NotIntegrated;
        return MissingCredentials(map.Provider) is null ? ApiAvailability.Configured : ApiAvailability.CredentialsPending;
    }

    public string ProviderName(string code) => GetMapping(code)?.Provider ?? "—";
}

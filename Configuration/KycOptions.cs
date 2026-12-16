namespace KycVerificationSystem.Configuration;

/// <summary>Bound from the "Kyc" configuration section. Secrets must come from environment variables / user-secrets.</summary>
public class KycOptions
{
    public const string SectionName = "Kyc";

    /// <summary>"Sandbox" or "Production". Selects which credential block of each provider is used.</summary>
    public string Mode { get; set; } = "Sandbox";
    public int TimeoutSeconds { get; set; } = 30;
    /// <summary>Extra attempts for transient failures only (timeouts, network errors, HTTP 5xx).</summary>
    public int MaxRetries { get; set; } = 1;

    public Dictionary<string, ProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<DocumentApiOptions> Documents { get; set; } = new();

    public bool IsProduction => string.Equals(Mode, "Production", StringComparison.OrdinalIgnoreCase);
}

public class ProviderOptions
{
    /// <summary>Bearer | Headers | OAuth2ClientCredentials</summary>
    public string AuthType { get; set; } = "Bearer";
    public ProviderEnvironmentOptions Sandbox { get; set; } = new();
    public ProviderEnvironmentOptions Production { get; set; } = new();
}

public class ProviderEnvironmentOptions
{
    public string BaseUrl { get; set; } = "";
    /// <summary>Bearer token (AuthType = Bearer).</summary>
    public string Token { get; set; } = "";
    /// <summary>OAuth2 client credentials (AuthType = OAuth2ClientCredentials).</summary>
    public string TokenUrl { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    /// <summary>Custom headers (AuthType = Headers), e.g. HyperVerge appId / appKey. All values must be non-empty.</summary>
    public Dictionary<string, string> Headers { get; set; } = new();
}

/// <summary>Maps one catalog document code to one provider endpoint and describes how to read its response.</summary>
public class DocumentApiOptions
{
    public string Code { get; set; } = "";
    public string Provider { get; set; } = "";
    public bool Enabled { get; set; }
    public string Method { get; set; } = "POST";
    /// <summary>Path appended to the provider BaseUrl. May contain {{placeholders}} (URL-encoded).</summary>
    public string Path { get; set; } = "";
    /// <summary>JSON body with {{placeholders}} (JSON-escaped). Keys: documentNumber, plus catalog extra-field keys.</summary>
    public string BodyTemplate { get; set; } = "";
    /// <summary>Dotted JSON path whose value decides the outcome, e.g. "data.status" or "success".</summary>
    public string SuccessPath { get; set; } = "";
    /// <summary>Values of SuccessPath that mean "verified" (case-insensitive). Any other value means "failed".</summary>
    public List<string> SuccessValues { get; set; } = new() { "true" };
    public string ReferencePath { get; set; } = "";
    public string MessagePath { get; set; } = "";
    public string ResponseCodePath { get; set; } = "";
    /// <summary>HTTP statuses the provider uses to say "document invalid / not found". Anything else non-2xx is an API Error.</summary>
    public List<int> FailureHttpStatuses { get; set; } = new();
    /// <summary>Free-text note shown on the dashboard, e.g. whether the mapping was confirmed against provider docs.</summary>
    public string Note { get; set; } = "";
}

public class AdminOptions
{
    public const string SectionName = "Admin";
    public string Username { get; set; } = "admin";
    /// <summary>PBKDF2 hash (see README: run the app with --hash-password). Preferred everywhere.</summary>
    public string PasswordHash { get; set; } = "";
    /// <summary>Plain password: honoured ONLY in the Development environment.</summary>
    public string Password { get; set; } = "";
}

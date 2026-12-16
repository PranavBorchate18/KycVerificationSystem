using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using KycVerificationSystem.Configuration;
using KycVerificationSystem.Models;

namespace KycVerificationSystem.Services;

public enum ApiOutcome { Verified, Failed, ManualReview, ApiError }

public record ApiCallResult(ApiOutcome Outcome, string Message, string Provider,
    string? Reference = null, string? ResponseCode = null, string? SanitizedJson = null)
{
    public string Status => Outcome switch
    {
        ApiOutcome.Verified => VerificationStatuses.Verified,
        ApiOutcome.Failed => VerificationStatuses.Failed,
        ApiOutcome.ManualReview => VerificationStatuses.ManualReview,
        _ => VerificationStatuses.ApiError
    };
}

/// <summary>Typed HTTP client that calls the provider mapped to a document and interprets the real response.
/// Nothing here fabricates a result: "Verified" is only returned when the provider's own response field matches
/// the configured success value; infrastructure problems are reported as API Error, never as Failed.</summary>
public class ProviderApiClient
{
    private readonly HttpClient _http;
    private readonly DocumentApiRegistry _registry;
    private readonly ProviderTokenService _tokens;
    private readonly ILogger<ProviderApiClient> _log;

    public ProviderApiClient(HttpClient http, DocumentApiRegistry registry, ProviderTokenService tokens, ILogger<ProviderApiClient> log)
    {
        _http = http; _registry = registry; _tokens = tokens; _log = log;
        _http.Timeout = Timeout.InfiniteTimeSpan;   // per-request timeout is applied through a CancellationTokenSource
    }

    public async Task<ApiCallResult> VerifyAsync(DocumentApiOptions map, IDictionary<string, string> fields, CancellationToken ct)
    {
        var opts = _registry.Options;
        var provider = _registry.GetProvider(map.Provider);
        var env = _registry.GetEnvironment(map.Provider);
        var missing = _registry.MissingCredentials(map.Provider);
        if (provider is null || env is null || missing is not null)
            return Error(map, missing ?? "Provider is not configured.", null);

        var tokenKey = $"{map.Provider}:{opts.Mode}";
        var oauth = provider.AuthType.Equals("OAuth2ClientCredentials", StringComparison.OrdinalIgnoreCase);
        var refreshed = false;
        var sw = Stopwatch.StartNew();

        for (var attempt = 0; ; attempt++)
        {
            var canRetry = attempt < opts.MaxRetries;
            try
            {
                using var req = new HttpRequestMessage(new HttpMethod(map.Method),
                    env.BaseUrl.TrimEnd('/') + "/" + TemplateRenderer.Render(map.Path, fields, TemplateRenderer.UrlEncode).TrimStart('/'));
                if (!string.IsNullOrWhiteSpace(map.BodyTemplate))
                    req.Content = new StringContent(TemplateRenderer.Render(map.BodyTemplate, fields, TemplateRenderer.JsonEncode),
                        Encoding.UTF8, "application/json");
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                await ApplyAuthAsync(req, provider, env, tokenKey, oauth, ct);

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(opts.TimeoutSeconds));
                using var resp = await _http.SendAsync(req, cts.Token);
                var body = await resp.Content.ReadAsStringAsync(cts.Token);
                var code = (int)resp.StatusCode;
                _log.LogInformation("KYC API {Provider} {Doc} -> HTTP {Status} in {Ms} ms (attempt {Attempt})",
                    map.Provider, map.Code, code, sw.ElapsedMilliseconds, attempt + 1);   // no request/response bodies are logged

                if (code is 401 or 403)
                {
                    if (oauth && !refreshed) { refreshed = true; _tokens.Invalidate(tokenKey); continue; }
                    return Error(map, $"Provider rejected the API credentials (HTTP {code}). Check the {opts.Mode} keys and account permissions.", code.ToString());
                }
                if (code == 429) return Error(map, "Provider rate limit reached (HTTP 429). Try again later.", "429");
                if (code >= 500)
                {
                    if (canRetry) { await Task.Delay(500 * (attempt + 1), ct); continue; }
                    return Error(map, $"Provider server error (HTTP {code}). No verification was performed.", code.ToString());
                }
                return Interpret(map, resp.IsSuccessStatusCode, code, body);
            }
            catch (ProviderAuthException ex) { return Error(map, ex.Message, null); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                if (canRetry) continue;
                return Error(map, $"Provider did not respond within {opts.TimeoutSeconds}s. No verification was performed.", "TIMEOUT");
            }
            catch (HttpRequestException ex)
            {
                _log.LogWarning("KYC API {Provider} network failure: {Type}", map.Provider, ex.GetType().Name);
                if (canRetry) { await Task.Delay(500 * (attempt + 1), ct); continue; }
                return Error(map, "Could not reach the provider (network/DNS/TLS failure). Check the internet connection. No verification was performed.", "NETWORK");
            }
        }
    }

    private async Task ApplyAuthAsync(HttpRequestMessage req, ProviderOptions p, ProviderEnvironmentOptions env, string tokenKey, bool oauth, CancellationToken ct)
    {
        switch (p.AuthType.ToLowerInvariant())
        {
            case "bearer":
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", env.Token); break;
            case "headers":
                foreach (var h in env.Headers) req.Headers.TryAddWithoutValidation(h.Key, h.Value); break;
            case "oauth2clientcredentials":
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _tokens.GetTokenAsync(tokenKey, env, ct)); break;
        }
    }

    private ApiCallResult Interpret(DocumentApiOptions map, bool http2xx, int httpCode, string body)
    {
        JsonNode? json = null;
        try { json = string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body); } catch (System.Text.Json.JsonException) { }
        var safeJson = ResponseSanitizer.SanitizeJson(body);
        var providerMsg = ResponseSanitizer.SanitizeText(JsonPath.GetString(json, map.MessagePath));
        var reference = JsonPath.GetString(json, map.ReferencePath);
        if (reference is { Length: > 100 }) reference = reference[..100];
        var respCode = JsonPath.GetString(json, map.ResponseCodePath) ?? httpCode.ToString();
        if (respCode.Length > 30) respCode = respCode[..30];

        if (!http2xx)
        {
            if (map.FailureHttpStatuses.Contains(httpCode))
                return new(ApiOutcome.Failed,
                    "Provider reported that the document could not be verified" + (providerMsg.Length > 0 ? $": {providerMsg}" : "."),
                    map.Provider, reference, respCode, safeJson);
            return new(ApiOutcome.ApiError,
                $"Provider returned HTTP {httpCode}, which is not a verification result" + (providerMsg.Length > 0 ? $": {providerMsg}" : ". Check the endpoint/body mapping."),
                map.Provider, reference, respCode, safeJson);
        }

        if (json is null)
            return new(ApiOutcome.ManualReview, "Provider returned a response that could not be read. Review manually.", map.Provider, reference, respCode, safeJson);

        var flag = JsonPath.GetString(json, map.SuccessPath);
        if (flag is null)
            return new(ApiOutcome.ManualReview,
                $"Provider responded, but the expected field '{map.SuccessPath}' was missing. The result cannot be trusted; review manually.",
                map.Provider, reference, respCode, safeJson);

        var ok = map.SuccessValues.Any(v => string.Equals(v, flag, StringComparison.OrdinalIgnoreCase));
        return ok
            ? new(ApiOutcome.Verified, "Provider confirmed the document is valid." + (providerMsg.Length > 0 ? $" {providerMsg}" : ""), map.Provider, reference, respCode, safeJson)
            : new(ApiOutcome.Failed, "Provider reported the document as not verified" + (providerMsg.Length > 0 ? $": {providerMsg}" : "."), map.Provider, reference, respCode, safeJson);
    }

    private static ApiCallResult Error(DocumentApiOptions map, string message, string? code) =>
        new(ApiOutcome.ApiError, message, map.Provider, null, code, null);
}

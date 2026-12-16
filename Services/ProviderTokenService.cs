using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using KycVerificationSystem.Configuration;

namespace KycVerificationSystem.Services;

public class ProviderAuthException : Exception
{
    public ProviderAuthException(string message) : base(message) { }
}

/// <summary>OAuth2 client-credentials token generation with in-memory caching and refresh on expiry.</summary>
public class ProviderTokenService
{
    private static readonly ConcurrentDictionary<string, (string Token, DateTime ExpiresUtc)> Cache = new();
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private readonly HttpClient _http;
    private readonly ILogger<ProviderTokenService> _log;

    public ProviderTokenService(HttpClient http, ILogger<ProviderTokenService> log) { _http = http; _log = log; }

    public void Invalidate(string key) => Cache.TryRemove(key, out _);

    public async Task<string> GetTokenAsync(string key, ProviderEnvironmentOptions env, CancellationToken ct)
    {
        if (Cache.TryGetValue(key, out var c) && c.ExpiresUtc > DateTime.UtcNow.AddSeconds(30)) return c.Token;
        await Gate.WaitAsync(ct);
        try
        {
            if (Cache.TryGetValue(key, out c) && c.ExpiresUtc > DateTime.UtcNow.AddSeconds(30)) return c.Token;
            using var req = new HttpRequestMessage(HttpMethod.Post, env.TokenUrl)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = env.ClientId,
                    ["client_secret"] = env.ClientSecret
                })
            };
            using var resp = await _http.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                _log.LogWarning("Token request for {Key} failed with HTTP {Status}", key, (int)resp.StatusCode);
                throw new ProviderAuthException($"Provider token endpoint rejected the credentials (HTTP {(int)resp.StatusCode}).");
            }
            var json = JsonNode.Parse(body);
            var token = JsonPath.GetString(json, "access_token");
            if (string.IsNullOrWhiteSpace(token)) throw new ProviderAuthException("Token endpoint response did not contain access_token.");
            var seconds = int.TryParse(JsonPath.GetString(json, "expires_in"), out var s) ? s : 300;
            Cache[key] = (token, DateTime.UtcNow.AddSeconds(seconds));
            return token;
        }
        finally { Gate.Release(); }
    }
}

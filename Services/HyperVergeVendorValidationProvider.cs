using System.Net.Http.Json;
using System.Text.Json;
using KycVerificationSystem.ViewModels;
using Microsoft.Extensions.Options;

namespace KycVerificationSystem.Services;

/// <summary>
/// Real HyperVerge Vendor Validation integration for PAN, GSTIN, Udyam and Bank Account.
/// This API is asynchronous: StartAsync returns a request reference; RefreshAsync fetches final results.
/// Other document categories are deliberately not marked verified by this provider.
/// </summary>
public sealed class HyperVergeVendorValidationProvider : IDocumentVerificationProvider
{
    private readonly HttpClient _http;
    private readonly HyperVergeOptions _options;
    private readonly ILogger<HyperVergeVendorValidationProvider> _logger;

    public HyperVergeVendorValidationProvider(HttpClient http, IOptions<HyperVergeOptions> options,
        ILogger<HyperVergeVendorValidationProvider> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSeconds, 10, 120));
    }

    public async Task<VerificationResult> StartAsync(VerificationInput input, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.AppKey))
            return new("Manual Review", "HyperVerge credentials are not configured. No external API was called.", "HyperVerge (not configured)");

        var form = input.Form;
        var payload = new Dictionary<string, object?>();
        switch (form.Code)
        {
            case "PAN":
                if (string.IsNullOrWhiteSpace(form.ApplicantName) || form.DateOfBirth is null)
                    throw new ArgumentException("PAN verification requires Name as per PAN and Date of Birth.");
                payload["pan"] = form.DocumentNumber.Trim().ToUpperInvariant();
                payload["nameOnCard"] = form.ApplicantName.Trim();
                payload["dateOfBirth"] = form.DateOfBirth.Value.ToString("dd/MM/yyyy");
                break;
            case "GSTIN":
                payload["gstin"] = form.DocumentNumber.Trim().ToUpperInvariant();
                break;
            case "UDYAM":
                payload["udyamReferenceNumber"] = form.DocumentNumber.Trim().ToUpperInvariant();
                break;
            case "BANK_ACCOUNT":
                if (string.IsNullOrWhiteSpace(form.Ifsc))
                    throw new ArgumentException("Bank Account verification requires IFSC code.");
                payload["accountNumber"] = form.DocumentNumber.Trim();
                payload["ifsc"] = form.Ifsc.Trim().ToUpperInvariant();
                break;
            default:
                return new("Manual Review", "This document is not covered by the configured HyperVerge Vendor Validation API. Use an approved DigiLocker, issuer, OCR or document-specific provider integration. No verification API was called.", "Not configured");
        }

        var transactionId = Guid.NewGuid().ToString("N");
        using var request = new HttpRequestMessage(HttpMethod.Post, Combine(_options.BaseUrl, "/v1/async/vendorValidation"));
        request.Headers.Add("appId", _options.AppId);
        request.Headers.Add("appKey", _options.AppKey);
        request.Headers.Add("transactionid", transactionId);
        request.Content = JsonContent.Create(payload);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("HyperVerge start request failed with HTTP {StatusCode}", (int)response.StatusCode);
                return new("Manual Review", SafeProviderError((int)response.StatusCode), "HyperVerge");
            }

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            var status = GetString(root, "status");
            var actionStatus = GetString(root, "result", "actionStatus");
            var requestId = GetString(root, "metadata", "requestId");
            if (string.Equals(status, "success", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(requestId))
            {
                return new("Pending", "HyperVerge accepted the request. Use Refresh Result to fetch the final provider response.", "HyperVerge", requestId);
            }
            return new("Manual Review", "The provider did not return a usable request reference. Check provider dashboard and API configuration.", "HyperVerge");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new("Manual Review", "HyperVerge request timed out. No document validity conclusion was made.", "HyperVerge");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HyperVerge network error");
            return new("Manual Review", "Could not connect to HyperVerge. Check internet access and provider endpoint. No document validity conclusion was made.", "HyperVerge");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Invalid HyperVerge response JSON");
            return new("Manual Review", "Provider returned an unreadable response. No document validity conclusion was made.", "HyperVerge");
        }
    }

    public async Task<VerificationResult> RefreshAsync(string providerReference, string documentCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.AppKey))
            return new("Manual Review", "HyperVerge credentials are not configured.", "HyperVerge");

        var transactionId = Guid.NewGuid().ToString("N");
        var url = Combine(_options.BaseUrl, "/v1/async/vendorValidation") + "?requestId=" + Uri.EscapeDataString(providerReference);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("appId", _options.AppId);
        request.Headers.Add("appKey", _options.AppKey);
        request.Headers.Add("transactionId", transactionId);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new("Pending", SafeProviderError((int)response.StatusCode), "HyperVerge", providerReference);

            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            var actionStatus = GetString(root, "result", "actionStatus");
            if (string.Equals(actionStatus, "REQUEST_PROCESSING", StringComparison.OrdinalIgnoreCase))
                return new("Pending", "HyperVerge is still processing this request. Refresh again later.", "HyperVerge", providerReference);

            var result = FindNested(root, "result", "apiOutput", "result");
            if (result is null) result = FindNested(root, "result");
            if (result is null)
                return new("Pending", "Final provider result is not available yet. Refresh again later.", "HyperVerge", providerReference);

            var mapped = MapFinalResult(documentCode, result.Value);
            return mapped with { ProviderReference = providerReference };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new("Pending", "Result fetch timed out. Please retry.", "HyperVerge", providerReference);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HyperVerge result fetch failed");
            return new("Pending", "Could not fetch the provider result. Please retry.", "HyperVerge", providerReference);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Invalid HyperVerge result JSON");
            return new("Manual Review", "Provider returned an unreadable result. Manual review is required.", "HyperVerge", providerReference);
        }
    }

    private static VerificationResult MapFinalResult(string code, JsonElement result)
    {
        switch (code)
        {
            case "PAN":
            {
                var node = FindNested(result, "nsdlPanVerificationResult", "result");
                var panStatus = node is null ? null : GetString(node.Value, "panStatus");
                if (IsPositive(panStatus)) return new("Verified", "HyperVerge PAN verification returned an active/valid PAN status.", "HyperVerge");
                if (IsNegative(panStatus)) return new("Failed", "HyperVerge PAN verification returned an inactive/invalid PAN status.", "HyperVerge");
                break;
            }
            case "GSTIN":
            {
                var node = FindNested(result, "GSTINDetailsRetrievalResult", "result", "basicDetails");
                var status = node is null ? null : GetString(node.Value, "registrationStatus");
                if (IsPositive(status)) return new("Verified", "HyperVerge GSTIN response reports an active registration.", "HyperVerge");
                if (IsNegative(status)) return new("Failed", "HyperVerge GSTIN response reports an inactive/cancelled registration.", "HyperVerge");
                break;
            }
            case "UDYAM":
            {
                var node = FindNested(result, "udyamAadhaarVerificationResult", "result");
                var id = node is null ? null : GetString(node.Value, "documentId");
                if (!string.IsNullOrWhiteSpace(id)) return new("Verified", "HyperVerge returned a matching Udyam registration record.", "HyperVerge");
                break;
            }
            case "BANK_ACCOUNT":
            {
                var node = FindNested(result, "checkBankAccountResult", "result");
                if (node is not null && node.Value.TryGetProperty("bankTxnStatus", out var txn) && txn.ValueKind is JsonValueKind.True)
                    return new("Verified", "HyperVerge bank account verification transaction succeeded.", "HyperVerge");
                if (node is not null && node.Value.TryGetProperty("bankTxnStatus", out txn) && txn.ValueKind is JsonValueKind.False)
                    return new("Failed", "HyperVerge bank account verification transaction failed.", "HyperVerge");
                break;
            }
        }
        return new("Manual Review", "Provider returned a response, but the document-specific status could not be safely interpreted. Review the provider dashboard.", "HyperVerge");
    }

    private static bool IsPositive(string? value) => !string.IsNullOrWhiteSpace(value) &&
        (value.Equals("valid", StringComparison.OrdinalIgnoreCase) || value.Equals("active", StringComparison.OrdinalIgnoreCase));

    private static bool IsNegative(string? value) => !string.IsNullOrWhiteSpace(value) &&
        (value.Equals("invalid", StringComparison.OrdinalIgnoreCase) || value.Equals("inactive", StringComparison.OrdinalIgnoreCase) || value.Equals("cancelled", StringComparison.OrdinalIgnoreCase) || value.Equals("deactivated", StringComparison.OrdinalIgnoreCase));

    private static string SafeProviderError(int statusCode) => statusCode switch
    {
        401 => "HyperVerge rejected the credentials. Verify App ID/App Key and product access.",
        404 => "Provider did not find a matching record or request. Review the identifier and provider response.",
        429 => "HyperVerge rate limit reached. Retry later.",
        503 => "Provider source is temporarily unavailable. Retry later; this is not a failed document verification.",
        _ => $"HyperVerge returned HTTP {statusCode}. No document validity conclusion was made."
    };

    private static string Combine(string baseUrl, string path) => baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');

    private static string? GetString(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var part in path)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out var next)) return null;
            current = next;
        }
        return current.ValueKind == JsonValueKind.String ? current.GetString() : current.ToString();
    }

    private static JsonElement? FindNested(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var part in path)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out var next)) return null;
            current = next;
        }
        return current;
    }
}

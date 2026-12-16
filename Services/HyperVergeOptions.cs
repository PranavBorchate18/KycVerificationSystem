namespace KycVerificationSystem.Services;

public sealed class HyperVergeOptions
{
    public string BaseUrl { get; set; } = "https://ind-engine.thomas.hyperverge.co";
    public string AppId { get; set; } = string.Empty;
    public string AppKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 45;
}

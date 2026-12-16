namespace KycVerificationSystem.Services;

public record VerificationInput(string DocumentCode, string DocumentName, string DocumentNumber);
public record VerificationResult(string Status, string Message, string Source, string? ProviderReference = null);

public interface IDocumentVerificationProvider
{
    Task<VerificationResult> VerifyAsync(VerificationInput input, CancellationToken cancellationToken = default);
}

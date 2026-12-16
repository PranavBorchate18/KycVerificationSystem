namespace KycVerificationSystem.Services;

// Demo only. This service does not connect to any government, bank or issuer database.
public class DemoVerificationProvider : IDocumentVerificationProvider
{
    public Task<VerificationResult> VerifyAsync(VerificationInput input, CancellationToken cancellationToken = default)
    {
        var result = new VerificationResult(
            "Manual Review",
            $"Demo verification request recorded for {input.DocumentName}. No external authority database was queried. Connect an authorized provider for a real verification result.",
            "Demo");
        return Task.FromResult(result);
    }
}

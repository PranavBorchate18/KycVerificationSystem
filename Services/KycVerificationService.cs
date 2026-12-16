using KycVerificationSystem.Data;
using KycVerificationSystem.Models;

namespace KycVerificationSystem.Services;

public class KycVerificationService
{
    private readonly KycDbContext _db;
    private readonly IDocumentVerificationProvider _provider;

    public KycVerificationService(KycDbContext db, IDocumentVerificationProvider provider)
    {
        _db = db;
        _provider = provider;
    }

    public async Task<KycVerificationHistory> VerifyAsync(string documentCode, string documentNumber, string verifiedBy, CancellationToken ct)
    {
        var document = DocumentCatalog.All.FirstOrDefault(x => x.Code == documentCode)
            ?? throw new ArgumentException("Invalid document type selected.");
        var normalized = (documentNumber ?? string.Empty).Trim().Replace(" ", "").ToUpperInvariant();
        if (normalized.Length < 3 || normalized.Length > 80)
            throw new ArgumentException("Document number must contain between 3 and 80 characters.");

        var result = await _provider.VerifyAsync(new VerificationInput(document.Code, document.Name, normalized), ct);
        var masked = normalized.Length <= 4
            ? new string('*', normalized.Length)
            : new string('*', normalized.Length - 4) + normalized[^4..];

        var row = new KycVerificationHistory
        {
            DocumentType = document.Name,
            DocumentNumberMasked = masked,
            VerificationStatus = result.Status,
            VerificationResult = result.Message,
            VerificationSource = result.Source,
            VerifiedBy = verifiedBy,
            VerifiedOnUtc = DateTime.UtcNow
        };

        _db.KycVerificationHistory.Add(row);
        await _db.SaveChangesAsync(ct);
        return row;
    }
}

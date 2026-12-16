using KycVerificationSystem.Models;

namespace KycVerificationSystem.ViewModels;

public class DashboardViewModel
{
    public int TotalRequests { get; set; }
    public int Verified { get; set; }
    public int Failed { get; set; }
    public int ManualReview { get; set; }
    public IReadOnlyList<DocumentCatalogItem> Documents { get; set; } = Array.Empty<DocumentCatalogItem>();
}

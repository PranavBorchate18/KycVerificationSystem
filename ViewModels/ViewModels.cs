using KycVerificationSystem.Models;
using KycVerificationSystem.Services;

namespace KycVerificationSystem.ViewModels;

public class DocumentRowViewModel
{
    public DocumentDefinition Doc { get; set; } = null!;
    public ApiAvailability Availability { get; set; }
    public string Provider { get; set; } = "—";
    public string ApiStatusLabel { get; set; } = "";
    public string ApiStatusClass { get; set; } = "";
    public string CredentialsLabel { get; set; } = "";
    public string CredentialsClass { get; set; } = "";
    public string AvailabilityLabel { get; set; } = "";
    public string LastResponse { get; set; } = "—";
    public string? LastStatus { get; set; }
}

public class DashboardViewModel
{
    public List<DocumentRowViewModel> Documents { get; set; } = new();
    public int TotalDocuments => Documents.Count;
    public int ApiIntegrated { get; set; }
    public int ApiNotIntegrated { get; set; }
    public int CredentialsPending { get; set; }
    public int Verified { get; set; }
    public int Failed { get; set; }
    public int Pending { get; set; }
    public int ManualReview { get; set; }
    public int ApiErrors { get; set; }
    public string Mode { get; set; } = "Sandbox";
    public string? DbError { get; set; }
}

public class VerifyViewModel
{
    public DocumentDefinition Doc { get; set; } = null!;
    public ApiAvailability Availability { get; set; }
    public string Provider { get; set; } = "—";
    public string? CredentialsMissing { get; set; }
    public string? MappingNote { get; set; }
    public string Mode { get; set; } = "Sandbox";
    public string? DocumentNumber { get; set; }
    public Dictionary<string, string> Extra { get; set; } = new();
    public bool Consent { get; set; }
    public string? Note { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class HistoryViewModel
{
    public List<Models.KycVerificationHistory> Rows { get; set; } = new();
    public string? Q { get; set; }
    public string Status { get; set; } = "All";
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalRows { get; set; }
    public string? DbError { get; set; }
}

public class DetailsViewModel
{
    public Models.KycVerificationHistory Row { get; set; } = null!;
}

public class ChangePasswordViewModel
{
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}

public class LoginViewModel
{
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? ReturnUrl { get; set; }
    public string? Error { get; set; }
    public bool NotConfigured { get; set; }
}

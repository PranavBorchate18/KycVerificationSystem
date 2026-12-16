using System.ComponentModel.DataAnnotations;

namespace KycVerificationSystem.ViewModels;

public sealed class VerificationRequestViewModel
{
    [Required]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(80, MinimumLength = 3)]
    [Display(Name = "Document Number")]
    public string DocumentNumber { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Name as per document")]
    public string? ApplicantName { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(11)]
    [Display(Name = "Bank IFSC")]
    public string? Ifsc { get; set; }

    [Display(Name = "I confirm that the applicant has given consent for this verification")]
    public bool ConsentConfirmed { get; set; }
}


using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KycVerificationSystem.Models
{
    [Table("KYCVerificationHistory")]
    public class KycVerificationHistory
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [StringLength(80)]
        public string DocumentType { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        public string DocumentNumberMasked { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string VerificationStatus { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string VerificationResult { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string VerificationSource { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        public string VerifiedBy { get; set; } = string.Empty;

        public DateTime VerifiedOnUtc { get; set; }
            = DateTime.UtcNow;
    }
}

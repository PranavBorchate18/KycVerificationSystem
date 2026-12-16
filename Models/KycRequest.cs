using System.ComponentModel.DataAnnotations;
namespace KycVerificationSystem.Models;
public class KycRequest {
 public long Id {get;set;} public int DocumentTypeId {get;set;} public DocumentType? DocumentType {get;set;}
 [Required,MaxLength(120)] public string ApplicantName {get;set;}="";
 [MaxLength(20)] public string? ApplicantMobile {get;set;}
 // Store only encrypted identifier values in production. Demo stores a masked reference only.
 [Required,MaxLength(100)] public string DocumentNumberMasked {get;set;}="";
 [MaxLength(100)] public string? ProviderReference {get;set;}
 [Required,MaxLength(30)] public string Status {get;set;}="Pending";
 [MaxLength(1000)] public string? ResultMessage {get;set;}
 [MaxLength(256)] public string? CreatedBy {get;set;} public DateTime CreatedAtUtc {get;set;}=DateTime.UtcNow;
 public DateTime? VerifiedAtUtc {get;set;} public ICollection<KycVerificationLog> Logs {get;set;}=new List<KycVerificationLog>();
}

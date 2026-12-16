using System.ComponentModel.DataAnnotations;
namespace KycVerificationSystem.Models;
public class KycVerificationLog {
 public long Id {get;set;} public long KycRequestId {get;set;} public KycRequest? KycRequest {get;set;}
 [Required,MaxLength(60)] public string ProviderName {get;set;}="";
 [Required,MaxLength(30)] public string Status {get;set;}="";
 [MaxLength(1000)] public string Message {get;set;}="";
 [MaxLength(100)] public string? ProviderTransactionId {get;set;}
 public DateTime CreatedAtUtc {get;set;}=DateTime.UtcNow;
}

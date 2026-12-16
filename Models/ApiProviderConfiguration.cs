using System.ComponentModel.DataAnnotations;
namespace KycVerificationSystem.Models;
public class ApiProviderConfiguration {
 public int Id {get;set;} [Required,MaxLength(80)] public string ProviderName {get;set;}="";
 [MaxLength(80)] public string DocumentCode {get;set;}=""; [MaxLength(500)] public string? EndpointUrl {get;set;}
 [MaxLength(500)] public string? ApiKeySecretName {get;set;} // reference to secret store; never store plaintext API keys here
 public bool IsEnabled {get;set;} public DateTime UpdatedAtUtc {get;set;}=DateTime.UtcNow;
}

using System.ComponentModel.DataAnnotations;
namespace KycVerificationSystem.Models;
public class DocumentType {
 public int Id {get;set;} [Required,MaxLength(40)] public string Code {get;set;}="";
 [Required,MaxLength(120)] public string Name {get;set;}=""; [MaxLength(60)] public string Category {get;set;}="General";
 public bool RequiresNumber {get;set;}=true; public bool IsActive {get;set;}=true; public int DisplayOrder {get;set;}
 public ICollection<KycRequest> Requests {get;set;}=new List<KycRequest>();
}

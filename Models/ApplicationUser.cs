using Microsoft.AspNetCore.Identity;
namespace KycVerificationSystem.Models;
public class ApplicationUser : IdentityUser { public string? FullName { get; set; } }

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace KycVerificationSystem.Controllers;

public class AdminController : Controller
{
    private readonly IConfiguration _configuration;
    public AdminController(IConfiguration configuration) => _configuration = configuration;

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
    {
        var configuredUser = _configuration["Admin:Username"] ?? "admin";
        var configuredPassword = _configuration["Admin:Password"] ?? string.Empty;
        if (FixedEquals(username ?? "", configuredUser) && configuredPassword.Length >= 12 && FixedEquals(password ?? "", configuredPassword))
        {
            var claims = new[] { new Claim(ClaimTypes.Name, configuredUser), new Claim(ClaimTypes.Role, "Admin") };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }
        ViewBag.Error = "Invalid username or password. Ensure the configured password has at least 12 characters.";
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private static bool FixedEquals(string a, string b)
    {
        var aa = SHA256.HashData(Encoding.UTF8.GetBytes(a));
        var bb = SHA256.HashData(Encoding.UTF8.GetBytes(b));
        return CryptographicOperations.FixedTimeEquals(aa, bb);
    }
}

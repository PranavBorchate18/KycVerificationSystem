using KycVerificationSystem.Data;
using KycVerificationSystem.Models;
using KycVerificationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KycVerificationSystem.Controllers;

[Authorize(Roles = "Admin")]
public class HomeController : Controller
{
    private readonly KycDbContext _db;
    public HomeController(KycDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var rows = _db.KycVerificationHistory.AsNoTracking();
        var vm = new DashboardViewModel
        {
            TotalRequests = await rows.CountAsync(),
            Verified = await rows.CountAsync(x => x.VerificationStatus == "Verified"),
            Failed = await rows.CountAsync(x => x.VerificationStatus == "Failed"),
            ManualReview = await rows.CountAsync(x => x.VerificationStatus == "Manual Review"),
            Documents = DocumentCatalog.All
        };
        return View(vm);
    }
}

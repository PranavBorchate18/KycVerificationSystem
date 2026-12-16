using KycVerificationSystem.Data;
using KycVerificationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KycVerificationSystem.Controllers;

[Authorize(Roles = "Admin")]
public class KycController : Controller
{
    private readonly KycDbContext _db;
    private readonly KycVerificationService _service;
    public KycController(KycDbContext db, KycVerificationService service) { _db = db; _service = service; }

    [HttpGet]
    public IActionResult Verify(string code)
    {
        var document = Models.DocumentCatalog.All.FirstOrDefault(x => x.Code == code);
        return document is null ? NotFound() : View(document);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(string code, string documentNumber, CancellationToken ct)
    {
        try
        {
            var row = await _service.VerifyAsync(code, documentNumber, User.Identity?.Name ?? "Admin", ct);
            return RedirectToAction(nameof(Details), new { id = row.Id });
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Verify), new { code });
        }
    }

    [HttpGet]
    public async Task<IActionResult> History(string? q, string? status)
    {
        var query = _db.KycVerificationHistory.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.DocumentType.Contains(q) || x.DocumentNumberMasked.Contains(q) || x.VerifiedBy.Contains(q));
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.VerificationStatus == status);
        return View(await query.OrderByDescending(x => x.VerifiedOnUtc).Take(500).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        var row = await _db.KycVerificationHistory.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return row is null ? NotFound() : View(row);
    }
}

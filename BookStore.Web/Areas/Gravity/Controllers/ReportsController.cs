using BookStore.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Web.Areas.Gravity.Controllers;

// Lab 5 H: raport wydawców i scalanie duplikatów – ADO.NET zamiast EF Core
[Area("Gravity")]
public class ReportsController(PublisherReportRepository repository) : Controller
{
    // GET /Gravity/Reports?search=harpercollins&top=20
    public async Task<IActionResult> Index(string? search = null, int top = 20)
    {
        top = Math.Clamp(top, 1, 500);
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        ViewBag.Search = search;
        ViewBag.Top = top;
        return View(await repository.GetStatsAsync(search, top));
    }

    // GET /Gravity/Reports/Merge
    public IActionResult Merge() => View();

    // POST /Gravity/Reports/Merge – książki wydawcy fromId przechodzą do toId, fromId jest usuwany
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Merge(int fromId, int toId)
    {
        if (fromId == toId)
        {
            TempData["Error"] = "Wybierz dwóch różnych wydawców.";
            return RedirectToAction(nameof(Merge));
        }
        try
        {
            int moved = await repository.MergePublishersAsync(fromId, toId);
            TempData["Message"] = $"Scalono wydawcę {fromId} z {toId}: przeniesiono {moved} książek, wydawca {fromId} usunięty.";
        }
        catch (InvalidOperationException ex)            // transakcja wycofana – baza bez zmian
        {
            TempData["Error"] = $"{ex.Message} (id {fromId} lub {toId}) – transakcja wycofana.";
        }
        return RedirectToAction(nameof(Merge));
    }
}

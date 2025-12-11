using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.Accountant}")]
public class JournalController(IJournalService journalService) : Controller
{
    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate)
    {
        // Default to current month if no dates provided
        if (!fromDate.HasValue)
        {
            fromDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        }
        if (!toDate.HasValue)
        {
            toDate = DateTime.Now;
        }

        ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");

        var entries = await journalService.GetAllAsync(fromDate, toDate);
        return View(entries);
    }

    public async Task<IActionResult> Details(int id)
    {
        var entry = await journalService.GetByIdAsync(id);
        if (entry == null) return NotFound();

        return View(entry);
    }
}


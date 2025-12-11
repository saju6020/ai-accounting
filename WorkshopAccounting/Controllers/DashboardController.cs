using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Services.Accounting;

namespace WorkshopAccounting.Controllers;

[Authorize]
public class DashboardController(IAccountingService accountingService) : Controller
{
    public async Task<IActionResult> Index(DateTime? from = null, DateTime? to = null)
    {
        var start = from ?? DateTime.Today.AddMonths(-1);
        var end = to ?? DateTime.Today;

        var viewModel = await accountingService.GetDashboardAsync(start, end);

        ViewBag.From = start.ToString("yyyy-MM-dd");
        ViewBag.To = end.ToString("yyyy-MM-dd");

        return View(viewModel);
    }
}


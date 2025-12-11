using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services.Accounting;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin,CompanyManager")]
public class ExpenseCategoriesController(IAccountingService accountingService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var categories = await accountingService.GetExpenseCategoriesAsync();
        return View(categories);
    }

    public IActionResult Create() => View(new ExpenseCategory());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ExpenseCategory category)
    {
        if (!ModelState.IsValid) return View(category);

        await accountingService.AddExpenseCategoryAsync(category);
        return RedirectToAction(nameof(Index));
    }
}


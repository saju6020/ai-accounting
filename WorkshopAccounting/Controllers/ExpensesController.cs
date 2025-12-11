using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services.Accounting;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin,CompanyManager")]
public class ExpensesController(IAccountingService accountingService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var expenses = await accountingService.GetExpensesAsync();

        var total = expenses.Sum(e => e.Amount);
        ViewBag.TotalExpense = total;
        return View(expenses);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateCategories();
        return View(new Expense { Date = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Expense expense)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategories();
            return View(expense);
        }

        await accountingService.AddExpenseAsync(expense);
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategories()
    {
        var categories = await accountingService.GetExpenseCategoriesAsync();
        ViewBag.ExpenseCategoryId = new SelectList(categories, "Id", "Name");
    }
}


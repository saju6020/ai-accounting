using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;
using WorkshopAccounting.Services.Accounting;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin,CompanyManager")]
public class ExpensesController : Controller
{
    private readonly IAccountingService accountingService;
    private readonly IStaffService staffService;
    private readonly ApplicationDbContext dbContext;

    public ExpensesController(IAccountingService accountingService, IStaffService staffService, ApplicationDbContext dbContext)
    {
        this.accountingService = accountingService;
        this.staffService = staffService;
        this.dbContext = dbContext;
    }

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
        await PopulateStaff();
        return View(new Expense { Date = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Expense expense)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategories();
            await PopulateStaff();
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

    private async Task PopulateStaff()
    {
        var staffs = await staffService.GetActiveStaffAsync();
        ViewBag.StaffId = new SelectList(staffs, "Id", "FullName");
    }
}


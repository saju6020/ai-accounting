using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.Accountant}")]
public class AccountsController : Controller
{
    private readonly IAccountService _accountService;

    public AccountsController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    // GET: Accounts
    public async Task<IActionResult> Index()
    {
        var accountsGrouped = await _accountService.GetAccountsGroupedByTypeAsync();
        return View(accountsGrouped);
    }

    // GET: Accounts/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var account = await _accountService.GetByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        return View(account);
    }

    // GET: Accounts/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Accounts/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Code,Name,Type,Description,IsActive")] Account account)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _accountService.CreateAccountAsync(account);
                TempData["SuccessMessage"] = "Account created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        return View(account);
    }

    // GET: Accounts/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var account = await _accountService.GetByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        return View(account);
    }

    // POST: Accounts/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Code,Name,Type,Description,IsActive")] Account account)
    {
        if (id != account.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var (success, errorMessage) = await _accountService.UpdateAccountAsync(account);
            if (success)
            {
                TempData["SuccessMessage"] = "Account updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                ModelState.AddModelError("", errorMessage ?? "An error occurred while updating the account.");
            }
        }
        return View(account);
    }

    // POST: Accounts/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, errorMessage) = await _accountService.DeleteAccountAsync(id);
        if (success)
        {
            TempData["SuccessMessage"] = "Account deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = errorMessage ?? "An error occurred while deleting the account.";
        }
        return RedirectToAction(nameof(Index));
    }
}


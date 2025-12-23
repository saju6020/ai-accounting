using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin,CompanyManager")]
public class StaffController : Controller
{
    private readonly IStaffService staffService;

    public StaffController(IStaffService staffService)
    {
        this.staffService = staffService;
    }

    public async Task<IActionResult> Index()
    {
        var staffs = await staffService.GetAllAsync();
        return View(staffs);
    }

    public IActionResult Create()
    {
        return View(new Staff { JoiningDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Staff staff)
    {
        if (!ModelState.IsValid)
        {
            return View(staff);
        }

        await staffService.CreateAsync(staff);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var staff = await staffService.GetByIdWithExpensesAsync(id);
        if (staff == null)
        {
            return NotFound();
        }

        return View(staff);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var staff = await staffService.GetByIdAsync(id);
        if (staff == null)
        {
            return NotFound();
        }

        return View(staff);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Staff staff)
    {
        if (id != staff.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(staff);
        }

        await staffService.UpdateAsync(staff);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await staffService.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}


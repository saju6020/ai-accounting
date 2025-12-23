using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Controllers;

[Authorize]
public class LeavesController : Controller
{
    private readonly ILeaveService leaveService;
    private readonly IStaffService staffService;

    public LeavesController(ILeaveService leaveService, IStaffService staffService)
    {
        this.leaveService = leaveService;
        this.staffService = staffService;
    }

    [Authorize(Roles = "Admin,CompanyManager,Accountant")]
    public async Task<IActionResult> Index(int? year)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var balances = await leaveService.GetBalancesAsync(targetYear);
        ViewBag.Year = targetYear;
        return View(balances);
    }

    [Authorize(Roles = "Admin,CompanyManager")]
    public async Task<IActionResult> Allocate()
    {
        await LoadStaffDropdownAsync();
        var model = new LeaveAllocationFormViewModel
        {
            Year = DateTime.UtcNow.Year,
            TotalDays = 0
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,CompanyManager")]
    public async Task<IActionResult> Allocate(LeaveAllocationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadStaffDropdownAsync();
            return View(model);
        }

        var allocation = new LeaveAllocation
        {
            StaffId = model.StaffId,
            Year = model.Year,
            TotalDays = model.TotalDays,
            Notes = model.Notes
        };

        var result = await leaveService.CreateAllocationAsync(allocation);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Unable to save allocation.");
            await LoadStaffDropdownAsync();
            return View(model);
        }

        TempData["Success"] = "Leave allocation saved.";
        return RedirectToAction(nameof(Index), new { year = model.Year });
    }

    [Authorize(Roles = "Admin,CompanyManager")]
    public async Task<IActionResult> Record(int id)
    {
        var allocation = await leaveService.GetAllocationWithEntriesAsync(id);
        if (allocation == null)
        {
            return NotFound();
        }

        var model = new LeaveRecordViewModel
        {
            AllocationId = allocation.Id,
            StaffId = allocation.StaffId,
            StaffName = allocation.Staff?.FullName ?? string.Empty,
            Year = allocation.Year,
            Allocated = allocation.TotalDays,
            Remaining = allocation.RemainingDays,
            ExistingEntries = allocation.Entries
                .OrderByDescending(e => e.StartDate)
                .ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,CompanyManager")]
    public async Task<IActionResult> Record(LeaveRecordViewModel model)
    {
        var allocation = await leaveService.GetAllocationWithEntriesAsync(model.AllocationId);
        if (allocation == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateRecordViewModelExtras(model, allocation);
            return View(model);
        }

        var entry = new LeaveEntry
        {
            LeaveAllocationId = model.AllocationId,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            Reason = model.Reason
        };

        var result = await leaveService.RecordLeaveAsync(entry);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not record leave.");
            await PopulateRecordViewModelExtras(model, allocation);
            return View(model);
        }

        TempData["Success"] = "Leave recorded.";
        return RedirectToAction(nameof(Record), new { id = model.AllocationId });
    }

    [Authorize(Roles = "Admin,CompanyManager,Accountant")]
    public async Task<IActionResult> Details(int staffId, int? year)
    {
        var staff = await staffService.GetByIdAsync(staffId);
        if (staff == null)
        {
            return NotFound();
        }

        var targetYear = year ?? DateTime.UtcNow.Year;
        var allocations = await leaveService.GetAllocationsForStaffAsync(staffId, targetYear);

        ViewBag.StaffName = staff.FullName;
        ViewBag.Year = targetYear;
        return View(allocations);
    }

    private async Task LoadStaffDropdownAsync()
    {
        var staff = await staffService.GetActiveStaffAsync();
        ViewBag.StaffList = new SelectList(staff, "Id", "FullName");
    }

    private async Task PopulateRecordViewModelExtras(LeaveRecordViewModel model, LeaveAllocation allocation)
    {
        model.StaffId = allocation.StaffId;
        model.StaffName = allocation.Staff?.FullName ?? string.Empty;
        model.Year = allocation.Year;
        model.Allocated = allocation.TotalDays;
        model.ExistingEntries = allocation.Entries.OrderByDescending(e => e.StartDate).ToList();
        model.Remaining = allocation.RemainingDays;
        await Task.CompletedTask;
    }
}


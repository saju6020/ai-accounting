using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Services;

public class LeaveService : ILeaveService
{
    private readonly ApplicationDbContext dbContext;

    public LeaveService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<List<LeaveBalanceViewModel>> GetBalancesAsync(int year)
    {
        var staff = await dbContext.Staffs.AsNoTracking().OrderBy(s => s.FirstName).ThenBy(s => s.LastName).ToListAsync();
        var allocations = await dbContext.LeaveAllocations
            .Include(a => a.Entries)
            .Where(a => a.Year == year)
            .AsNoTracking()
            .ToListAsync();

        var balances = staff.Select(s =>
        {
            var staffAllocations = allocations.Where(a => a.StaffId == s.Id).ToList();
            var allocated = staffAllocations.Sum(a => a.TotalDays);
            var taken = staffAllocations.Sum(a => a.Entries.Sum(e => e.Days));
            var remaining = allocated - taken;
            var allocationId = staffAllocations.Count == 1 ? staffAllocations.First().Id : (int?)null;

            return new LeaveBalanceViewModel
            {
                StaffId = s.Id,
                StaffName = s.FullName,
                Year = year,
                Allocated = allocated,
                Taken = taken,
                Remaining = remaining,
                AllocationId = allocationId
            };
        }).ToList();

        return balances;
    }

    public Task<List<LeaveAllocation>> GetAllocationsForStaffAsync(int staffId, int? year = null) =>
        dbContext.LeaveAllocations
            .Include(a => a.Entries)
            .Where(a => a.StaffId == staffId && (!year.HasValue || a.Year == year.Value))
            .OrderByDescending(a => a.Year)
            .ToListAsync();

    public Task<LeaveAllocation?> GetAllocationWithEntriesAsync(int allocationId) =>
        dbContext.LeaveAllocations
            .Include(a => a.Staff)
            .Include(a => a.Entries)
            .FirstOrDefaultAsync(a => a.Id == allocationId);

    public async Task<(bool Success, string? Error)> CreateAllocationAsync(LeaveAllocation allocation)
    {
        var exists = await dbContext.LeaveAllocations.AnyAsync(a => a.StaffId == allocation.StaffId && a.Year == allocation.Year);
        if (exists)
        {
            return (false, "An allocation for this staff and year already exists.");
        }

        allocation.CreatedAt = DateTime.UtcNow;
        dbContext.LeaveAllocations.Add(allocation);
        await dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAllocationAsync(LeaveAllocation allocation)
    {
        var existing = await dbContext.LeaveAllocations.FirstOrDefaultAsync(a => a.Id == allocation.Id);
        if (existing == null)
        {
            return (false, "Allocation not found.");
        }

        existing.TotalDays = allocation.TotalDays;
        existing.Notes = allocation.Notes;
        await dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RecordLeaveAsync(LeaveEntry entry)
    {
        var allocation = await dbContext.LeaveAllocations
            .Include(a => a.Entries)
            .FirstOrDefaultAsync(a => a.Id == entry.LeaveAllocationId);

        if (allocation == null)
        {
            return (false, "Allocation not found.");
        }

        if (entry.StartDate.Date > entry.EndDate.Date)
        {
            return (false, "Start date cannot be after end date.");
        }

        if (entry.StartDate.Year != allocation.Year || entry.EndDate.Year != allocation.Year)
        {
            return (false, "Leave dates must be within the allocation year.");
        }

        var days = (decimal)(entry.EndDate.Date - entry.StartDate.Date).TotalDays + 1;

        if (days <= 0)
        {
            return (false, "Leave days must be greater than zero.");
        }

        var remaining = allocation.RemainingDays;
        if (days > remaining)
        {
            return (false, $"Not enough leave balance. Remaining: {remaining:N2} days.");
        }

        entry.Days = days;
        entry.StaffId = allocation.StaffId;
        entry.CreatedAt = DateTime.UtcNow;

        dbContext.LeaveEntries.Add(entry);
        await dbContext.SaveChangesAsync();
        return (true, null);
    }

    public Task<List<LeaveEntry>> GetEntriesForStaffYearAsync(int staffId, int year) =>
        dbContext.LeaveEntries
            .Include(e => e.LeaveAllocation)
            .Where(e => e.StaffId == staffId && e.StartDate.Year == year)
            .OrderByDescending(e => e.StartDate)
            .ToListAsync();
}


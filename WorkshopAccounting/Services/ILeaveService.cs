using WorkshopAccounting.Models;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Services;

public interface ILeaveService
{
    Task<List<LeaveBalanceViewModel>> GetBalancesAsync(int year);
    Task<List<LeaveAllocation>> GetAllocationsForStaffAsync(int staffId, int? year = null);
    Task<LeaveAllocation?> GetAllocationWithEntriesAsync(int allocationId);
    Task<(bool Success, string? Error)> CreateAllocationAsync(LeaveAllocation allocation);
    Task<(bool Success, string? Error)> UpdateAllocationAsync(LeaveAllocation allocation);
    Task<(bool Success, string? Error)> RecordLeaveAsync(LeaveEntry entry);
    Task<List<LeaveEntry>> GetEntriesForStaffYearAsync(int staffId, int year);
}


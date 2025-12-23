using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IStaffService
{
    Task<List<Staff>> GetAllAsync();
    Task<Staff?> GetByIdAsync(int id);
    Task<Staff?> GetByIdWithExpensesAsync(int id);
    Task<Staff> CreateAsync(Staff staff);
    Task<Staff> UpdateAsync(Staff staff);
    Task<bool> DeleteAsync(int id);
    Task<List<Staff>> GetActiveStaffAsync();
}


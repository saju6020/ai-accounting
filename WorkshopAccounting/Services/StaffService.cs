using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class StaffService : IStaffService
{
    private readonly IGenericRepository<Staff> staffRepository;
    private readonly ApplicationDbContext dbContext;

    public StaffService(IGenericRepository<Staff> staffRepository, ApplicationDbContext dbContext)
    {
        this.staffRepository = staffRepository;
        this.dbContext = dbContext;
    }

    public Task<List<Staff>> GetAllAsync() =>
        staffRepository
            .Query()
            .OrderBy(s => s.FirstName)
            .ThenBy(s => s.LastName)
            .ToListAsync();

    public Task<Staff?> GetByIdAsync(int id) =>
        staffRepository
            .Query()
            .FirstOrDefaultAsync(s => s.Id == id);

    public Task<Staff?> GetByIdWithExpensesAsync(int id) =>
        dbContext.Staffs
            .Include(s => s.Expenses)
                .ThenInclude(e => e.Category)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<Staff> CreateAsync(Staff staff)
    {
        staff.CreatedAt = DateTime.UtcNow;
        staffRepository.Add(staff);
        await staffRepository.SaveChangesAsync();
        return staff;
    }

    public async Task<Staff> UpdateAsync(Staff staff)
    {
        staffRepository.Update(staff);
        await staffRepository.SaveChangesAsync();
        return staff;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var staff = await GetByIdAsync(id);
        if (staff == null)
            return false;

        staffRepository.Remove(staff);
        await staffRepository.SaveChangesAsync();
        return true;
    }

    public Task<List<Staff>> GetActiveStaffAsync() =>
        staffRepository
            .Query()
            .Where(s => s.IsActive)
            .OrderBy(s => s.FirstName)
            .ThenBy(s => s.LastName)
            .ToListAsync();
}


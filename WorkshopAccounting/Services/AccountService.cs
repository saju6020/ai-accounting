using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public class AccountService : IAccountService
{
    private readonly ApplicationDbContext _context;

    public AccountService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Account>> GetAllAsync()
    {
        return await _context.Accounts
            .OrderBy(a => a.Type)
            .ThenBy(a => a.Code)
            .ToListAsync();
    }

    public async Task<List<Account>> GetActiveAccountsAsync()
    {
        return await _context.Accounts
            .Where(a => a.IsActive)
            .OrderBy(a => a.Type)
            .ThenBy(a => a.Code)
            .ToListAsync();
    }

    public async Task<Account?> GetByIdAsync(int id)
    {
        return await _context.Accounts
            .Include(a => a.JournalEntryLines)
                .ThenInclude(l => l.JournalEntry)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Account?> GetByCodeAsync(string code)
    {
        return await _context.Accounts
            .FirstOrDefaultAsync(a => a.Code == code);
    }

    public async Task<Account> CreateAccountAsync(Account account)
    {
        // Check if code already exists
        var existingAccount = await GetByCodeAsync(account.Code);
        if (existingAccount != null)
        {
            throw new InvalidOperationException($"Account with code '{account.Code}' already exists.");
        }

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();
        return account;
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateAccountAsync(Account account)
    {
        var existingAccount = await GetByIdAsync(account.Id);
        if (existingAccount == null)
        {
            return (false, "Account not found.");
        }

        // Check if code is being changed and if new code already exists
        if (existingAccount.Code != account.Code)
        {
            var codeExists = await GetByCodeAsync(account.Code);
            if (codeExists != null)
            {
                return (false, $"Account with code '{account.Code}' already exists.");
            }
        }

        // Check if account is being deactivated and has journal entries
        if (!account.IsActive && existingAccount.IsActive)
        {
            var hasJournalEntries = await _context.JournalEntryLines
                .AnyAsync(l => l.AccountId == account.Id);
            
            if (hasJournalEntries)
            {
                return (false, "Cannot deactivate account that has journal entries. Account is in use.");
            }
        }

        existingAccount.Code = account.Code;
        existingAccount.Name = account.Name;
        existingAccount.Type = account.Type;
        existingAccount.Description = account.Description;
        existingAccount.IsActive = account.IsActive;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAccountAsync(int id)
    {
        var account = await GetByIdAsync(id);
        if (account == null)
        {
            return (false, "Account not found.");
        }

        // Check if account has journal entries
        var hasJournalEntries = await _context.JournalEntryLines
            .AnyAsync(l => l.AccountId == id);
        
        if (hasJournalEntries)
        {
            return (false, "Cannot delete account that has journal entries. Account is in use.");
        }

        _context.Accounts.Remove(account);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<List<Account>> GetAccountsByTypeAsync(AccountType type)
    {
        return await _context.Accounts
            .Where(a => a.Type == type)
            .OrderBy(a => a.Code)
            .ToListAsync();
    }

    public async Task<Dictionary<AccountType, List<Account>>> GetAccountsGroupedByTypeAsync()
    {
        var accounts = await GetAllAsync();
        return accounts
            .GroupBy(a => a.Type)
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}


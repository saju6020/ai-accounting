using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IAccountService
{
    Task<List<Account>> GetAllAsync();
    Task<List<Account>> GetActiveAccountsAsync();
    Task<Account?> GetByIdAsync(int id);
    Task<Account?> GetByCodeAsync(string code);
    Task<Account> CreateAccountAsync(Account account);
    Task<(bool Success, string? ErrorMessage)> UpdateAccountAsync(Account account);
    Task<(bool Success, string? ErrorMessage)> DeleteAccountAsync(int id);
    Task<List<Account>> GetAccountsByTypeAsync(AccountType type);
    Task<Dictionary<AccountType, List<Account>>> GetAccountsGroupedByTypeAsync();
}


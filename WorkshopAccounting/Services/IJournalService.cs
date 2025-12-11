using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

/// <summary>
/// Journal Service - Handles double-entry bookkeeping journal entries
/// Automatically creates journal entries for all financial transactions
/// </summary>
public interface IJournalService
{
    Task<List<JournalEntry>> GetAllAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task<JournalEntry?> GetByIdAsync(int id);
    Task<JournalEntry?> GetByEntryNumberAsync(string entryNumber);
    Task<string> GenerateEntryNumberAsync();
    
    // Manual journal entry creation
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateManualEntryAsync(JournalEntry entry, List<JournalEntryLine> lines);
    
    // Automatic journal entry creation (called by other services)
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateInvoiceEntryAsync(Invoice invoice);
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreatePaymentReceivedEntryAsync(Payment payment);
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateBillEntryAsync(Bill bill);
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreatePaymentMadeEntryAsync(Payment payment);
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateProductPurchaseEntryAsync(ProductTransaction transaction);
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateProductSaleEntryAsync(ProductTransaction transaction);
    Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateExpenseEntryAsync(Expense expense);
    
    Task<List<Account>> GetAccountsAsync();
    Task<Account?> GetAccountByTypeAsync(AccountType accountType);
}


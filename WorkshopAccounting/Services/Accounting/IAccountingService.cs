using WorkshopAccounting.Models;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Services.Accounting;

/// <summary>
/// Central accounting service for all financial activity.
/// Works generically with any product type - doesn't care about machines, spare parts, etc.
/// Handles: Product buy/sell transactions and Expense tracking.
/// </summary>
public interface IAccountingService
{
    // Generic product transactions (buy/sell for any product type)
    Task<(bool Success, string? ErrorMessage)> RecordProductTransactionAsync(ProductTransaction transaction);
    
    // Expense management (for tracking expenses like salary, rent, transport, etc.)
    Task<List<Expense>> GetExpensesAsync();
    Task AddExpenseAsync(Expense expense);
    Task<List<ExpenseCategory>> GetExpenseCategoriesAsync();
    Task AddExpenseCategoryAsync(ExpenseCategory category);

    // Dashboard summary (aggregates all product transactions and expenses)
    Task<DashboardViewModel> GetDashboardAsync(DateTime from, DateTime to);
}

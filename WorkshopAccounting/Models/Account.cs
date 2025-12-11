using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Chart of Accounts - defines all accounts used in double-entry bookkeeping
/// </summary>
public class Account
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty; // e.g., "1001", "4001"

    [Required]
    [MaxLength(128)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public AccountType Type { get; set; }

    [MaxLength(256)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<JournalEntryLine> JournalEntryLines { get; set; } = new List<JournalEntryLine>();
}

public enum AccountType
{
    // Assets (1000-1999)
    Asset = 1000,
    Cash = 1001,
    Bank = 1002,
    AccountsReceivable = 1003,
    Inventory = 1004,
    
    // Liabilities (2000-2999)
    Liability = 2000,
    AccountsPayable = 2001,
    
    // Equity (3000-3999)
    Equity = 3000,
    Capital = 3001,
    RetainedEarnings = 3002,
    
    // Revenue (4000-4999)
    Revenue = 4000,
    SalesRevenue = 4001,
    OtherIncome = 4002,
    
    // Expenses (5000-5999)
    Expense = 5000,
    CostOfGoodsSold = 5001,
    OperatingExpense = 5002,
    SalaryExpense = 5003,
    RentExpense = 5004,
    TransportExpense = 5005,
    OtherExpense = 5006
}


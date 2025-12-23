using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class JournalService(
    IGenericRepository<JournalEntry> journalEntryRepository,
    IGenericRepository<JournalEntryLine> journalEntryLineRepository,
    ApplicationDbContext dbContext) : IJournalService
{
    public Task<List<JournalEntry>> GetAllAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        IQueryable<JournalEntry> query = dbContext.JournalEntries
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account);
        
        if (fromDate.HasValue)
        {
            query = query.Where(j => j.EntryDate >= fromDate.Value);
        }
        
        if (toDate.HasValue)
        {
            query = query.Where(j => j.EntryDate <= toDate.Value);
        }
        
        return query
            .OrderByDescending(j => j.EntryDate)
            .ThenByDescending(j => j.Id)
            .ToListAsync();
    }

    public Task<JournalEntry?> GetByIdAsync(int id) =>
        dbContext.JournalEntries
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account)
            .FirstOrDefaultAsync(j => j.Id == id);

    public async Task<JournalEntry?> GetByEntryNumberAsync(string entryNumber) =>
        await dbContext.JournalEntries
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account)
            .FirstOrDefaultAsync(j => j.EntryNumber == entryNumber);

    public async Task<string> GenerateEntryNumberAsync()
    {
        var year = DateTime.Now.Year;
        var lastEntry = await journalEntryRepository
            .Query()
            .Where(j => j.EntryNumber.StartsWith($"JE-{year}-"))
            .OrderByDescending(j => j.EntryNumber)
            .FirstOrDefaultAsync();

        if (lastEntry == null)
        {
            return $"JE-{year}-001";
        }

        var lastNumber = int.Parse(lastEntry.EntryNumber.Split('-').Last());
        return $"JE-{year}-{(lastNumber + 1):D3}";
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateManualEntryAsync(
        JournalEntry entry, List<JournalEntryLine> lines)
    {
        if (lines == null || lines.Count < 2)
        {
            return (false, null, "At least 2 lines are required (one debit, one credit).");
        }

        var totalDebit = lines.Sum(l => l.DebitAmount);
        var totalCredit = lines.Sum(l => l.CreditAmount);

        if (totalDebit != totalCredit)
        {
            return (false, null, $"Journal entry is not balanced. Debits: {totalDebit:N2}, Credits: {totalCredit:N2}");
        }

        if (string.IsNullOrEmpty(entry.EntryNumber))
        {
            entry.EntryNumber = await GenerateEntryNumberAsync();
        }

        entry.Type = JournalEntryType.Manual;
        journalEntryRepository.Add(entry);
        await journalEntryRepository.SaveChangesAsync();

        foreach (var line in lines)
        {
            line.JournalEntryId = entry.Id;
            journalEntryLineRepository.Add(line);
        }

        await journalEntryRepository.SaveChangesAsync();
        return (true, entry, null);
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateInvoiceEntryAsync(Invoice invoice)
    {
        var salesRevenueAccount = await GetAccountByTypeAsync(AccountType.SalesRevenue);
        var accountsReceivableAccount = await GetAccountByTypeAsync(AccountType.AccountsReceivable);
        
        if (salesRevenueAccount == null || accountsReceivableAccount == null)
        {
            return (false, null, "Required accounts not found. Please ensure accounts are seeded.");
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = invoice.InvoiceDate,
            Description = $"Invoice {invoice.InvoiceNumber} - {invoice.CustomerName}",
            Reference = invoice.InvoiceNumber,
            Type = JournalEntryType.Invoice
        };

        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = accountsReceivableAccount.Id,
                Description = $"Accounts Receivable - Invoice {invoice.InvoiceNumber}",
                DebitAmount = invoice.TotalAmount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = salesRevenueAccount.Id,
                Description = $"Sales Revenue - Invoice {invoice.InvoiceNumber}",
                DebitAmount = 0,
                CreditAmount = invoice.SubTotal
            }
        };

        // Find the sales revenue line (index 1)
        var salesRevenueLine = lines.Count > 1 ? lines[1] : null;

        // Add tax if applicable
        if (invoice.Tax > 0)
        {
            var taxAccount = await GetAccountByTypeAsync(AccountType.OtherExpense);
            if (taxAccount != null)
            {
                lines.Add(new JournalEntryLine
                {
                    AccountId = taxAccount.Id,
                    Description = $"Tax - Invoice {invoice.InvoiceNumber}",
                    DebitAmount = invoice.Tax,
                    CreditAmount = 0
                });
                if (salesRevenueLine != null)
                {
                    salesRevenueLine.CreditAmount = invoice.SubTotal - invoice.Tax; // Adjust sales revenue
                }
            }
        }

        // Adjust for discount
        if (invoice.Discount > 0 && salesRevenueLine != null)
        {
            salesRevenueLine.CreditAmount -= invoice.Discount;
        }

        // Rebalance: ensure debits = credits
        var totalDebit = lines.Sum(l => l.DebitAmount);
        var totalCredit = lines.Sum(l => l.CreditAmount);
        if (totalDebit != totalCredit && salesRevenueLine != null)
        {
            salesRevenueLine.CreditAmount += (totalDebit - totalCredit);
        }

        return await CreateManualEntryAsync(entry, lines);
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreatePaymentReceivedEntryAsync(Payment payment)
    {
        var cashAccount = await GetAccountByTypeAsync(AccountType.Cash);
        var accountsReceivableAccount = await GetAccountByTypeAsync(AccountType.AccountsReceivable);
        
        if (cashAccount == null || accountsReceivableAccount == null)
        {
            return (false, null, "Required accounts not found.");
        }

        // Determine which account to debit based on payment method
        int debitAccountId = payment.Method == PaymentMethod.Cash ? cashAccount.Id : 
                           (await GetAccountByTypeAsync(AccountType.Bank))?.Id ?? cashAccount.Id;

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = payment.PaymentDate,
            Description = $"Payment Received - {payment.ReferenceNumber ?? "N/A"}",
            Reference = payment.InvoiceId.HasValue ? $"INV-{payment.InvoiceId}" : null,
            Type = JournalEntryType.PaymentReceived
        };

        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = debitAccountId,
                Description = $"Payment Received - {payment.Method}",
                DebitAmount = payment.Amount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = accountsReceivableAccount.Id,
                Description = $"Accounts Receivable - Payment",
                DebitAmount = 0,
                CreditAmount = payment.Amount
            }
        };

        return await CreateManualEntryAsync(entry, lines);
    }

    /// <summary>
    /// Create journal entry for Bill (only for Purchase/Expense bills, NOT PaymentRequest bills)
    /// PaymentRequest bills are created from Invoices and don't need journal entries
    /// (the sale was already recorded when Invoice was created)
    /// </summary>
    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateBillEntryAsync(Bill bill)
    {
        // Skip journal entry for PaymentRequest bills (created from invoices)
        // The sale was already recorded when the Invoice was created
        if (bill.Type == BillType.PaymentRequest)
        {
            return (true, null, "PaymentRequest bills don't require journal entries. Sale was already recorded with Invoice.");
        }

        var expenseAccount = await GetAccountByTypeAsync(AccountType.OperatingExpense);
        var accountsPayableAccount = await GetAccountByTypeAsync(AccountType.AccountsPayable);
        
        if (expenseAccount == null || accountsPayableAccount == null)
        {
            return (false, null, "Required accounts not found.");
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = bill.BillDate,
            Description = $"Bill {bill.BillNumber} - {bill.CustomerName}",
            Reference = bill.BillNumber,
            Type = JournalEntryType.Bill
        };

        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = expenseAccount.Id,
                Description = $"Expense - Bill {bill.BillNumber}",
                DebitAmount = bill.TotalAmount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = accountsPayableAccount.Id,
                Description = $"Accounts Payable - Bill {bill.BillNumber}",
                DebitAmount = 0,
                CreditAmount = bill.TotalAmount
            }
        };

        return await CreateManualEntryAsync(entry, lines);
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreatePaymentMadeEntryAsync(Payment payment)
    {
        var cashAccount = await GetAccountByTypeAsync(AccountType.Cash);
        var accountsPayableAccount = await GetAccountByTypeAsync(AccountType.AccountsPayable);
        
        if (cashAccount == null || accountsPayableAccount == null)
        {
            return (false, null, "Required accounts not found.");
        }

        int creditAccountId = payment.Method == PaymentMethod.Cash ? cashAccount.Id : 
                             (await GetAccountByTypeAsync(AccountType.Bank))?.Id ?? cashAccount.Id;

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = payment.PaymentDate,
            Description = $"Payment Made - {payment.ReferenceNumber ?? "N/A"}",
            Reference = payment.BillId.HasValue ? $"BILL-{payment.BillId}" : null,
            Type = JournalEntryType.PaymentMade
        };

        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = accountsPayableAccount.Id,
                Description = $"Accounts Payable - Payment",
                DebitAmount = payment.Amount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = creditAccountId,
                Description = $"Payment Made - {payment.Method}",
                DebitAmount = 0,
                CreditAmount = payment.Amount
            }
        };

        return await CreateManualEntryAsync(entry, lines);
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateProductPurchaseEntryAsync(ProductTransaction transaction)
    {
        var inventoryAccount = await GetAccountByTypeAsync(AccountType.Inventory);
        var cashAccount = await GetAccountByTypeAsync(AccountType.Cash);
        
        if (inventoryAccount == null || cashAccount == null)
        {
            return (false, null, "Required accounts not found.");
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = transaction.Date,
            Description = $"Product Purchase - {transaction.Counterparty ?? "N/A"}",
            Reference = $"PT-{transaction.Id}",
            Type = JournalEntryType.ProductPurchase
        };

        var totalAmount = transaction.TotalAmount;
        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = inventoryAccount.Id,
                Description = $"Inventory - {transaction.Counterparty ?? "Purchase"}",
                DebitAmount = totalAmount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = cashAccount.Id,
                Description = $"Cash - Product Purchase",
                DebitAmount = 0,
                CreditAmount = totalAmount
            }
        };

        return await CreateManualEntryAsync(entry, lines);
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateProductSaleEntryAsync(ProductTransaction transaction)
    {
        var cashAccount = await GetAccountByTypeAsync(AccountType.Cash);
        var salesRevenueAccount = await GetAccountByTypeAsync(AccountType.SalesRevenue);
        var cogsAccount = await GetAccountByTypeAsync(AccountType.CostOfGoodsSold);
        var inventoryAccount = await GetAccountByTypeAsync(AccountType.Inventory);
        
        if (cashAccount == null || salesRevenueAccount == null || cogsAccount == null || inventoryAccount == null)
        {
            return (false, null, "Required accounts not found.");
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = transaction.Date,
            Description = $"Product Sale - {transaction.Counterparty ?? "N/A"}",
            Reference = $"PT-{transaction.Id}",
            Type = JournalEntryType.ProductSale
        };

        var saleAmount = transaction.SellPrice * transaction.Quantity;
        var costAmount = (transaction.BuyPrice + transaction.RepairPrice) * transaction.Quantity;

        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = cashAccount.Id,
                Description = $"Cash - Product Sale",
                DebitAmount = saleAmount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = salesRevenueAccount.Id,
                Description = $"Sales Revenue - Product Sale",
                DebitAmount = 0,
                CreditAmount = saleAmount
            },
            new()
            {
                AccountId = cogsAccount.Id,
                Description = $"Cost of Goods Sold",
                DebitAmount = costAmount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = inventoryAccount.Id,
                Description = $"Inventory - Product Sale",
                DebitAmount = 0,
                CreditAmount = costAmount
            }
        };

        return await CreateManualEntryAsync(entry, lines);
    }

    public async Task<(bool Success, JournalEntry? Entry, string? ErrorMessage)> CreateExpenseEntryAsync(Expense expense)
    {
        var expenseAccount = await GetAccountByTypeAsync(AccountType.OperatingExpense);
        var cashAccount = await GetAccountByTypeAsync(AccountType.Cash);
        
        if (expenseAccount == null || cashAccount == null)
        {
            return (false, null, "Required accounts not found.");
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(),
            EntryDate = expense.Date,
            Description = $"Expense - {expense.PaidTo ?? "N/A"}",
            Reference = $"EXP-{expense.Id}",
            Type = JournalEntryType.Expense
        };

        var lines = new List<JournalEntryLine>
        {
            new()
            {
                AccountId = expenseAccount.Id,
                Description = $"Expense - {expense.PaidTo ?? "N/A"}",
                DebitAmount = expense.Amount,
                CreditAmount = 0
            },
            new()
            {
                AccountId = cashAccount.Id,
                Description = $"Cash - Expense Payment",
                DebitAmount = 0,
                CreditAmount = expense.Amount
            }
        };

        return await CreateManualEntryAsync(entry, lines);
    }

    public Task<List<Account>> GetAccountsAsync() =>
        dbContext.Accounts
            .Where(a => a.IsActive)
            .OrderBy(a => a.Code)
            .ToListAsync();

    public async Task<Account?> GetAccountByTypeAsync(AccountType accountType) =>
        await dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Type == accountType && a.IsActive);
}


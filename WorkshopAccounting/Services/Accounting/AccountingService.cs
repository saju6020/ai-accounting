using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Services.Accounting;

/// <summary>
/// Central accounting service that works generically with any product type.
/// Handles: Product buy/sell transactions and Expense tracking.
/// </summary>
public class AccountingService(
    IGenericRepository<ProductTransaction> productTransactionRepository,
    IGenericRepository<Product> productRepository,
    IGenericRepository<Expense> expenseRepository,
    IGenericRepository<ExpenseCategory> expenseCategoryRepository,
    IGenericRepository<Invoice> invoiceRepository,
    IGenericRepository<Bill> billRepository,
    IGenericRepository<Payment> paymentRepository,
    IGenericRepository<Purchase> purchaseRepository,
    IJournalService journalService,
    IInventoryService inventoryService) : IAccountingService
{
    // Generic product transaction - works for any product type (machines, spare parts, etc.)
    public async Task<(bool Success, string? ErrorMessage)> RecordProductTransactionAsync(ProductTransaction transaction)
    {
        var product = await productRepository.GetByIdAsync(transaction.ProductId);
        if (product == null)
        {
            return (false, "Select a valid product.");
        }

        // Save transaction first to get ID
        productTransactionRepository.Add(transaction);
        await productTransactionRepository.SaveChangesAsync();

        // Handle stock adjustments using inventory service
        if (transaction.Type == ProductTransactionType.Sell)
        {
            var (success, errorMessage) = await inventoryService.RecordStockOutAsync(
                productId: transaction.ProductId,
                quantity: transaction.Quantity,
                referenceNumber: $"PT-{transaction.Id}",
                description: $"Product Sale - {transaction.Counterparty ?? "N/A"}",
                challanId: null,
                invoiceId: null
            );
            if (!success)
            {
                // Rollback transaction if stock update fails
                productTransactionRepository.Remove(transaction);
                await productTransactionRepository.SaveChangesAsync();
                return (false, errorMessage ?? "Not enough stock available for this sale.");
            }
        }
        else if (transaction.Type == ProductTransactionType.Buy)
        {
            // Increase stock on purchase
            var (success, errorMessage) = await inventoryService.RecordStockInAsync(
                productId: transaction.ProductId,
                quantity: transaction.Quantity,
                referenceNumber: $"PT-{transaction.Id}",
                description: $"Product Purchase - {transaction.Counterparty ?? "N/A"}",
                productTransactionId: transaction.Id
            );
            if (!success)
            {
                // Rollback transaction if stock update fails
                productTransactionRepository.Remove(transaction);
                await productTransactionRepository.SaveChangesAsync();
                return (false, errorMessage ?? "Failed to record stock in.");
            }
        }

        // Create journal entry based on transaction type
        if (transaction.Type == ProductTransactionType.Buy)
        {
            await journalService.CreateProductPurchaseEntryAsync(transaction);
        }
        else if (transaction.Type == ProductTransactionType.Sell)
        {
            await journalService.CreateProductSaleEntryAsync(transaction);
        }

        return (true, null);
    }

    // Expense management
    public Task<List<Expense>> GetExpensesAsync() =>
        expenseRepository
            .Query(e => e.Category, e => e.Staff)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .ToListAsync();

    public async Task AddExpenseAsync(Expense expense)
    {
        expenseRepository.Add(expense);
        await expenseRepository.SaveChangesAsync();

        // Create journal entry for expense
        await journalService.CreateExpenseEntryAsync(expense);
    }

    public Task<List<ExpenseCategory>> GetExpenseCategoriesAsync() =>
        expenseCategoryRepository
            .Query()
            .OrderBy(c => c.Name)
            .ToListAsync();

    public async Task AddExpenseCategoryAsync(ExpenseCategory category)
    {
        expenseCategoryRepository.Add(category);
        await expenseCategoryRepository.SaveChangesAsync();
    }

    // Dashboard - aggregates invoices, bills, purchases, and expenses
    public async Task<DashboardViewModel> GetDashboardAsync(DateTime from, DateTime to)
    {
        // Get Purchase data (actual product purchases)
        var purchases = await purchaseRepository
            .Query()
            .Where(p => p.PurchaseDate >= from && p.PurchaseDate <= to)
            .ToListAsync();

        var expenses = await expenseRepository
            .Query()
            .Where(e => e.Date >= from && e.Date <= to)
            .ToListAsync();

        // Invoice summaries (Money In / Sales)
        var invoices = await invoiceRepository
            .Query(i => i.Payments, i => i.Items)
            .Where(i => i.InvoiceDate >= from && i.InvoiceDate <= to)
            .ToListAsync();

        var invoicePayments = await paymentRepository
            .Query()
            .Where(p => p.InvoiceId != null && p.PaymentDate >= from && p.PaymentDate <= to)
            .ToListAsync();

        // Bill summaries (Money Out / Payments to Suppliers)
        var bills = await billRepository
            .Query(b => b.Payments)
            .Where(b => b.BillDate >= from && b.BillDate <= to)
            .ToListAsync();

        var billPayments = await paymentRepository
            .Query()
            .Where(p => p.BillId != null && p.PaymentDate >= from && p.PaymentDate <= to)
            .ToListAsync();

        // Calculate totals from actual business data
        var totalPurchase = purchases.Sum(p => p.UnitPrice * p.Quantity);
        var totalRepairCost = purchases.Sum(p => (p.RepairCost + p.OtherCosts) * p.Quantity);
        var totalSale = invoices.Sum(i => i.SubTotal);  // Sales from invoices
        var totalExpense = expenses.Sum(e => e.Amount);

        return new DashboardViewModel
        {
            TotalPurchase = totalPurchase,
            TotalRepairCost = totalRepairCost,
            TotalSale = totalSale,
            TotalExpense = totalExpense,
            TotalInvoices = invoices.Sum(i => i.TotalAmount),
            TotalInvoicePayments = invoicePayments.Sum(p => p.Amount),
            PendingInvoiceAmount = invoices.Sum(i => i.Balance),
            TotalBills = bills.Sum(b => b.TotalAmount),
            TotalBillPayments = billPayments.Sum(p => p.Amount),
            PendingBillAmount = bills.Sum(b => b.Balance)
        };
    }
}

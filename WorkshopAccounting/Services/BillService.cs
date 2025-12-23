using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class BillService(
    IGenericRepository<Bill> billRepository,
    IGenericRepository<BillItem> billItemRepository,
    IGenericRepository<Payment> paymentRepository,
    IGenericRepository<Invoice> invoiceRepository,
    IGenericRepository<InvoiceItem> invoiceItemRepository,
    IJournalService journalService,
    ApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    ILogger<BillService> logger) : IBillService
{
    public Task<List<Bill>> GetAllAsync() =>
        billRepository
            .Query(b => b.Items, b => b.Payments, b => b.Invoice)
            .OrderByDescending(b => b.BillDate)
            .ThenByDescending(b => b.Id)
            .ToListAsync();

    public Task<Bill?> GetByIdAsync(int id) =>
        billRepository.GetByIdAsync(id, b => b.Items, b => b.Payments, b => b.Invoice);

    public Task<Bill?> GetWithItemsAndPaymentsAsync(int id) =>
        billRepository.GetByIdAsync(id, b => b.Items, b => b.Payments, b => b.Invoice);

    public async Task<string> GenerateBillNumberAsync()
    {
        var year = dateTimeProvider.UtcNow.Year;
        var prefix = $"{Constants.DocumentPrefixes.Bill}-{year}-";
        
        var lastBill = await billRepository
            .Query()
            .Where(b => b.BillNumber.StartsWith(prefix))
            .OrderByDescending(b => b.Id)
            .Select(b => b.BillNumber)
            .FirstOrDefaultAsync();

        if (lastBill == null)
        {
            return $"{prefix}001";
        }

        var lastPart = lastBill.Substring(prefix.Length);
        if (!int.TryParse(lastPart, out var lastNumber))
        {
            logger.LogWarning("Invalid bill number format: {BillNumber}", lastBill);
            return $"{prefix}001";
        }

        return $"{prefix}{(lastNumber + 1):D3}";
    }

    public async Task<Invoice?> GetInvoiceForBillAsync(int invoiceId)
    {
        var invoice = await invoiceRepository
            .Query(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == invoiceId);
        return invoice;
    }

    /// <summary>
    /// Create bill FROM invoice (workflow: Invoice → Bill)
    /// Validates: Invoice must exist, Bill must not already exist
    /// </summary>
    public async Task<(bool Success, Bill? Bill, string? ErrorMessage)> CreateBillFromInvoiceAsync(
        int invoiceId, Bill bill, List<BillItem> items)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync<(bool Success, Bill? Bill, string? ErrorMessage)>(async () =>
        {
            using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                logger.LogInformation("Creating bill from invoice {InvoiceId}", invoiceId);
                
                // Validate invoice exists
                var invoice = await invoiceRepository.GetByIdAsync(invoiceId, i => i.Items, i => i.Bills);
                if (invoice == null)
                {
                    return (false, null, "Invoice not found.");
                }

                if (invoice.Status == InvoiceStatus.Cancelled)
                {
                    return (false, null, "Cannot create bill for cancelled invoice.");
                }

                // Check if bill already exists for this invoice
                if (invoice.Bills.Any())
                {
                    return (false, null, "Bill already exists for this invoice.");
                }

                // Validate items match invoice items (amount should match)
                var invoiceItems = invoice.Items.ToList();
                var invoiceTotal = invoiceItems.Sum(i => i.TotalPrice);
                var billTotal = items.Sum(i => i.TotalPrice);

                if (Math.Abs(billTotal - invoiceTotal) > 0.01m)
                {
                    return (false, null, $"Bill total ({billTotal}) must match invoice total ({invoiceTotal}).");
                }

                // Set invoice reference
                bill.InvoiceId = invoiceId;
                bill.Type = BillType.PaymentRequest;
                
                // Copy customer details from invoice
                bill.CustomerName = invoice.CustomerName;
                bill.CustomerAddress = invoice.CustomerAddress;
                bill.CustomerPhone = invoice.CustomerPhone;
                bill.CustomerEmail = invoice.CustomerEmail;

                // Copy totals from invoice
                bill.SubTotal = invoice.SubTotal;
                bill.Tax = invoice.Tax;
                bill.Discount = invoice.Discount;
                bill.TotalAmount = invoice.TotalAmount;
                bill.Status = BillStatus.Pending;

                // Clear any items that might have been bound to bill.Items to avoid duplicates
                bill.Items.Clear();

                billRepository.Add(bill);
                await billRepository.SaveChangesAsync();

                // Now bill.Id should be set by the database
                logger.LogInformation("Bill saved with ID: {BillId}", bill.Id);

                // Add items (copy from invoice items, batch operation)
                // Ensure BillId is set AFTER the bill has been saved
                var billItems = items.Select(item =>
                {
                    item.BillId = bill.Id;  // Set the foreign key to the saved bill
                    return item;
                }).ToList();
                
                billItemRepository.AddRange(billItems);
                await billItemRepository.SaveChangesAsync();
                
                // Note: Do NOT create journal entry for bills created from invoices
                // The sale was already recorded when the Invoice was created.
                
                await transaction.CommitAsync();
                logger.LogInformation("Successfully created bill {BillNumber} from invoice {InvoiceId}", bill.BillNumber, invoiceId);
                return (true, bill, null);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error creating bill from invoice {InvoiceId}", invoiceId);
                return (false, null, "Failed to create bill. Please try again.");
            }
        });
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateBillAsync(Bill bill, List<BillItem>? items = null)
    {
        // Accounting Law: Validate edit permission
        var existingBill = await billRepository.GetByIdAsync(bill.Id, b => b.Items, b => b.Payments);
        if (existingBill == null)
        {
            return (false, "Bill not found.");
        }

        if (!existingBill.CanEdit)
        {
            return (false, "Bill cannot be edited. It has payments or has been finalized.");
        }

        // Update bill properties (don't change BillNumber - it's a legal identifier)
        existingBill.BillDate = bill.BillDate;
        existingBill.CustomerName = bill.CustomerName;
        existingBill.CustomerAddress = bill.CustomerAddress;
        existingBill.CustomerPhone = bill.CustomerPhone;
        existingBill.CustomerEmail = bill.CustomerEmail;
        existingBill.Tax = bill.Tax;
        existingBill.Discount = bill.Discount;
        existingBill.DueDate = bill.DueDate;
        existingBill.PaymentTerms = bill.PaymentTerms;
        existingBill.Notes = bill.Notes;

        // Update items if provided
        if (items != null && items.Any())
        {
            // Remove old items
            foreach (var oldItem in existingBill.Items.ToList())
            {
                billItemRepository.Remove(oldItem);
            }

            // Add new items
            foreach (var item in items.Where(i => !string.IsNullOrWhiteSpace(i.ItemName)))
            {
                item.BillId = existingBill.Id;
                billItemRepository.Add(item);
            }

            // Recalculate totals
            existingBill.SubTotal = items.Sum(i => i.TotalPrice);
        }
        else
        {
            // Recalculate totals from existing items
            existingBill.SubTotal = existingBill.Items.Sum(i => i.TotalPrice);
        }

        existingBill.TotalAmount = existingBill.SubTotal + existingBill.Tax - existingBill.Discount;

        billRepository.Update(existingBill);
        await billRepository.SaveChangesAsync();
        return (true, null);
    }

    public async Task AddPaymentAsync(int billId, Payment payment)
    {
        var bill = await billRepository.GetByIdAsync(billId, b => b.Payments);
        if (bill == null)
        {
            throw new ArgumentException("Bill not found");
        }

        payment.BillId = billId;
        paymentRepository.Add(payment);
        await paymentRepository.SaveChangesAsync();

        // Create journal entry for payment made
        await journalService.CreatePaymentMadeEntryAsync(payment);

        // Update bill status
        var paidAmount = bill.Payments.Sum(p => p.Amount);
        if (paidAmount >= bill.TotalAmount)
        {
            bill.Status = BillStatus.Paid;
        }
        else if (paidAmount > 0)
        {
            bill.Status = BillStatus.PartiallyPaid;
        }

        await billRepository.SaveChangesAsync();
    }

    public Task<List<Bill>> GetPendingBillsAsync() =>
        billRepository
            .Query(b => b.Items, b => b.Payments)
            .Where(b => b.Status == BillStatus.Pending || b.Status == BillStatus.PartiallyPaid)
            .OrderBy(b => b.BillDate)
            .ToListAsync();

    public Task<List<Bill>> GetBillsByInvoiceAsync(int invoiceId) =>
        billRepository
            .Query(b => b.Items, b => b.Payments)
            .Where(b => b.InvoiceId == invoiceId)
            .OrderBy(b => b.BillDate)
            .ToListAsync();
}

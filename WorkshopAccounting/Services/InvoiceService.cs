using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class InvoiceService(
    IGenericRepository<Invoice> invoiceRepository,
    IGenericRepository<InvoiceItem> invoiceItemRepository,
    IGenericRepository<Payment> paymentRepository,
    IGenericRepository<Challan> challanRepository,
    IGenericRepository<ChallanItem> challanItemRepository,
    IJournalService journalService,
    ApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    ILogger<InvoiceService> logger) : IInvoiceService
{
    public Task<List<Invoice>> GetAllAsync() =>
        invoiceRepository
            .Query(i => i.Items, i => i.Payments, i => i.Challan, i => i.Bills)
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.Id)
            .ToListAsync();

    public Task<Invoice?> GetByIdAsync(int id) =>
        invoiceRepository.GetByIdAsync(id, i => i.Items, i => i.Payments, i => i.Challan);

    public Task<Invoice?> GetWithItemsAndPaymentsAsync(int id) =>
        invoiceRepository.GetByIdAsync(id, i => i.Items, i => i.Payments, i => i.Challan);

    public async Task<string> GenerateInvoiceNumberAsync()
    {
        var year = dateTimeProvider.UtcNow.Year;
        var prefix = $"{Constants.DocumentPrefixes.Invoice}-{year}-";
        
        var lastInvoice = await invoiceRepository
            .Query()
            .Where(i => i.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(i => i.Id)
            .Select(i => i.InvoiceNumber)
            .FirstOrDefaultAsync();

        if (lastInvoice == null)
        {
            return $"{prefix}001";
        }

        var lastPart = lastInvoice.Substring(prefix.Length);
        if (!int.TryParse(lastPart, out var lastNumber))
        {
            logger.LogWarning("Invalid invoice number format: {InvoiceNumber}", lastInvoice);
            return $"{prefix}001";
        }

        return $"{prefix}{(lastNumber + 1):D3}";
    }

    /// <summary>
    /// Create invoice FROM challan (workflow: Challan → Invoice)
    /// Challan is optional - invoice can be created from challan or standalone
    /// </summary>
    public async Task<(bool Success, Invoice? Invoice, string? ErrorMessage)> CreateInvoiceFromChallanAsync(
        int challanId, Invoice invoice, List<InvoiceItem> items)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync<(bool Success, Invoice? Invoice, string? ErrorMessage)>(async () =>
        {
            using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                logger.LogInformation("Creating invoice from challan {ChallanId}", challanId);
                
                // Validate challan exists
                var challan = await challanRepository.GetByIdAsync(challanId, c => c.Items, c => c.Invoices);
                if (challan == null)
                {
                    return (false, null, "Challan not found.");
                }

                if (challan.Items == null || !challan.Items.Any())
                {
                    return (false, null, "Challan must have items before creating invoice.");
                }

                // Validate unit prices
                if (items == null || !items.Any())
                {
                    return (false, null, "At least one item is required.");
                }

                var itemsWithoutUnitPrice = items.Where(i => i.UnitPrice <= 0).ToList();
                if (itemsWithoutUnitPrice.Any())
                {
                    var productNames = string.Join(", ", itemsWithoutUnitPrice.Select(i => i.ProductName));
                    return (false, null, $"Unit price must be greater than 0 for all items. Missing unit price for: {productNames}");
                }

                // Validate items match challan items (quantity should match or be less)
                var challanItems = challan.Items.ToList();
                foreach (var invoiceItem in items)
                {
                    var challanItem = challanItems.FirstOrDefault(ci => ci.ProductId == invoiceItem.ProductId);
                    if (challanItem == null)
                    {
                        return (false, null, $"Product {invoiceItem.ProductName} not found in challan.");
                    }

                    if (invoiceItem.Quantity > challanItem.Quantity)
                    {
                        return (false, null, $"Invoice quantity ({invoiceItem.Quantity}) cannot exceed challan quantity ({challanItem.Quantity}) for {invoiceItem.ProductName}.");
                    }
                }

                // Set challan reference
                invoice.ChallanId = challanId;
                
                // Copy customer details from challan
                invoice.CustomerName = challan.CustomerName;
                invoice.CustomerAddress = challan.CustomerAddress;
                invoice.CustomerPhone = challan.CustomerPhone;
                invoice.CustomerEmail = challan.CustomerEmail;

                // Clear any items that might have been bound to invoice.Items to avoid duplicates
                invoice.Items.Clear();

                // Calculate totals
                invoice.SubTotal = items.Sum(i => i.TotalPrice);
                invoice.TotalAmount = invoice.SubTotal + invoice.Tax - invoice.Discount;
                invoice.Status = InvoiceStatus.Pending;

                invoiceRepository.Add(invoice);
                await invoiceRepository.SaveChangesAsync();

                // Add items (batch operation)
                var validItems = items
                    .Where(i => i.Id == 0)
                    .Select(i => 
                    {
                        i.InvoiceId = invoice.Id;
                        return i;
                    })
                    .ToList();

                invoiceItemRepository.AddRange(validItems);
                await invoiceRepository.SaveChangesAsync();
                
                // Create journal entry for invoice
                var journalResult = await journalService.CreateInvoiceEntryAsync(invoice);
                if (!journalResult.Success)
                {
                    await transaction.RollbackAsync();
                    logger.LogError("Failed to create journal entry for invoice {InvoiceNumber}", invoice.InvoiceNumber);
                    return (false, null, journalResult.ErrorMessage);
                }
                
                await transaction.CommitAsync();
                logger.LogInformation("Successfully created invoice {InvoiceNumber}", invoice.InvoiceNumber);
                return (true, invoice, null);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error creating invoice from challan {ChallanId}", challanId);
                return (false, null, "Failed to create invoice. Please try again.");
            }
        });
    }

    /// <summary>
    /// Create invoice without challan
    /// </summary>
    public async Task<(bool Success, Invoice? Invoice, string? ErrorMessage)> CreateInvoiceAsync(
        Invoice invoice, List<InvoiceItem> items)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync<(bool Success, Invoice? Invoice, string? ErrorMessage)>(async () =>
        {
            using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                logger.LogInformation("Creating standalone invoice {InvoiceNumber}", invoice.InvoiceNumber);
                
                if (items == null || !items.Any())
                {
                    return (false, null, "At least one item is required.");
                }

                // Validate unit prices
                var itemsWithoutUnitPrice = items.Where(i => i.UnitPrice <= 0).ToList();
                if (itemsWithoutUnitPrice.Any())
                {
                    var productNames = string.Join(", ", itemsWithoutUnitPrice.Select(i => i.ProductName));
                    return (false, null, $"Unit price must be greater than 0 for all items. Missing unit price for: {productNames}");
                }

                // Clear any items that might have been bound to invoice.Items to avoid duplicates
                invoice.Items.Clear();

                // Calculate totals
                invoice.ChallanId = null; // No challan for standalone invoices
                invoice.SubTotal = items.Sum(i => i.TotalPrice);
                invoice.TotalAmount = invoice.SubTotal + invoice.Tax - invoice.Discount;
                invoice.Status = InvoiceStatus.Pending;

                invoiceRepository.Add(invoice);
                await invoiceRepository.SaveChangesAsync();

                var validItems = items
                    .Where(i => i.Id == 0)
                    .Select(i => 
                    {
                        i.InvoiceId = invoice.Id;
                        return i;
                    })
                    .ToList();

                invoiceItemRepository.AddRange(validItems);
                await invoiceRepository.SaveChangesAsync();
                
                // Create journal entry for invoice
                var journalResult = await journalService.CreateInvoiceEntryAsync(invoice);
                if (!journalResult.Success)
                {
                    await transaction.RollbackAsync();
                    logger.LogError("Failed to create journal entry for invoice {InvoiceNumber}", invoice.InvoiceNumber);
                    return (false, null, journalResult.ErrorMessage);
                }
                
                await transaction.CommitAsync();
                logger.LogInformation("Successfully created standalone invoice {InvoiceNumber}", invoice.InvoiceNumber);
                return (true, invoice, null);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Error creating invoice {InvoiceNumber}", invoice.InvoiceNumber);
                return (false, null, "Failed to create invoice. Please try again.");
            }
        });
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateInvoiceAsync(Invoice invoice, List<InvoiceItem>? items = null)
    {
        // Accounting Law: Validate edit permission
        var existingInvoice = await invoiceRepository.GetByIdAsync(invoice.Id, i => i.Items, i => i.Payments, i => i.Bills);
        if (existingInvoice == null)
        {
            return (false, "Invoice not found.");
        }

        if (!existingInvoice.CanEdit)
        {
            return (false, "Invoice cannot be edited. It has payments or bills have been created from it.");
        }

        // Update invoice properties (don't change InvoiceNumber - it's a legal identifier)
        existingInvoice.InvoiceDate = invoice.InvoiceDate;
        existingInvoice.CustomerName = invoice.CustomerName;
        existingInvoice.CustomerAddress = invoice.CustomerAddress;
        existingInvoice.CustomerPhone = invoice.CustomerPhone;
        existingInvoice.CustomerEmail = invoice.CustomerEmail;
        existingInvoice.Tax = invoice.Tax;
        existingInvoice.Discount = invoice.Discount;
        existingInvoice.Notes = invoice.Notes;

        // Update items if provided
        if (items != null && items.Any())
        {
            // Remove old items
            foreach (var oldItem in existingInvoice.Items.ToList())
            {
                invoiceItemRepository.Remove(oldItem);
            }

            // Add new items
            foreach (var item in items.Where(i => i.ProductId > 0 && !string.IsNullOrWhiteSpace(i.ProductName)))
            {
                item.InvoiceId = existingInvoice.Id;
                invoiceItemRepository.Add(item);
            }

            // Recalculate totals
            existingInvoice.SubTotal = items.Sum(i => i.TotalPrice);
        }
        else
        {
            // Recalculate totals from existing items
            existingInvoice.SubTotal = existingInvoice.Items.Sum(i => i.TotalPrice);
        }

        existingInvoice.TotalAmount = existingInvoice.SubTotal + existingInvoice.Tax - existingInvoice.Discount;

        invoiceRepository.Update(existingInvoice);
        await invoiceRepository.SaveChangesAsync();
        return (true, null);
    }

    public async Task AddPaymentAsync(int invoiceId, Payment payment)
    {
        var invoice = await invoiceRepository.GetByIdAsync(invoiceId, i => i.Payments);
        if (invoice == null)
        {
            throw new ArgumentException("Invoice not found");
        }

        payment.InvoiceId = invoiceId;
        paymentRepository.Add(payment);
        await paymentRepository.SaveChangesAsync();

        // Create journal entry for payment received
        await journalService.CreatePaymentReceivedEntryAsync(payment);

        // Update invoice status
        var paidAmount = invoice.Payments.Sum(p => p.Amount);
        if (paidAmount >= invoice.TotalAmount)
        {
            invoice.Status = InvoiceStatus.Paid;
        }
        else if (paidAmount > 0)
        {
            invoice.Status = InvoiceStatus.PartiallyPaid;
        }

        await invoiceRepository.SaveChangesAsync();
    }

    public Task<List<Invoice>> GetPendingInvoicesAsync() =>
        invoiceRepository
            .Query(i => i.Items, i => i.Payments)
            .Where(i => i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.PartiallyPaid)
            .OrderBy(i => i.InvoiceDate)
            .ToListAsync();

    public Task<List<Invoice>> GetInvoicesByChallanAsync(int challanId) =>
        invoiceRepository
            .Query(i => i.Items, i => i.Payments)
            .Where(i => i.ChallanId == challanId)
            .OrderBy(i => i.InvoiceDate)
            .ToListAsync();
}

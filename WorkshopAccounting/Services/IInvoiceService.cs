using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IInvoiceService
{
    Task<List<Invoice>> GetAllAsync();
    Task<Invoice?> GetByIdAsync(int id);
    Task<Invoice?> GetWithItemsAndPaymentsAsync(int id);
    Task<string> GenerateInvoiceNumberAsync();
    
    // Create invoice FROM challan (workflow validation)
    Task<(bool Success, Invoice? Invoice, string? ErrorMessage)> CreateInvoiceFromChallanAsync(int challanId, Invoice invoice, List<InvoiceItem> items);

    // Create invoice without challan
    Task<(bool Success, Invoice? Invoice, string? ErrorMessage)> CreateInvoiceAsync(Invoice invoice, List<InvoiceItem> items);
    
    Task<(bool Success, string? ErrorMessage)> UpdateInvoiceAsync(Invoice invoice, List<InvoiceItem>? items = null);
    Task AddPaymentAsync(int invoiceId, Payment payment);
    Task<List<Invoice>> GetPendingInvoicesAsync();
    Task<List<Invoice>> GetInvoicesByChallanAsync(int challanId);
}

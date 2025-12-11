using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IBillService
{
    Task<List<Bill>> GetAllAsync();
    Task<Bill?> GetByIdAsync(int id);
    Task<Bill?> GetWithItemsAndPaymentsAsync(int id);
    Task<string> GenerateBillNumberAsync();
    
    // Create bill FROM invoice (workflow validation)
    Task<(bool Success, Bill? Bill, string? ErrorMessage)> CreateBillFromInvoiceAsync(int invoiceId, Bill bill, List<BillItem> items);
    
    Task<Invoice?> GetInvoiceForBillAsync(int invoiceId);
    Task<(bool Success, string? ErrorMessage)> UpdateBillAsync(Bill bill, List<BillItem>? items = null);
    Task AddPaymentAsync(int billId, Payment payment);
    Task<List<Bill>> GetPendingBillsAsync();
    Task<List<Bill>> GetBillsByInvoiceAsync(int invoiceId);
}

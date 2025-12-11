using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IChallanService
{
    Task<List<Challan>> GetAllAsync();
    Task<Challan?> GetByIdAsync(int id);
    Task<Challan?> GetWithItemsAsync(int id);
    Task<Challan?> GetWithItemsAndInvoicesAsync(int id);
    Task<string> GenerateChallanNumberAsync();
    Task<Challan> CreateChallanAsync(Challan challan, List<ChallanItem> items);
    Task<(bool Success, string? ErrorMessage)> UpdateChallanAsync(Challan challan, List<ChallanItem>? items = null);
    Task UpdateChallanStatusAsync(int challanId, ChallanStatus status);
    
    // Mark challan as delivered with receiver signature (required before creating invoice)
    Task<(bool Success, string? ErrorMessage)> MarkAsDeliveredAsync(int challanId, string receiverName, string? receiverSignature);
    
    Task<List<Challan>> GetPendingChallansAsync();
    Task<List<Challan>> GetDeliveredChallansWithoutInvoiceAsync();
}

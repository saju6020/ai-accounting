using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IPurchaseService
{
    Task<IEnumerable<Purchase>> GetAllAsync();
    Task<IEnumerable<Purchase>> GetByProductIdAsync(int productId);
    Task<Purchase?> GetByIdAsync(int id);
    Task<string> GeneratePurchaseNumberAsync();
    Task<(bool Success, string? ErrorMessage)> CreatePurchaseAsync(Purchase purchase);
    Task<(bool Success, string? ErrorMessage)> UpdatePurchaseAsync(Purchase purchase);
}

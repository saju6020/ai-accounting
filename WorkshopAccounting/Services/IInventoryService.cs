using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

/// <summary>
/// Inventory Service - Manages stock tracking and inventory transactions
/// </summary>
public interface IInventoryService
{
    Task<List<InventoryTransaction>> GetAllAsync(DateTime? fromDate = null, DateTime? toDate = null, int? productId = null);
    Task<InventoryTransaction?> GetByIdAsync(int id);
    Task<List<InventoryTransaction>> GetByProductIdAsync(int productId);
    
    // Stock operations
    Task<(bool Success, string? ErrorMessage)> RecordStockInAsync(int productId, int quantity, string? referenceNumber = null, string? description = null, int? productTransactionId = null);
    Task<(bool Success, string? ErrorMessage)> RecordStockOutAsync(int productId, int quantity, string? referenceNumber = null, string? description = null, int? challanId = null, int? invoiceId = null);
    Task<(bool Success, string? ErrorMessage)> RecordStockAdjustmentAsync(int productId, int quantity, string? description = null);
    Task<(bool Success, string? ErrorMessage)> RecordStockReturnAsync(int productId, int quantity, string? referenceNumber = null, string? description = null);
    
    // Stock queries
    Task<int> GetCurrentStockAsync(int productId);
    Task<Dictionary<int, int>> GetCurrentStockForProductsAsync(List<int> productIds);
    Task<bool> HasEnoughStockAsync(int productId, int requiredQuantity);
}


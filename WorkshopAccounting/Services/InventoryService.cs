using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class InventoryService(
    IGenericRepository<InventoryTransaction> inventoryTransactionRepository,
    IGenericRepository<Product> productRepository,
    ApplicationDbContext dbContext) : IInventoryService
{
    public Task<List<InventoryTransaction>> GetAllAsync(DateTime? fromDate = null, DateTime? toDate = null, int? productId = null)
    {
        var query = dbContext.InventoryTransactions
            .Include(it => it.Product)
            .Include(it => it.Challan)
            .Include(it => it.ProductTransaction)
            .Include(it => it.Invoice)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            query = query.Where(it => it.TransactionDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(it => it.TransactionDate <= toDate.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(it => it.ProductId == productId.Value);
        }

        return query
            .OrderByDescending(it => it.TransactionDate)
            .ThenByDescending(it => it.Id)
            .ToListAsync();
    }

    public Task<InventoryTransaction?> GetByIdAsync(int id) =>
        dbContext.InventoryTransactions
            .Include(it => it.Product)
            .Include(it => it.Challan)
            .Include(it => it.ProductTransaction)
            .Include(it => it.Invoice)
            .FirstOrDefaultAsync(it => it.Id == id);

    public Task<List<InventoryTransaction>> GetByProductIdAsync(int productId) =>
        dbContext.InventoryTransactions
            .Include(it => it.Product)
            .Include(it => it.Challan)
            .Include(it => it.ProductTransaction)
            .Include(it => it.Invoice)
            .Where(it => it.ProductId == productId)
            .OrderByDescending(it => it.TransactionDate)
            .ThenByDescending(it => it.Id)
            .ToListAsync();

    public async Task<(bool Success, string? ErrorMessage)> RecordStockInAsync(
        int productId, int quantity, string? referenceNumber = null, string? description = null, int? productTransactionId = null)
    {
        var product = await productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            return (false, "Product not found.");
        }

        if (quantity <= 0)
        {
            return (false, "Quantity must be greater than zero.");
        }

        var transaction = new InventoryTransaction
        {
            ProductId = productId,
            Type = InventoryTransactionType.StockIn,
            TransactionDate = DateTime.Now,
            Quantity = quantity,
            ReferenceNumber = referenceNumber,
            Description = description ?? $"Stock In - {quantity} units",
            ProductTransactionId = productTransactionId
        };

        // Update product stock
        product.StockQuantity += quantity;
        productRepository.Update(product);

        inventoryTransactionRepository.Add(transaction);
        await inventoryTransactionRepository.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> RecordStockOutAsync(
        int productId, int quantity, string? referenceNumber = null, string? description = null, int? challanId = null, int? invoiceId = null)
    {
        var product = await productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            return (false, "Product not found.");
        }

        if (quantity <= 0)
        {
            return (false, "Quantity must be greater than zero.");
        }

        // Check if enough stock is available
        if (product.StockQuantity < quantity)
        {
            return (false, $"Insufficient stock. Available: {product.StockQuantity}, Required: {quantity}");
        }

        var transaction = new InventoryTransaction
        {
            ProductId = productId,
            Type = InventoryTransactionType.StockOut,
            TransactionDate = DateTime.Now,
            Quantity = quantity,
            ReferenceNumber = referenceNumber,
            Description = description ?? $"Stock Out - {quantity} units",
            ChallanId = challanId,
            InvoiceId = invoiceId
        };

        // Update product stock
        product.StockQuantity -= quantity;
        productRepository.Update(product);

        inventoryTransactionRepository.Add(transaction);
        await inventoryTransactionRepository.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> RecordStockAdjustmentAsync(
        int productId, int quantity, string? description = null)
    {
        var product = await productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            return (false, "Product not found.");
        }

        var transaction = new InventoryTransaction
        {
            ProductId = productId,
            Type = InventoryTransactionType.Adjustment,
            TransactionDate = DateTime.Now,
            Quantity = Math.Abs(quantity),
            Description = description ?? $"Stock Adjustment - {quantity} units",
            Notes = quantity > 0 ? "Increase" : "Decrease"
        };

        // Update product stock
        product.StockQuantity += quantity;
        if (product.StockQuantity < 0)
        {
            product.StockQuantity = 0;
        }
        productRepository.Update(product);

        inventoryTransactionRepository.Add(transaction);
        await inventoryTransactionRepository.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> RecordStockReturnAsync(
        int productId, int quantity, string? referenceNumber = null, string? description = null)
    {
        var product = await productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            return (false, "Product not found.");
        }

        if (quantity <= 0)
        {
            return (false, "Quantity must be greater than zero.");
        }

        var transaction = new InventoryTransaction
        {
            ProductId = productId,
            Type = InventoryTransactionType.Return,
            TransactionDate = DateTime.Now,
            Quantity = quantity,
            ReferenceNumber = referenceNumber,
            Description = description ?? $"Stock Return - {quantity} units"
        };

        // Update product stock (return increases stock)
        product.StockQuantity += quantity;
        productRepository.Update(product);

        inventoryTransactionRepository.Add(transaction);
        await inventoryTransactionRepository.SaveChangesAsync();

        return (true, null);
    }

    public async Task<int> GetCurrentStockAsync(int productId)
    {
        var product = await productRepository.GetByIdAsync(productId);
        return product?.StockQuantity ?? 0;
    }

    public async Task<Dictionary<int, int>> GetCurrentStockForProductsAsync(List<int> productIds)
    {
        var products = await dbContext.Products
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.StockQuantity })
            .ToListAsync();

        return products.ToDictionary(p => p.Id, p => p.StockQuantity);
    }

    public async Task<bool> HasEnoughStockAsync(int productId, int requiredQuantity)
    {
        var currentStock = await GetCurrentStockAsync(productId);
        return currentStock >= requiredQuantity;
    }
}


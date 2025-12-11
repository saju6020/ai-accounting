using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WorkshopAccounting.Data;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class PurchaseService : IPurchaseService
{
    private readonly IGenericRepository<Purchase> purchaseRepository;
    private readonly IGenericRepository<Product> productRepository;
    private readonly IInventoryService inventoryService;
    private readonly ILogger<PurchaseService> logger;
    private readonly IDateTimeProvider dateTimeProvider;

    public PurchaseService(
        IGenericRepository<Purchase> purchaseRepository,
        IGenericRepository<Product> productRepository,
        IInventoryService inventoryService,
        ILogger<PurchaseService> logger,
        IDateTimeProvider dateTimeProvider)
    {
        this.purchaseRepository = purchaseRepository;
        this.productRepository = productRepository;
        this.inventoryService = inventoryService;
        this.logger = logger;
        this.dateTimeProvider = dateTimeProvider;
    }

    public async Task<IEnumerable<Purchase>> GetAllAsync()
    {
        var all = await purchaseRepository.GetAllAsync();
        return all.OrderByDescending(p => p.PurchaseDate).ToList();
    }

    public async Task<IEnumerable<Purchase>> GetByProductIdAsync(int productId)
    {
        var all = await purchaseRepository.GetAllAsync();
        return all.Where(p => p.ProductId == productId)
                  .OrderByDescending(p => p.PurchaseDate)
                  .ToList();
    }

    public async Task<Purchase?> GetByIdAsync(int id)
    {
        return await purchaseRepository.GetByIdAsync(id);
    }

    public async Task<string> GeneratePurchaseNumberAsync()
    {
        var year = dateTimeProvider.UtcNow.Year;
        var prefix = $"{Constants.DocumentPrefixes.Purchase}{year}-";

        var all = await purchaseRepository.GetAllAsync();
        var lastPurchase = all.Where(p => p.PurchaseNumber.StartsWith(prefix))
                              .OrderByDescending(p => p.PurchaseNumber)
                              .FirstOrDefault();

        if (lastPurchase == null)
        {
            return $"{prefix}001";
        }

        var lastNumber = lastPurchase.PurchaseNumber.Replace(prefix, "");
        if (int.TryParse(lastNumber, out var number))
        {
            return $"{prefix}{(number + 1):D3}";
        }

        logger.LogWarning("Invalid purchase number format: {PurchaseNumber}", lastPurchase.PurchaseNumber);
        return $"{prefix}001";
    }

    public async Task<(bool Success, string? ErrorMessage)> CreatePurchaseAsync(Purchase purchase)
    {
        try
        {
            // Validate product exists
            var product = await productRepository.GetByIdAsync(purchase.ProductId);
            if (product == null)
            {
                return (false, "Product not found");
            }

            // Generate purchase number if not provided
            if (string.IsNullOrEmpty(purchase.PurchaseNumber))
            {
                purchase.PurchaseNumber = await GeneratePurchaseNumberAsync();
            }

            // Add purchase
            purchaseRepository.Add(purchase);
            await purchaseRepository.SaveChangesAsync();

            // Update product stock
            var (success, errorMessage) = await inventoryService.RecordStockInAsync(
                purchase.ProductId,
                purchase.Quantity,
                purchase.PurchaseNumber,
                $"Purchase from {purchase.Source ?? "supplier"}"
            );

            if (!success)
            {
                logger.LogError("Failed to update inventory for purchase {PurchaseNumber}: {Error}",
                    purchase.PurchaseNumber, errorMessage);
                return (false, $"Purchase created but inventory update failed: {errorMessage}");
            }

            // Update product last purchase info
            product.LastPurchasePrice = purchase.UnitPrice;
            product.LastPurchaseDate = purchase.PurchaseDate;
            productRepository.Update(product);
            await productRepository.SaveChangesAsync();

            logger.LogInformation("Created purchase {PurchaseNumber} for product {ProductName} - Qty: {Quantity}",
                purchase.PurchaseNumber, product.Name, purchase.Quantity);

            return (true, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating purchase");
            return (false, "An error occurred while creating the purchase");
        }
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdatePurchaseAsync(Purchase purchase)
    {
        try
        {
            var existing = await purchaseRepository.GetByIdAsync(purchase.Id);
            if (existing == null)
            {
                return (false, "Purchase not found");
            }

            // Note: Stock adjustments would need to be handled carefully
            // For simplicity, we'll just update the purchase record
            purchaseRepository.Update(purchase);
            await purchaseRepository.SaveChangesAsync();

            logger.LogInformation("Updated purchase {PurchaseNumber}", purchase.PurchaseNumber);
            return (true, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating purchase {Id}", purchase.Id);
            return (false, "An error occurred while updating the purchase");
        }
    }
}

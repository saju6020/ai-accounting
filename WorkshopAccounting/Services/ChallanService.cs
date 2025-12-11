using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class ChallanService(
    IGenericRepository<Challan> challanRepository,
    IGenericRepository<ChallanItem> challanItemRepository,
    IInventoryService inventoryService) : IChallanService
{
    public Task<List<Challan>> GetAllAsync() =>
        challanRepository
            .Query(c => c.Items, c => c.Invoices)
            .OrderByDescending(c => c.ChallanDate)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

    public Task<Challan?> GetByIdAsync(int id) =>
        challanRepository.GetByIdAsync(id, c => c.Items, c => c.Invoices);

    public Task<Challan?> GetWithItemsAsync(int id) =>
        challanRepository.GetByIdAsync(id, c => c.Items, c => c.Invoices);
    
    public Task<Challan?> GetWithItemsAndInvoicesAsync(int id) =>
        challanRepository.GetByIdAsync(id, c => c.Items, c => c.Invoices);

    public async Task<string> GenerateChallanNumberAsync()
    {
        var year = DateTime.Now.Year;
        var lastChallan = await challanRepository
            .Query()
            .Where(c => c.ChallanNumber.StartsWith($"CH-{year}-"))
            .OrderByDescending(c => c.ChallanNumber)
            .FirstOrDefaultAsync();

        if (lastChallan == null)
        {
            return $"CH-{year}-001";
        }

        var lastNumber = int.Parse(lastChallan.ChallanNumber.Split('-').Last());
        return $"CH-{year}-{(lastNumber + 1):D3}";
    }

    public async Task<Challan> CreateChallanAsync(Challan challan, List<ChallanItem> items)
    {
        if (items == null || !items.Any())
        {
            throw new ArgumentException("At least one item is required for challan.");
        }

        // Clear any items that might have been bound to challan.Items to avoid duplicates
        challan.Items.Clear();

        challanRepository.Add(challan);
        await challanRepository.SaveChangesAsync();

        // Add items and reduce stock (filter out any items that might already have an ID)
        foreach (var item in items.Where(i => i.Id == 0))
        {
            item.ChallanId = challan.Id;
            item.Id = 0; // Ensure ID is reset
            challanItemRepository.Add(item);

            // Record stock out for each item in challan
            var (success, errorMessage) = await inventoryService.RecordStockOutAsync(
                productId: item.ProductId,
                quantity: item.Quantity,
                referenceNumber: challan.ChallanNumber,
                description: $"Challan {challan.ChallanNumber} - {item.ProductName}",
                challanId: challan.Id
            );

            if (!success)
            {
                // Rollback challan creation if stock is insufficient
                challanRepository.Remove(challan);
                await challanRepository.SaveChangesAsync();
                throw new ArgumentException(errorMessage ?? "Failed to update inventory.");
            }
        }

        await challanRepository.SaveChangesAsync();
        return challan;
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateChallanAsync(Challan challan, List<ChallanItem>? items = null)
    {
        // Accounting Law: Validate edit permission
        var existingChallan = await challanRepository.GetByIdAsync(challan.Id, c => c.Items, c => c.Invoices);
        if (existingChallan == null)
        {
            return (false, "Challan not found.");
        }

        if (!existingChallan.CanEdit)
        {
            return (false, "Challan cannot be edited. It has been delivered or invoices have been created from it.");
        }

        // Update challan properties
        existingChallan.ChallanDate = challan.ChallanDate;
        existingChallan.CustomerName = challan.CustomerName;
        existingChallan.CustomerAddress = challan.CustomerAddress;
        existingChallan.CustomerPhone = challan.CustomerPhone;
        existingChallan.CustomerEmail = challan.CustomerEmail;
        existingChallan.DeliveryAddress = challan.DeliveryAddress;
        existingChallan.VehicleNumber = challan.VehicleNumber;
        existingChallan.DriverName = challan.DriverName;
        existingChallan.DriverPhone = challan.DriverPhone;
        existingChallan.DeliveryInstructions = challan.DeliveryInstructions;
        existingChallan.Notes = challan.Notes;
        existingChallan.EstimatedValue = challan.EstimatedValue;

        // Update items if provided
        if (items != null && items.Any())
        {
            // Remove old items
            foreach (var oldItem in existingChallan.Items.ToList())
            {
                challanItemRepository.Remove(oldItem);
            }

            // Add new items
            foreach (var item in items.Where(i => i.ProductId > 0 && !string.IsNullOrWhiteSpace(i.ProductName)))
            {
                item.ChallanId = existingChallan.Id;
                challanItemRepository.Add(item);
            }
        }

        challanRepository.Update(existingChallan);
        await challanRepository.SaveChangesAsync();
        return (true, null);
    }

    public async Task UpdateChallanStatusAsync(int challanId, ChallanStatus status)
    {
        var challan = await challanRepository.GetByIdAsync(challanId);
        if (challan == null)
        {
            throw new ArgumentException("Challan not found");
        }

        challan.Status = status;
        challanRepository.Update(challan);
        await challanRepository.SaveChangesAsync();
    }

    /// <summary>
    /// Mark challan as delivered with receiver signature (required before creating invoice)
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> MarkAsDeliveredAsync(
        int challanId, string receiverName, string? receiverSignature)
    {
        var challan = await challanRepository.GetByIdAsync(challanId);
        if (challan == null)
        {
            return (false, "Challan not found.");
        }

        if (string.IsNullOrWhiteSpace(receiverName))
        {
            return (false, "Receiver name is required.");
        }

        challan.Status = ChallanStatus.Delivered;
        challan.ReceiverName = receiverName;
        challan.ReceiverSignature = receiverSignature;
        challan.ReceivedDate = DateTime.Now;

        challanRepository.Update(challan);
        await challanRepository.SaveChangesAsync();

        return (true, null);
    }

    public Task<List<Challan>> GetPendingChallansAsync() =>
        challanRepository
            .Query(c => c.Items, c => c.Invoices)
            .Where(c => c.Status == ChallanStatus.Pending || c.Status == ChallanStatus.InTransit)
            .OrderBy(c => c.ChallanDate)
            .ToListAsync();

    public Task<List<Challan>> GetDeliveredChallansWithoutInvoiceAsync() =>
        challanRepository
            .Query(c => c.Items, c => c.Invoices)
            .Where(c => c.Status == ChallanStatus.Delivered && !c.Invoices.Any())
            .OrderBy(c => c.ChallanDate)
            .ToListAsync();
}

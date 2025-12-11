using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin,CompanyManager")]
public class InventoryController(IInventoryService inventoryService, IProductService productService) : Controller
{
    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? productId)
    {
        // Default to current month if no dates provided
        if (!fromDate.HasValue)
        {
            fromDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        }
        if (!toDate.HasValue)
        {
            toDate = DateTime.Now;
        }

        ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");

        var transactions = await inventoryService.GetAllAsync(fromDate, toDate, productId);
        var products = await productService.GetAllAsync();
        ViewBag.Products = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(products, "Id", "Name", productId);

        return View(transactions);
    }

    public async Task<IActionResult> Details(int id)
    {
        var transaction = await inventoryService.GetByIdAsync(id);
        if (transaction == null) return NotFound();

        return View(transaction);
    }

    public async Task<IActionResult> StockIn(int? productId)
    {
        await PopulateProducts(productId);
        return View(new InventoryTransaction
        {
            ProductId = productId ?? 0,
            TransactionDate = DateTime.Today,
            Type = InventoryTransactionType.StockIn,
            Quantity = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StockIn(InventoryTransaction transaction)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProducts(transaction.ProductId);
            return View(transaction);
        }

        var (success, errorMessage) = await inventoryService.RecordStockInAsync(
            transaction.ProductId,
            transaction.Quantity,
            transaction.ReferenceNumber,
            transaction.Description,
            transaction.ProductTransactionId
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to record stock in.");
            await PopulateProducts(transaction.ProductId);
            return View(transaction);
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> StockOut(int? productId)
    {
        await PopulateProducts(productId);
        return View(new InventoryTransaction
        {
            ProductId = productId ?? 0,
            TransactionDate = DateTime.Today,
            Type = InventoryTransactionType.StockOut,
            Quantity = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StockOut(InventoryTransaction transaction)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProducts(transaction.ProductId);
            return View(transaction);
        }

        var (success, errorMessage) = await inventoryService.RecordStockOutAsync(
            transaction.ProductId,
            transaction.Quantity,
            transaction.ReferenceNumber,
            transaction.Description,
            transaction.ChallanId,
            transaction.InvoiceId
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to record stock out.");
            await PopulateProducts(transaction.ProductId);
            return View(transaction);
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Adjustment(int? productId)
    {
        await PopulateProducts(productId);
        return View(new InventoryTransaction
        {
            ProductId = productId ?? 0,
            TransactionDate = DateTime.Today,
            Type = InventoryTransactionType.Adjustment,
            Quantity = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjustment(InventoryTransaction transaction)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProducts(transaction.ProductId);
            return View(transaction);
        }

        // For adjustment, quantity can be positive (increase) or negative (decrease)
        var adjustmentQuantity = transaction.Quantity;
        var (success, errorMessage) = await inventoryService.RecordStockAdjustmentAsync(
            transaction.ProductId,
            adjustmentQuantity,
            transaction.Description
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to record stock adjustment.");
            await PopulateProducts(transaction.ProductId);
            return View(transaction);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateProducts(int? selectedId = null)
    {
        var products = await productService.GetAllAsync();
        ViewBag.Products = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(products, "Id", "Name", selectedId);
    }
}


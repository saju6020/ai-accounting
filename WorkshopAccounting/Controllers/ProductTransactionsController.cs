using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;
using WorkshopAccounting.Services.Accounting;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin,CompanyManager")]
public class ProductTransactionsController(
    IAccountingService accountingService,
    IProductService productService) : Controller
{
    public async Task<IActionResult> Create(int? productId, ProductTransactionType type = ProductTransactionType.Buy)
    {
        await PopulateProductsDropDown(productId);
        ViewBag.TransactionType = type;

        return View(new ProductTransaction
        {
            ProductId = productId ?? 0,
            Date = DateTime.Today,
            Type = type,
            Quantity = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductTransaction transaction)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProductsDropDown(transaction.ProductId);
            ViewBag.TransactionType = transaction.Type;
            return View(transaction);
        }

        var result = await accountingService.RecordProductTransactionAsync(transaction);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Unable to record transaction.");
            await PopulateProductsDropDown(transaction.ProductId);
            ViewBag.TransactionType = transaction.Type;
            return View(transaction);
        }

        return RedirectToAction("Details", "Products", new { id = transaction.ProductId });
    }

    private async Task PopulateProductsDropDown(int? selectedId = null)
    {
        var products = await productService.GetAllAsync();
        var selectItems = products
            .Select(p => new
            {
                p.Id,
                Display = $"{p.Name} ({p.Category?.Name ?? "Unknown"}) - Stock: {p.StockQuantity}"
            })
            .ToList();

        ViewBag.ProductId = new SelectList(selectItems, "Id", "Display", selectedId);
    }
}


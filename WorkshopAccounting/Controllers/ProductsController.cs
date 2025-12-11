using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.CompanyManager}")]
public class ProductsController(
    IProductService productService) : Controller
{
    public async Task<IActionResult> Index(int? categoryId = null)
    {
        var products = categoryId.HasValue
            ? await productService.GetByCategoryAsync(categoryId.Value)
            : await productService.GetAllAsync();

        var categories = await productService.GetCategoriesAsync();
        ViewBag.Categories = new SelectList(categories, "Id", "Name", categoryId);
        ViewBag.SelectedCategoryId = categoryId;

        return View(products);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateCategories();
        return View(new Product());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product product)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategories();
            return View(product);
        }

        await productService.AddAsync(product);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await productService.GetByIdAsync(id);
        if (product == null) return NotFound();

        await PopulateCategories();
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product product)
    {
        if (id != product.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateCategories();
            return View(product);
        }

        await productService.UpdateAsync(product);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await productService.GetWithTransactionsAsync(id);
        if (product == null) return NotFound();

        var orderedTransactions = product.Transactions
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();

        ViewBag.Transactions = orderedTransactions;

        var buyTransactions = orderedTransactions.Where(t => t.Type == ProductTransactionType.Buy).ToList();
        var sellTransactions = orderedTransactions.Where(t => t.Type == ProductTransactionType.Sell).ToList();

        ViewBag.TotalPurchased = buyTransactions.Sum(t => t.TotalAmount);
        ViewBag.TotalSold = sellTransactions.Sum(t => t.TotalAmount);
        ViewBag.TotalRepairCost = buyTransactions.Sum(t => (t.RepairPrice + t.OtherCost) * t.Quantity);

        return View(product);
    }

    private async Task PopulateCategories()
    {
        var categories = await productService.GetCategoriesAsync();
        ViewBag.ProductCategoryId = new SelectList(categories, "Id", "Name");
    }
}


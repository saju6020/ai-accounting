using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.CompanyManager}")]
public class PurchasesController : Controller
{
    private readonly IPurchaseService purchaseService;
    private readonly IProductService productService;
    private readonly ILogger<PurchasesController> logger;

    public PurchasesController(
        IPurchaseService purchaseService,
        IProductService productService,
        ILogger<PurchasesController> logger)
    {
        this.purchaseService = purchaseService;
        this.productService = productService;
        this.logger = logger;
    }

    // GET: Purchases
    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? productId, int page = 1)
    {
        // Default date range: last 30 days
        if (!fromDate.HasValue)
        {
            fromDate = DateTime.Today.AddDays(-30);
        }
        if (!toDate.HasValue)
        {
            toDate = DateTime.Today;
        }

        // Get all purchases
        var purchases = await purchaseService.GetAllAsync();

        // Apply filters
        var filtered = purchases.Where(p => p.PurchaseDate >= fromDate && p.PurchaseDate <= toDate);
        
        if (productId.HasValue && productId.Value > 0)
        {
            filtered = filtered.Where(p => p.ProductId == productId.Value);
        }

        // Pagination setup
        const int pageSize = 20;
        var totalItems = filtered.Count();
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        
        var paginatedPurchases = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        // ViewBag data for filters and pagination
        ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");
        ViewBag.SelectedProductId = productId;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Products = await productService.GetAllAsync();

        return View(paginatedPurchases);
    }

    // GET: Purchases/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var purchase = await purchaseService.GetByIdAsync(id);
        if (purchase == null)
        {
            return NotFound();
        }
        return View(purchase);
    }

    // GET: Purchases/Create
    public async Task<IActionResult> Create(int? productId)
    {
        await PopulateProducts(productId);
        
        var purchase = new Purchase
        {
            PurchaseDate = DateTime.Today,
            PurchaseNumber = await purchaseService.GeneratePurchaseNumberAsync()
        };

        if (productId.HasValue)
        {
            purchase.ProductId = productId.Value;
        }

        return View(purchase);
    }

    // POST: Purchases/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Purchase purchase)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProducts(purchase.ProductId);
            return View(purchase);
        }

        var (success, errorMessage) = await purchaseService.CreatePurchaseAsync(purchase);
        
        if (success)
        {
            TempData["SuccessMessage"] = $"Purchase {purchase.PurchaseNumber} created successfully!";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", errorMessage ?? "Failed to create purchase");
        await PopulateProducts(purchase.ProductId);
        return View(purchase);
    }

    // GET: Purchases/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var purchase = await purchaseService.GetByIdAsync(id);
        if (purchase == null)
        {
            return NotFound();
        }

        await PopulateProducts(purchase.ProductId);
        return View(purchase);
    }

    // POST: Purchases/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Purchase purchase)
    {
        if (id != purchase.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateProducts(purchase.ProductId);
            return View(purchase);
        }

        var (success, errorMessage) = await purchaseService.UpdatePurchaseAsync(purchase);
        
        if (success)
        {
            TempData["SuccessMessage"] = "Purchase updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", errorMessage ?? "Failed to update purchase");
        await PopulateProducts(purchase.ProductId);
        return View(purchase);
    }

    private async Task PopulateProducts(int? selectedProductId = null)
    {
        var products = await productService.GetAllAsync();
        ViewBag.ProductId = new SelectList(products, "Id", "Name", selectedProductId);
    }
}

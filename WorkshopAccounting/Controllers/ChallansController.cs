using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.CompanyManager}")]
public class ChallansController(
    IChallanService challanService,
    IProductService productService,
    IInvoiceService invoiceService,
    IBillService billService,
    IPdfService pdfService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var challans = await challanService.GetAllAsync();
        return View(challans);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateProducts();

        var challan = new Challan
        {
            ChallanDate = DateTime.Today,
            ChallanNumber = await challanService.GenerateChallanNumberAsync()
        };

        return View(challan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Challan challan, List<ChallanItem> items)
    {
        // Clear challan.Items to prevent duplicates from model binding
        challan.Items.Clear();

        // Populate ProductName for each item
        var productIds = items?.Where(i => i.ProductId > 0).Select(i => i.ProductId).Distinct().ToList() ?? new List<int>();
        var products = await productService.GetAllAsync();
        var productDict = products.Where(p => productIds.Contains(p.Id)).ToDictionary(p => p.Id, p => p.Name);

        if (items != null)
        {
            foreach (var item in items)
            {
                if (item.ProductId > 0 && productDict.TryGetValue(item.ProductId, out var name))
                {
                    item.ProductName = name;
                }
            }
        }

        // Filter out items with invalid ProductId or missing name
        items = items?.Where(i => i.ProductId > 0 && !string.IsNullOrWhiteSpace(i.ProductName)).ToList() ?? new List<ChallanItem>();

        // Clear model state errors related to ProductName that was populated manually
        foreach (var key in ModelState.Keys.Where(k => k.Contains("items") && k.EndsWith(".ProductName")).ToList())
        {
            ModelState.Remove(key);
        }

        if (!items.Any())
        {
            ModelState.AddModelError(string.Empty, "At least one valid item is required.");
        }

        // Re-validate model after setting item names
        ModelState.Clear();
        TryValidateModel(challan);
        TryValidateModel(items);

        if (!ModelState.IsValid)
        {
            await PopulateProducts();
            return View(challan);
        }

        try
        {
            await challanService.CreateChallanAsync(challan, items);
            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateProducts();
            return View(challan);
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var challan = await challanService.GetWithItemsAndInvoicesAsync(id);
        if (challan == null) return NotFound();

        return View(challan);
    }

    public async Task<IActionResult> PrintPdf(int id)
    {
        var challan = await challanService.GetWithItemsAndInvoicesAsync(id);
        if (challan == null) return NotFound();

        var pdfBytes = await pdfService.GenerateChallanPdfAsync(challan);
        return File(pdfBytes, "application/pdf", $"Challan-{challan.ChallanNumber}.pdf");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var challan = await challanService.GetWithItemsAsync(id);
        if (challan == null) return NotFound();

        if (!challan.CanEdit)
        {
            TempData["Error"] = "Challan cannot be edited. It has been delivered or invoices have been created from it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await PopulateProducts();
        return View(challan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Challan challan, List<ChallanItem> items)
    {
        if (id != challan.Id) return BadRequest();

        var existingChallan = await challanService.GetWithItemsAsync(id);
        if (existingChallan == null) return NotFound();

        if (!existingChallan.CanEdit)
        {
            TempData["Error"] = "Challan cannot be edited. It has been delivered or invoices have been created from it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Populate ProductName for items
        if (items != null && items.Any())
        {
            var productIds = items.Where(i => i.ProductId > 0).Select(i => i.ProductId).Distinct().ToList();
            var products = await productService.GetAllAsync();
            var productDict = products.Where(p => productIds.Contains(p.Id)).ToDictionary(p => p.Id, p => p.Name);

            foreach (var item in items)
            {
                if (item.ProductId > 0 && productDict.ContainsKey(item.ProductId))
                {
                    item.ProductName = productDict[item.ProductId];
                }
            }

            items = items.Where(i => i.ProductId > 0 && !string.IsNullOrEmpty(i.ProductName)).ToList();
        }

        if (!ModelState.IsValid)
        {
            await PopulateProducts();
            challan.Items = existingChallan.Items.ToList();
            return View(challan);
        }

        if (items == null || !items.Any())
        {
            ModelState.AddModelError(string.Empty, "At least one item is required.");
            await PopulateProducts();
            challan.Items = existingChallan.Items.ToList();
            return View(challan);
        }

        var (success, errorMessage) = await challanService.UpdateChallanAsync(challan, items);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to update challan.");
            await PopulateProducts();
            challan.Items = existingChallan.Items.ToList();
            return View(challan);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ChallanStatus status)
    {
        try
        {
            await challanService.UpdateChallanStatusAsync(id, status);
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    public async Task<IActionResult> ByInvoice(int invoiceId)
    {
        // Get invoice and find its challan (Invoice has ChallanId)
        var invoice = await invoiceService.GetByIdAsync(invoiceId);
        if (invoice == null) return NotFound();
        
        var challans = new List<Challan>();
        if (invoice.Challan != null)
        {
            challans.Add(invoice.Challan);
        }
        
        ViewBag.InvoiceId = invoiceId;
        return View(challans);
    }

    public async Task<IActionResult> ByBill(int billId)
    {
        // Note: Challans don't reference Bills directly (workflow: Challan → Invoice → Bill)
        // This method is kept for backward compatibility but returns empty list
        ViewBag.BillId = billId;
        return View(new List<Challan>());
    }

    private async Task PopulateProducts()
    {
        var products = await productService.GetAllAsync();
        ViewBag.Products = new SelectList(products, "Id", "Name");
    }
}


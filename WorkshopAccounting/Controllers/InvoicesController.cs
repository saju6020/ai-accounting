using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.CompanyManager}")]
public class InvoicesController(
    IInvoiceService invoiceService,
    IProductService productService,
    IChallanService challanService,
    IPdfService pdfService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var invoices = await invoiceService.GetAllAsync();
        return View(invoices);
    }

    public async Task<IActionResult> Create(int? challanId)
    {
        var products = await productService.GetAllAsync();
        ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();

        // If creating from challan, preload
        if (challanId.HasValue && challanId.Value > 0)
        {
            var challan = await challanService.GetWithItemsAsync(challanId.Value);
            if (challan == null)
            {
                TempData["Error"] = "Challan not found.";
                return RedirectToAction(nameof(Index));
            }

            if (challan.Items == null || !challan.Items.Any())
            {
                TempData["Error"] = "Challan must have items before creating invoice.";
                return RedirectToAction(nameof(Index));
            }

            var invoice = new Invoice
            {
                ChallanId = challan.Id,
                CustomerName = challan.CustomerName,
                CustomerAddress = challan.CustomerAddress,
                CustomerPhone = challan.CustomerPhone,
                CustomerEmail = challan.CustomerEmail,
                InvoiceDate = DateTime.Today,
                InvoiceNumber = await invoiceService.GenerateInvoiceNumberAsync(),
                Items = challan.Items.Select(i => new InvoiceItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = 0,
                    TotalPrice = 0
                }).ToList()
            };

            return View(invoice);
        }

        // Manual invoice (no challan)
        var manualInvoice = new Invoice
        {
            ChallanId = 0,
            InvoiceDate = DateTime.Today,
            InvoiceNumber = await invoiceService.GenerateInvoiceNumberAsync(),
            Items = new List<InvoiceItem>()
        };

        return View(manualInvoice);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Invoice invoice, List<InvoiceItem> items, int challanId)
    {
        // Clear invoice.Items to prevent duplicates from model binding
        invoice.Items.Clear();

        // Normalize challan relation
        invoice.ChallanId = challanId;

        // Populate product names from ids (for manual flow)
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

        // Filter invalid items
        items = items?.Where(i => i.ProductId > 0 && !string.IsNullOrWhiteSpace(i.ProductName) && i.Quantity > 0).ToList() ?? new List<InvoiceItem>();

        // Clear model-state errors for ProductName we populate
        foreach (var key in ModelState.Keys.Where(k => k.Contains("items") && k.EndsWith(".ProductName")).ToList())
        {
            ModelState.Remove(key);
        }

        if (!items.Any())
        {
            ModelState.AddModelError(string.Empty, "At least one item is required.");
        }

        // Validate unit prices
        var itemsWithoutUnitPrice = items.Where(i => i.UnitPrice <= 0).ToList();
        if (itemsWithoutUnitPrice.Any())
        {
            var productNames = string.Join(", ", itemsWithoutUnitPrice.Select(i => i.ProductName));
            ModelState.AddModelError(string.Empty, $"Unit price must be greater than 0 for all items. Missing unit price for: {productNames}");
        }

        // Re-validate after fixing items
        ModelState.Clear();
        TryValidateModel(invoice);
        TryValidateModel(items);

        if (!ModelState.IsValid)
        {
            ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();
            invoice.Items = items;
            return View(invoice);
        }

        bool fromChallan = challanId > 0;
        if (fromChallan)
        {
            var (success, createdInvoice, errorMessage) = await invoiceService.CreateInvoiceFromChallanAsync(challanId, invoice, items);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to create invoice.");
                ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();
                invoice.Items = items;
                return View(invoice);
            }
        }
        else
        {
            var (success, createdInvoice, errorMessage) = await invoiceService.CreateInvoiceAsync(invoice, items);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to create invoice.");
                ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();
                invoice.Items = items;
                return View(invoice);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var invoice = await invoiceService.GetWithItemsAndPaymentsAsync(id);
        if (invoice == null) return NotFound();

        return View(invoice);
    }

    public async Task<IActionResult> PrintPdf(int id)
    {
        var invoice = await invoiceService.GetWithItemsAndPaymentsAsync(id);
        if (invoice == null) return NotFound();

        var pdfBytes = await pdfService.GenerateInvoicePdfAsync(invoice);
        return File(pdfBytes, "application/pdf", $"Invoice-{invoice.InvoiceNumber}.pdf");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var invoice = await invoiceService.GetWithItemsAndPaymentsAsync(id);
        if (invoice == null) return NotFound();

        if (!invoice.CanEdit)
        {
            TempData["Error"] = "Invoice cannot be edited. It has payments or bills have been created from it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var products = await productService.GetAllAsync();
        ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();
        return View(invoice);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Invoice invoice, List<InvoiceItem> items)
    {
        if (id != invoice.Id) return BadRequest();

        var existingInvoice = await invoiceService.GetWithItemsAndPaymentsAsync(id);
        if (existingInvoice == null) return NotFound();

        if (!existingInvoice.CanEdit)
        {
            TempData["Error"] = "Invoice cannot be edited. It has payments or bills have been created from it.";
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

        // Validate unit prices
        if (items != null && items.Any())
        {
            var itemsWithoutUnitPrice = items.Where(i => i.UnitPrice <= 0).ToList();
            if (itemsWithoutUnitPrice.Any())
            {
                var productNames = string.Join(", ", itemsWithoutUnitPrice.Select(i => i.ProductName));
                ModelState.AddModelError(string.Empty, $"Unit price must be greater than 0 for all items. Missing unit price for: {productNames}");
            }
        }

        if (!ModelState.IsValid || items == null || !items.Any())
        {
            if (items == null || !items.Any())
            {
                ModelState.AddModelError(string.Empty, "At least one item is required.");
            }
            var products = await productService.GetAllAsync();
            ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();
            invoice.Items = existingInvoice.Items.ToList();
            return View(invoice);
        }

        var (success, errorMessage) = await invoiceService.UpdateInvoiceAsync(invoice, items);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to update invoice.");
            var products = await productService.GetAllAsync();
            ViewBag.Products = products.Select(p => new { p.Id, p.Name }).ToList();
            invoice.Items = existingInvoice.Items.ToList();
            return View(invoice);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> AddPayment(int id)
    {
        var invoice = await invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();

        ViewBag.Invoice = invoice;
        return View(new Payment { PaymentDate = DateTime.Today, InvoiceId = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPayment(Payment payment)
    {
        if (!ModelState.IsValid)
        {
            var invoice = await invoiceService.GetByIdAsync(payment.InvoiceId ?? 0);
            ViewBag.Invoice = invoice;
            return View(payment);
        }

        if (payment.InvoiceId.HasValue)
        {
            await invoiceService.AddPaymentAsync(payment.InvoiceId.Value, payment);
        }

        return RedirectToAction("Details", new { id = payment.InvoiceId });
    }

}


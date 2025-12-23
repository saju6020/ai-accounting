using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;
using WorkshopAccounting.Services.Accounting;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.CompanyManager}")]
public class BillsController(
    IBillService billService,
    IProductService productService,
    IAccountingService accountingService,
    IPdfService pdfService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var bills = await billService.GetAllAsync();
        return View(bills);
    }

    public async Task<IActionResult> Create(int? invoiceId)
    {
        if (!invoiceId.HasValue || invoiceId.Value <= 0)
        {
            TempData["Error"] = "Invoice ID is required. Bills must be created from an Invoice.";
            return RedirectToAction("Index", "Invoices");
        }

        // Get invoice to populate bill items
        var invoice = await billService.GetInvoiceForBillAsync(invoiceId.Value);
        if (invoice == null)
        {
            TempData["Error"] = "Invoice not found.";
            return RedirectToAction("Index", "Invoices");
        }

        await PopulateProducts();
        await PopulateExpenseCategories();
        
        var bill = new Bill
        {
            InvoiceId = invoice.Id,
            CustomerName = invoice.CustomerName,
            CustomerAddress = invoice.CustomerAddress,
            CustomerPhone = invoice.CustomerPhone,
            CustomerEmail = invoice.CustomerEmail,
            BillDate = DateTime.Today,
            BillNumber = await billService.GenerateBillNumberAsync(),
            Items = invoice.Items.Select(i => new BillItem
            {
                ProductId = i.ProductId,
                ItemName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TotalPrice = i.TotalPrice,
                Description = i.Description
            }).ToList()
        };
        
        return View(bill);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Bill bill, List<BillItem> items, int invoiceId)
    {
        // Set the InvoiceId on the bill model (important for validation)
        bill.InvoiceId = invoiceId;
        
        // Clear bill.Items to prevent duplicates from model binding
        bill.Items.Clear();

        if (!ModelState.IsValid)
        {
            await PopulateProducts();
            await PopulateExpenseCategories();
            return View(bill);
        }

        if (items == null || !items.Any())
        {
            ModelState.AddModelError(string.Empty, "At least one item is required.");
            await PopulateProducts();
            await PopulateExpenseCategories();
            return View(bill);
        }

        if (invoiceId <= 0)
        {
            ModelState.AddModelError(string.Empty, "Invoice ID is required. Bills must be created from an Invoice.");
            await PopulateProducts();
            await PopulateExpenseCategories();
            return View(bill);
        }

        var (success, createdBill, errorMessage) = await billService.CreateBillFromInvoiceAsync(invoiceId, bill, items);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to create bill.");
            await PopulateProducts();
            await PopulateExpenseCategories();
            return View(bill);
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var bill = await billService.GetWithItemsAndPaymentsAsync(id);
        if (bill == null) return NotFound();

        return View(bill);
    }

    public async Task<IActionResult> PrintPdf(int id)
    {
        var bill = await billService.GetWithItemsAndPaymentsAsync(id);
        if (bill == null) return NotFound();

        var pdfBytes = await pdfService.GenerateBillPdfAsync(bill);
        return File(pdfBytes, "application/pdf", $"Bill-{bill.BillNumber}.pdf");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var bill = await billService.GetWithItemsAndPaymentsAsync(id);
        if (bill == null) return NotFound();

        if (!bill.CanEdit)
        {
            TempData["Error"] = "Bill cannot be edited. It has payments or has been finalized.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await PopulateProducts();
        await PopulateExpenseCategories();
        return View(bill);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Bill bill, List<BillItem> items)
    {
        if (id != bill.Id) return BadRequest();

        var existingBill = await billService.GetWithItemsAndPaymentsAsync(id);
        if (existingBill == null) return NotFound();

        if (!existingBill.CanEdit)
        {
            TempData["Error"] = "Bill cannot be edited. It has payments or has been finalized.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!ModelState.IsValid)
        {
            await PopulateProducts();
            await PopulateExpenseCategories();
            bill.Items = existingBill.Items.ToList();
            return View(bill);
        }

        if (items == null || !items.Any())
        {
            ModelState.AddModelError(string.Empty, "At least one item is required.");
            await PopulateProducts();
            await PopulateExpenseCategories();
            bill.Items = existingBill.Items.ToList();
            return View(bill);
        }

        var (success, errorMessage) = await billService.UpdateBillAsync(bill, items);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Failed to update bill.");
            await PopulateProducts();
            await PopulateExpenseCategories();
            bill.Items = existingBill.Items.ToList();
            return View(bill);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> AddPayment(int id)
    {
        var bill = await billService.GetByIdAsync(id);
        if (bill == null) return NotFound();

        ViewBag.Bill = bill;
        return View(new Payment { PaymentDate = DateTime.Today, BillId = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPayment(Payment payment)
    {
        if (!ModelState.IsValid)
        {
            var bill = await billService.GetByIdAsync(payment.BillId ?? 0);
            ViewBag.Bill = bill;
            return View(payment);
        }

        if (payment.BillId.HasValue)
        {
            await billService.AddPaymentAsync(payment.BillId.Value, payment);
        }

        return RedirectToAction("Details", new { id = payment.BillId });
    }

    private async Task PopulateProducts()
    {
        var products = await productService.GetAllAsync();
        ViewBag.Products = new SelectList(products, "Id", "Name");
    }

    private async Task PopulateExpenseCategories()
    {
        var categories = await accountingService.GetExpenseCategoriesAsync();
        ViewBag.ExpenseCategories = new SelectList(categories, "Id", "Name");
    }
}


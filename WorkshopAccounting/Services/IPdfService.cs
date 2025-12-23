using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public interface IPdfService
{
    Task<byte[]> GenerateChallanPdfAsync(Challan challan);
    Task<byte[]> GenerateInvoicePdfAsync(Invoice invoice);
    Task<byte[]> GenerateBillPdfAsync(Bill bill);
}


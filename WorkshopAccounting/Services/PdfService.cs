using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using WorkshopAccounting.Models;

namespace WorkshopAccounting.Services;

public class PdfService : IPdfService
{
    public PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task<byte[]> GenerateChallanPdfAsync(Challan challan)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0.5f, Unit.Inch); // 0.5 inches all around

                page.Content()
                    .PaddingTop(1.5f, Unit.Inch) // 1.5 inches top padding for pad printing
                    .Column(column =>
                    {
                        // Header
                        column.Item().PaddingBottom(20).Column(header =>
                        {
                            header.Item().AlignCenter().Text("DELIVERY CHALLAN").FontSize(24).Bold();
                            header.Item().AlignCenter().Text($"Challan No: {challan.ChallanNumber}").FontSize(14).Bold();
                            header.Item().AlignCenter().Text($"Date: {challan.ChallanDate:dd MMM yyyy}").FontSize(12);
                        });

                        // Customer Information
                        column.Item().PaddingTop(20).Column(customer =>
                        {
                            customer.Item().Text("TO:").FontSize(14).Bold();
                            customer.Item().PaddingTop(5).Text(challan.CustomerName).FontSize(12);
                            if (!string.IsNullOrEmpty(challan.CustomerAddress))
                            {
                                customer.Item().Text(challan.CustomerAddress).FontSize(11);
                            }
                            if (!string.IsNullOrEmpty(challan.CustomerPhone))
                            {
                                customer.Item().Text($"Phone: {challan.CustomerPhone}").FontSize(11);
                            }
                            if (!string.IsNullOrEmpty(challan.CustomerEmail))
                            {
                                customer.Item().Text($"Email: {challan.CustomerEmail}").FontSize(11);
                            }
                        });

                        // Delivery Information
                        if (!string.IsNullOrEmpty(challan.DeliveryAddress) || !string.IsNullOrEmpty(challan.VehicleNumber))
                        {
                            column.Item().PaddingTop(15).Column(delivery =>
                            {
                                delivery.Item().Text("DELIVERY DETAILS:").FontSize(12).Bold();
                                if (!string.IsNullOrEmpty(challan.DeliveryAddress))
                                {
                                    delivery.Item().PaddingTop(3).Text($"Address: {challan.DeliveryAddress}").FontSize(11);
                                }
                                if (!string.IsNullOrEmpty(challan.VehicleNumber))
                                {
                                    delivery.Item().Text($"Vehicle: {challan.VehicleNumber}").FontSize(11);
                                }
                                if (!string.IsNullOrEmpty(challan.DriverName))
                                {
                                    delivery.Item().Text($"Driver: {challan.DriverName}").FontSize(11);
                                }
                                if (!string.IsNullOrEmpty(challan.DriverPhone))
                                {
                                    delivery.Item().Text($"Driver Phone: {challan.DriverPhone}").FontSize(11);
                                }
                            });
                        }

                        // Items Table
                        column.Item().PaddingTop(20).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            // Header
                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("Product").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Quantity").Bold();
                                header.Cell().Element(CellStyle).Text("Description").Bold();
                                header.Cell().Element(CellStyle).Text("Serial No").Bold();
                            });

                            // Items
                            foreach (var item in challan.Items ?? new List<ChallanItem>())
                            {
                                table.Cell().Element(CellStyle).Text(item.ProductName ?? "");
                                table.Cell().Element(CellStyle).AlignRight().Text(item.Quantity.ToString());
                                table.Cell().Element(CellStyle).Text(item.Description ?? "");
                                table.Cell().Element(CellStyle).Text(item.SerialNumber ?? "");
                            }
                        });

                        // Notes
                        if (!string.IsNullOrEmpty(challan.Notes))
                        {
                            column.Item().PaddingTop(20).Column(notes =>
                            {
                                notes.Item().Text("NOTES:").FontSize(12).Bold();
                                notes.Item().PaddingTop(3).Text(challan.Notes).FontSize(11);
                            });
                        }

                        // Footer
                        column.Item().PaddingTop(30).AlignCenter().Text($"Status: {challan.Status}").FontSize(11);
                        if (challan.EstimatedValue.HasValue)
                        {
                            column.Item().AlignCenter().Text($"Estimated Value: {challan.EstimatedValue.Value:N2} BDT").FontSize(11).Bold();
                        }
                    });
            });
        });

        var pdfBytes = document.GeneratePdf();
        return Task.FromResult(pdfBytes);
    }

    public Task<byte[]> GenerateInvoicePdfAsync(Invoice invoice)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0.5f, Unit.Inch); // 0.5 inches all around

                page.Content()
                    .PaddingTop(1.5f, Unit.Inch) // 1.5 inches top padding for pad printing
                    .Column(column =>
                    {
                        // Header
                        column.Item().PaddingBottom(20).Column(header =>
                        {
                            header.Item().AlignCenter().Text("INVOICE").FontSize(24).Bold();
                            header.Item().AlignCenter().Text($"Invoice No: {invoice.InvoiceNumber}").FontSize(14).Bold();
                            header.Item().AlignCenter().Text($"Date: {invoice.InvoiceDate:dd MMM yyyy}").FontSize(12);
                        });

                        // Customer Information
                        column.Item().PaddingTop(20).Column(customer =>
                        {
                            customer.Item().Text("BILL TO:").FontSize(14).Bold();
                            customer.Item().PaddingTop(5).Text(invoice.CustomerName).FontSize(12);
                            if (!string.IsNullOrEmpty(invoice.CustomerAddress))
                            {
                                customer.Item().Text(invoice.CustomerAddress).FontSize(11);
                            }
                            if (!string.IsNullOrEmpty(invoice.CustomerPhone))
                            {
                                customer.Item().Text($"Phone: {invoice.CustomerPhone}").FontSize(11);
                            }
                            if (!string.IsNullOrEmpty(invoice.CustomerEmail))
                            {
                                customer.Item().Text($"Email: {invoice.CustomerEmail}").FontSize(11);
                            }
                        });

                        // Items Table
                        column.Item().PaddingTop(20).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            // Header
                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("Item").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Qty").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Unit Price").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Total").Bold();
                            });

                            // Items
                            foreach (var item in invoice.Items ?? new List<InvoiceItem>())
                            {
                                table.Cell().Element(CellStyle).Text(item.ProductName ?? "");
                                table.Cell().Element(CellStyle).AlignRight().Text(item.Quantity.ToString());
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.UnitPrice:N2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.TotalPrice:N2}");
                            }
                        });

                        // Totals
                        column.Item().PaddingTop(20).AlignRight().Column(totals =>
                        {
                            totals.Item().Row(row =>
                            {
                                row.RelativeColumn().Text("Subtotal:").FontSize(11);
                                row.ConstantColumn(100).AlignRight().Text($"{invoice.SubTotal:N2} BDT").FontSize(11);
                            });
                            if (invoice.Tax > 0)
                            {
                                totals.Item().Row(row =>
                                {
                                    row.RelativeColumn().Text("Tax:").FontSize(11);
                                    row.ConstantColumn(100).AlignRight().Text($"{invoice.Tax:N2} BDT").FontSize(11);
                                });
                            }
                            if (invoice.Discount > 0)
                            {
                                totals.Item().Row(row =>
                                {
                                    row.RelativeColumn().Text("Discount:").FontSize(11);
                                    row.ConstantColumn(100).AlignRight().Text($"-{invoice.Discount:N2} BDT").FontSize(11);
                                });
                            }
                            totals.Item().PaddingTop(5).Row(row =>
                            {
                                row.RelativeColumn().Text("TOTAL AMOUNT:").FontSize(14).Bold();
                                row.ConstantColumn(100).AlignRight().Text($"{invoice.TotalAmount:N2} BDT").FontSize(14).Bold();
                            });
                            totals.Item().PaddingTop(10).Row(row =>
                            {
                                row.RelativeColumn().Text("Paid:").FontSize(11);
                                row.ConstantColumn(100).AlignRight().Text($"{invoice.PaidAmount:N2} BDT").FontSize(11);
                            });
                            totals.Item().Row(row =>
                            {
                                row.RelativeColumn().Text("Balance:").FontSize(11).Bold();
                                row.ConstantColumn(100).AlignRight().Text($"{invoice.Balance:N2} BDT").FontSize(11).Bold();
                            });
                        });

                        // Notes
                        if (!string.IsNullOrEmpty(invoice.Notes))
                        {
                            column.Item().PaddingTop(20).Column(notes =>
                            {
                                notes.Item().Text("NOTES:").FontSize(12).Bold();
                                notes.Item().PaddingTop(3).Text(invoice.Notes).FontSize(11);
                            });
                        }

                        // Footer
                        column.Item().PaddingTop(30).AlignCenter().Text($"Status: {invoice.Status}").FontSize(11);
                    });
            });
        });

        var pdfBytes = document.GeneratePdf();
        return Task.FromResult(pdfBytes);
    }

    public Task<byte[]> GenerateBillPdfAsync(Bill bill)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0.5f, Unit.Inch); // 0.5 inches all around

                page.Content()
                    .PaddingTop(1.5f, Unit.Inch) // 1.5 inches top padding for pad printing
                    .Column(column =>
                    {
                        // Header
                        column.Item().PaddingBottom(20).Column(header =>
                        {
                            header.Item().AlignCenter().Text("BILL").FontSize(24).Bold();
                            header.Item().AlignCenter().Text($"Bill No: {bill.BillNumber}").FontSize(14).Bold();
                            header.Item().AlignCenter().Text($"Date: {bill.BillDate:dd MMM yyyy}").FontSize(12);
                            if (bill.Invoice != null)
                            {
                                header.Item().AlignCenter().Text($"Invoice No: {bill.Invoice.InvoiceNumber}").FontSize(11);
                            }
                        });

                        // Customer Information
                        column.Item().PaddingTop(20).Column(customer =>
                        {
                            customer.Item().Text("BILL TO:").FontSize(14).Bold();
                            customer.Item().PaddingTop(5).Text(bill.CustomerName).FontSize(12);
                            if (!string.IsNullOrEmpty(bill.CustomerAddress))
                            {
                                customer.Item().Text(bill.CustomerAddress).FontSize(11);
                            }
                            if (!string.IsNullOrEmpty(bill.CustomerPhone))
                            {
                                customer.Item().Text($"Phone: {bill.CustomerPhone}").FontSize(11);
                            }
                            if (!string.IsNullOrEmpty(bill.CustomerEmail))
                            {
                                customer.Item().Text($"Email: {bill.CustomerEmail}").FontSize(11);
                            }
                        });

                        // Payment Terms
                        if (!string.IsNullOrEmpty(bill.PaymentTerms) || bill.DueDate.HasValue)
                        {
                            column.Item().PaddingTop(15).Column(terms =>
                            {
                                terms.Item().Text("PAYMENT TERMS:").FontSize(12).Bold();
                                if (!string.IsNullOrEmpty(bill.PaymentTerms))
                                {
                                    terms.Item().PaddingTop(3).Text(bill.PaymentTerms).FontSize(11);
                                }
                                if (bill.DueDate.HasValue)
                                {
                                    terms.Item().Text($"Due Date: {bill.DueDate.Value:dd MMM yyyy}").FontSize(11);
                                }
                            });
                        }

                        // Items Table
                        column.Item().PaddingTop(20).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            // Header
                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("Item").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Qty").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Unit Price").Bold();
                                header.Cell().Element(CellStyle).AlignRight().Text("Total").Bold();
                            });

                            // Items
                            foreach (var item in bill.Items ?? new List<BillItem>())
                            {
                                table.Cell().Element(CellStyle).Text(item.ItemName ?? "");
                                table.Cell().Element(CellStyle).AlignRight().Text(item.Quantity.ToString());
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.UnitPrice:N2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"{item.TotalPrice:N2}");
                            }
                        });

                        // Totals
                        column.Item().PaddingTop(20).AlignRight().Column(totals =>
                        {
                            totals.Item().Row(row =>
                            {
                                row.RelativeColumn().Text("Subtotal:").FontSize(11);
                                row.ConstantColumn(100).AlignRight().Text($"{bill.SubTotal:N2} BDT").FontSize(11);
                            });
                            if (bill.Tax > 0)
                            {
                                totals.Item().Row(row =>
                                {
                                    row.RelativeColumn().Text("Tax:").FontSize(11);
                                    row.ConstantColumn(100).AlignRight().Text($"{bill.Tax:N2} BDT").FontSize(11);
                                });
                            }
                            if (bill.Discount > 0)
                            {
                                totals.Item().Row(row =>
                                {
                                    row.RelativeColumn().Text("Discount:").FontSize(11);
                                    row.ConstantColumn(100).AlignRight().Text($"-{bill.Discount:N2} BDT").FontSize(11);
                                });
                            }
                            totals.Item().PaddingTop(5).Row(row =>
                            {
                                row.RelativeColumn().Text("TOTAL AMOUNT:").FontSize(14).Bold();
                                row.ConstantColumn(100).AlignRight().Text($"{bill.TotalAmount:N2} BDT").FontSize(14).Bold();
                            });
                            totals.Item().PaddingTop(10).Row(row =>
                            {
                                row.RelativeColumn().Text("Paid:").FontSize(11);
                                row.ConstantColumn(100).AlignRight().Text($"{bill.PaidAmount:N2} BDT").FontSize(11);
                            });
                            totals.Item().Row(row =>
                            {
                                row.RelativeColumn().Text("Balance:").FontSize(11).Bold();
                                row.ConstantColumn(100).AlignRight().Text($"{bill.Balance:N2} BDT").FontSize(11).Bold();
                            });
                        });

                        // Notes
                        if (!string.IsNullOrEmpty(bill.Notes))
                        {
                            column.Item().PaddingTop(20).Column(notes =>
                            {
                                notes.Item().Text("NOTES:").FontSize(12).Bold();
                                notes.Item().PaddingTop(3).Text(bill.Notes).FontSize(11);
                            });
                        }

                        // Footer
                        column.Item().PaddingTop(30).AlignCenter().Text($"Status: {bill.Status}").FontSize(11);
                    });
            });
        });

        var pdfBytes = document.GeneratePdf();
        return Task.FromResult(pdfBytes);
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(8)
            .Background(Colors.White);
    }
}


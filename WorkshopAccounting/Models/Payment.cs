using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Payment records for invoices (Money In) and bills (Money Out)
/// </summary>
public class Payment
{
    public int Id { get; set; }

    public int? InvoiceId { get; set; }

    public int? BillId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime PaymentDate { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public PaymentMethod Method { get; set; }

    [MaxLength(64)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    public Invoice? Invoice { get; set; }
    public Bill? Bill { get; set; }
}

public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    Cheque = 3,
    CreditCard = 4,
    Other = 5
}


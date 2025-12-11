using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Invoice - Created AFTER Challan is delivered
/// Based on quantity delivered in challan
/// Shows unit price, total price, taxes
/// Legally enforceable
/// </summary>
public class Invoice
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime InvoiceDate { get; set; }

    // Invoice can be created from a Challan (optional)
    public int? ChallanId { get; set; }

    [Required]
    [MaxLength(128)]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(256)]
    public string? CustomerAddress { get; set; }

    [MaxLength(64)]
    public string? CustomerPhone { get; set; }

    [MaxLength(128)]
    public string? CustomerEmail { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal SubTotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal Tax { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal Discount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal TotalAmount { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Pending;

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();

    public Challan? Challan { get; set; }

    [NotMapped]
    public decimal PaidAmount => Payments.Sum(p => p.Amount);

    [NotMapped]
    public decimal Balance => TotalAmount - PaidAmount;

    [NotMapped]
    public bool IsFullyPaid => Balance <= 0;

    [NotMapped]
    public bool CanCreateBill => Status != InvoiceStatus.Cancelled && Bills.Count == 0;

    /// <summary>
    /// Accounting Law: Invoice can be edited only if:
    /// - Status is Pending (not paid/partially paid/cancelled)
    /// - No payments received (maintains financial integrity)
    /// - No bills created from it (maintains audit trail)
    /// </summary>
    [NotMapped]
    public bool CanEdit => Status == InvoiceStatus.Pending && PaidAmount == 0 && Bills.Count == 0;
}

public enum InvoiceStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Cancelled = 4
}

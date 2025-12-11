using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Bill - Generated AFTER Invoice
/// Request for payment
/// May include due date or payment terms
/// </summary>
public class Bill
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string BillNumber { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime BillDate { get; set; }

    // Bill MUST be created from an Invoice
    [Required]
    public int InvoiceId { get; set; }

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

    // Payment terms
    [DataType(DataType.Date)]
    public DateTime? DueDate { get; set; }

    [MaxLength(128)]
    public string? PaymentTerms { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    public BillStatus Status { get; set; } = BillStatus.Pending;

    public BillType Type { get; set; } = BillType.PaymentRequest;

    public ICollection<BillItem> Items { get; set; } = new List<BillItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public Invoice? Invoice { get; set; }

    [NotMapped]
    public decimal PaidAmount => Payments.Sum(p => p.Amount);

    [NotMapped]
    public decimal Balance => TotalAmount - PaidAmount;

    [NotMapped]
    public bool IsFullyPaid => Balance <= 0;

    [NotMapped]
    public bool IsOverdue => DueDate.HasValue && DueDate.Value < DateTime.Today && !IsFullyPaid;

    /// <summary>
    /// Accounting Law: Bill can be edited only if:
    /// - Status is Pending (not paid/partially paid/cancelled)
    /// - No payments received (maintains financial integrity)
    /// </summary>
    [NotMapped]
    public bool CanEdit => Status == BillStatus.Pending && PaidAmount == 0;
}

public enum BillStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Cancelled = 4
}

public enum BillType
{
    PaymentRequest = 1,  // Bill for payment request (from invoice)
    Purchase = 2,        // Purchase bill (for buying products)
    Expense = 3         // Expense bill
}

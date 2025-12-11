using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Delivery Challan - FIRST document in the workflow
/// Issued before delivery, may or may not have prices
/// </summary>
public class Challan
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ChallanNumber { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime ChallanDate { get; set; }

    [Required]
    [MaxLength(128)]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(256)]
    public string? CustomerAddress { get; set; }

    [MaxLength(64)]
    public string? CustomerPhone { get; set; }

    [MaxLength(128)]
    public string? CustomerEmail { get; set; }

    [MaxLength(128)]
    public string? DeliveryAddress { get; set; }

    [MaxLength(64)]
    public string? VehicleNumber { get; set; }

    [MaxLength(128)]
    public string? DriverName { get; set; }

    [MaxLength(64)]
    public string? DriverPhone { get; set; }

    [MaxLength(256)]
    public string? DeliveryInstructions { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    public ChallanStatus Status { get; set; } = ChallanStatus.Pending;

    // Receiver signature (proof of delivery)
    [MaxLength(128)]
    public string? ReceiverName { get; set; }

    [MaxLength(256)]
    public string? ReceiverSignature { get; set; }

    [DataType(DataType.DateTime)]
    public DateTime? ReceivedDate { get; set; }

    // Optional: Sometimes challan may have prices
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal? EstimatedValue { get; set; }

    public ICollection<ChallanItem> Items { get; set; } = new List<ChallanItem>();
    
    // One challan can have multiple invoices (if needed)
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    [NotMapped]
    public int TotalItems => Items.Sum(i => i.Quantity);

    [NotMapped]
    public bool IsDelivered => Status == ChallanStatus.Delivered && ReceivedDate.HasValue;

    [NotMapped]
    public bool CanCreateInvoice => !Invoices.Any();

    /// <summary>
    /// Accounting Law: Challan can be edited only if:
    /// - Status is Pending or InTransit (not delivered)
    /// - No invoices created from it (maintains historical integrity)
    /// </summary>
    [NotMapped]
    public bool CanEdit => (Status == ChallanStatus.Pending || Status == ChallanStatus.InTransit) && !Invoices.Any();
}

public enum ChallanStatus
{
    Pending = 1,
    InTransit = 2,
    Delivered = 3,
    Cancelled = 4
}

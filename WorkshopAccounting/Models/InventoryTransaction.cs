using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Inventory Transaction - Tracks all stock movements (Stock In/Out)
/// </summary>
public class InventoryTransaction
{
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    public InventoryTransactionType Type { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime TransactionDate { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [MaxLength(128)]
    public string? ReferenceNumber { get; set; } // Challan#, Invoice#, Transaction#, etc.

    [MaxLength(256)]
    public string? Description { get; set; }

    [MaxLength(128)]
    public string? PerformedBy { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    // Reference to source document
    public int? ChallanId { get; set; }
    public int? ProductTransactionId { get; set; }
    public int? InvoiceId { get; set; }

    public Product? Product { get; set; }
    public Challan? Challan { get; set; }
    public ProductTransaction? ProductTransaction { get; set; }
    public Invoice? Invoice { get; set; }

    [NotMapped]
    public int QuantityImpact => Type == InventoryTransactionType.StockIn ? Quantity : -Quantity;
}

public enum InventoryTransactionType
{
    StockIn = 1,      // Stock received/purchased
    StockOut = 2,     // Stock delivered/sold
    Adjustment = 3,   // Manual stock adjustment
    Return = 4        // Stock returned
}


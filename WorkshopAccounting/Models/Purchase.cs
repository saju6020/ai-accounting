using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Simple purchase record to track when products were bought
/// </summary>
public class Purchase
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string PurchaseNumber { get; set; } = string.Empty; // e.g., "PUR-2025-001"

    [Required]
    public DateTime PurchaseDate { get; set; } = DateTime.Today;

    [Required]
    public int ProductId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal RepairCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal OtherCosts { get; set; }

    [MaxLength(256)]
    public string? Source { get; set; } // Where did you buy from (simple text)

    [MaxLength(512)]
    public string? Notes { get; set; }

    // Calculated total
    [NotMapped]
    public decimal TotalCost => (UnitPrice + RepairCost + OtherCosts) * Quantity;

    // Navigation
    public Product? Product { get; set; }
}

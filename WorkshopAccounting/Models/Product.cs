using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    [MaxLength(128)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? Details { get; set; }

    [Required]
    public int ProductCategoryId { get; set; }

    [MaxLength(64)]
    public string? SerialNumber { get; set; }

    // Stock
    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    // Pricing - These are defaults/standards, actual purchase prices in Purchase entity
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal StandardBuyPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal StandardRepairCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal StandardSellPrice { get; set; }

    // Last Purchase Info (for quick reference)
    [Column(TypeName = "decimal(18,2)")]
    public decimal? LastPurchasePrice { get; set; }
    
    public DateTime? LastPurchaseDate { get; set; }

    [MaxLength(128)]
    public string? CompatibleWith { get; set; }

    // Navigation Properties
    public ProductCategory? Category { get; set; }
    public ICollection<ProductTransaction> Transactions { get; set; } = new List<ProductTransaction>();
    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>(); // NEW: Purchase history
}


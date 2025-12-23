using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Line items in an invoice (links to ProductTransaction)
/// </summary>
public class InvoiceItem
{
    public int Id { get; set; }

    [Required]
    public int InvoiceId { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    [MaxLength(128)]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Unit price must be greater than 0.")]
    public decimal UnitPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal TotalPrice { get; set; }

    [MaxLength(256)]
    public string? Description { get; set; }

    public Invoice? Invoice { get; set; }
    public Product? Product { get; set; }
}


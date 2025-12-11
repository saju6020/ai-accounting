using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Line items in a bill (can link to ProductTransaction for purchases or Expense for expenses)
/// </summary>
public class BillItem
{
    public int Id { get; set; }

    [Required]
    public int BillId { get; set; }

    public int? ProductId { get; set; }

    public int? ExpenseId { get; set; }

    [Required]
    [MaxLength(128)]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal TotalPrice { get; set; }

    [MaxLength(256)]
    public string? Description { get; set; }

    public Bill? Bill { get; set; }
    public Product? Product { get; set; }
    public Expense? Expense { get; set; }
}


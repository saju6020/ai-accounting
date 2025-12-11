using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

public class ProductTransaction
{
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    public ProductTransactionType Type { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal BuyPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal RepairPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal SellPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal OtherCost { get; set; }

    [MaxLength(128)]
    public string? Counterparty { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    [NotMapped]
    public decimal TotalAmount
    {
        get
        {
            return Type switch
            {
                ProductTransactionType.Buy => (BuyPrice + RepairPrice + OtherCost) * Quantity,
                ProductTransactionType.Sell => SellPrice * Quantity,
                ProductTransactionType.Expense => (BuyPrice + RepairPrice + OtherCost) * Quantity,
                _ => 0
            };
        }
    }

    public Product? Product { get; set; }
}


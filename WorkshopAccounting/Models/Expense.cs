using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

public class Expense
{
    public int Id { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public int ExpenseCategoryId { get; set; }

    public int? StaffId { get; set; }

    [MaxLength(128)]
    public string? PaidTo { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    public ExpenseCategory? Category { get; set; }
    public Staff? Staff { get; set; }
}


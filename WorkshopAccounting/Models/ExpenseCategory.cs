using System.ComponentModel.DataAnnotations;

namespace WorkshopAccounting.Models;

public class ExpenseCategory
{
    public int Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}


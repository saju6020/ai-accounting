using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Journal Entry Line - Individual debit or credit entry
/// Each journal entry has at least 2 lines (one debit, one credit)
/// </summary>
public class JournalEntryLine
{
    public int Id { get; set; }

    [Required]
    public int JournalEntryId { get; set; }

    [Required]
    public int AccountId { get; set; }

    [Required]
    [MaxLength(256)]
    public string Description { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal DebitAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal CreditAmount { get; set; }

    public JournalEntry? JournalEntry { get; set; }
    public Account? Account { get; set; }
}


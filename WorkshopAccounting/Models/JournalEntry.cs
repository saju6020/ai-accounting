using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Journal Entry - Book of Original Entry
/// Records all financial transactions chronologically with debits and credits
/// Follows double-entry bookkeeping: Total Debits = Total Credits
/// </summary>
public class JournalEntry
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string EntryNumber { get; set; } = string.Empty; // e.g., "JE-2024-001"

    [Required]
    [DataType(DataType.Date)]
    public DateTime EntryDate { get; set; }

    [Required]
    [MaxLength(256)]
    public string Description { get; set; } = string.Empty; // Narration

    [MaxLength(256)]
    public string? Reference { get; set; } // Reference to source document (Invoice#, Bill#, etc.)

    public JournalEntryType Type { get; set; }

    [MaxLength(256)]
    public string? Notes { get; set; }

    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();

    [NotMapped]
    public decimal TotalDebit => Lines.Sum(l => l.DebitAmount);

    [NotMapped]
    public decimal TotalCredit => Lines.Sum(l => l.CreditAmount);

    [NotMapped]
    public bool IsBalanced => TotalDebit == TotalCredit;
}

public enum JournalEntryType
{
    Manual = 1,              // Manually created journal entry
    Invoice = 2,              // Created when invoice is generated
    PaymentReceived = 3,     // Created when payment is received
    Bill = 4,                 // Created when bill is generated
    PaymentMade = 5,          // Created when payment is made
    ProductPurchase = 6,      // Created when product is purchased
    ProductSale = 7,          // Created when product is sold
    Expense = 8               // Created when expense is recorded
}


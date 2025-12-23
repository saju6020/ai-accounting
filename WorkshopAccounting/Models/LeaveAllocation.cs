using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

public class LeaveAllocation
{
    public int Id { get; set; }

    [Required]
    public int StaffId { get; set; }
    public Staff? Staff { get; set; }

    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100")]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 365, ErrorMessage = "Total leave must be between 0 and 365 days")]
    public decimal TotalDays { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<LeaveEntry> Entries { get; set; } = new List<LeaveEntry>();

    [NotMapped]
    public decimal UsedDays => Entries?.Sum(e => e.Days) ?? 0;

    [NotMapped]
    public decimal RemainingDays => TotalDays - UsedDays;
}


using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Staff/employee record used for expenses and leave tracking.
/// </summary>
public class Staff
{
    public int Id { get; set; }

    [Required]
    [MaxLength(128)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(256)]
    [EmailAddress]
    public string? Email { get; set; }

    [MaxLength(20)]
    [Phone]
    public string? Phone { get; set; }

    [MaxLength(512)]
    public string? Address { get; set; }

    [MaxLength(128)]
    public string? Designation { get; set; }

    [DataType(DataType.Date)]
    public DateTime? JoiningDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue)]
    public decimal? Salary { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(512)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public ICollection<LeaveAllocation> LeaveAllocations { get; set; } = new List<LeaveAllocation>();
    public ICollection<LeaveEntry> LeaveEntries { get; set; } = new List<LeaveEntry>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}



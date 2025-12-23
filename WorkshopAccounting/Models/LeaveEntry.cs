using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

public class LeaveEntry
{
    public int Id { get; set; }

    [Required]
    public int LeaveAllocationId { get; set; }
    public LeaveAllocation? LeaveAllocation { get; set; }

    [Required]
    public int StaffId { get; set; }
    public Staff? Staff { get; set; }

    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0.01, 365, ErrorMessage = "Leave days must be at least 0.01")]
    public decimal Days { get; set; }

    [MaxLength(256)]
    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public bool IsSingleDay => StartDate.Date == EndDate.Date;
}


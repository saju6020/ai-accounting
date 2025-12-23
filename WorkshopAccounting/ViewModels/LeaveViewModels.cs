using System.ComponentModel.DataAnnotations;
using WorkshopAccounting.Models;

namespace WorkshopAccounting.ViewModels;

public class LeaveBalanceViewModel
{
    public int StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal Allocated { get; set; }
    public decimal Taken { get; set; }
    public decimal Remaining { get; set; }
    public int? AllocationId { get; set; }
}

public class LeaveAllocationFormViewModel
{
    [Required]
    public int StaffId { get; set; }

    [Range(2000, 2100)]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    [Range(0, 365)]
    public decimal TotalDays { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }
}

public class LeaveRecordViewModel
{
    [Required]
    public int AllocationId { get; set; }

    public int StaffId { get; set; }

    public string StaffName { get; set; } = string.Empty;

    public int Year { get; set; }

    public decimal Allocated { get; set; }

    public decimal Remaining { get; set; }

    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; } = DateTime.UtcNow.Date;

    [MaxLength(256)]
    public string? Reason { get; set; }

    public List<LeaveEntry> ExistingEntries { get; set; } = new();
}


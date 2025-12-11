using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkshopAccounting.Models;

/// <summary>
/// Line items in a delivery challan
/// </summary>
public class ChallanItem
{
    public int Id { get; set; }

    [Required]
    public int ChallanId { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    [MaxLength(128)]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [MaxLength(64)]
    public string? Unit { get; set; }

    [MaxLength(256)]
    public string? Description { get; set; }

    [MaxLength(128)]
    public string? SerialNumber { get; set; }

    [MaxLength(256)]
    public string? Condition { get; set; }

    public Challan? Challan { get; set; }
    public Product? Product { get; set; }
}


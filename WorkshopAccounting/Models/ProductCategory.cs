using System.ComponentModel.DataAnnotations;

namespace WorkshopAccounting.Models;

public class ProductCategory
{
    public int Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(256)]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}


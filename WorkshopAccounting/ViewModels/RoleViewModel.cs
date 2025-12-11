using System.ComponentModel.DataAnnotations;

namespace WorkshopAccounting.ViewModels;

public class RoleViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role name is required")]
    [Display(Name = "Role Name")]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public int UserCount { get; set; }
}


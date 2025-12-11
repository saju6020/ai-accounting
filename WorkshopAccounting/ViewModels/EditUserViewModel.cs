using System.ComponentModel.DataAnnotations;

namespace WorkshopAccounting.ViewModels;

public class EditUserViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Display(Name = "First Name")]
    [MaxLength(50)]
    public string? FirstName { get; set; }

    [Required]
    [Display(Name = "Last Name")]
    [MaxLength(50)]
    public string? LastName { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; }

    public List<string> CurrentRoles { get; set; } = new();
    public List<string> AllRoles { get; set; } = new();
    
    [Display(Name = "Roles")]
    public List<string>? SelectedRoles { get; set; }
}

